using TheLastCall.Audio;
using TheLastCall.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastCall.Player
{
    public class HidingController : MonoBehaviour
    {
        [Header("Hiding Transition")]
        [SerializeField] private float moveSpeed = 7.0f;
        [SerializeField] private float rotateSpeed = 9.0f;

        [Header("Limited Look")]
        [SerializeField] private float maxYawOffset = 50.0f;
        [SerializeField] private float maxPitch = 30.0f;
        [SerializeField] private float mouseSensitivity = 0.12f;

        [Header("Audio")]
        [SerializeField] private float hiddenLowPassCutoff = 1500.0f;
        [SerializeField] private float hideNoiseLoudness = 0.3f;

        public bool IsHidden { get; private set; }
        public HidingSpot CurrentSpot { get; private set; }
        public float LastHideEnterTime { get; private set; } = float.NegativeInfinity;

        private FirstPersonController _playerController;
        private InteractionController _interactionController;
        private CharacterController _characterController;
        private Flashlight _flashlight;
        private Light _flashlightLight;
        private Transform _cameraPivot;
        private AudioLowPassFilter _lowPassFilter;

        private InputActionMap _inputActions;
        private InputAction _exitAction;
        private InputAction _lookAction;

        private bool _isTransitioningIn;
        private bool _isTransitioningOut;
        private bool _restorePending;
        private int _enteredFrame;

        private float _baseYaw;
        private float _yawOffset;
        private float _pitch;

        private Vector3 _exitTargetPos;
        private Quaternion _exitTargetRot;

        private GUIStyle _promptStyle;
        private GUIStyle _promptShadowStyle;

        private void Awake()
        {
            _playerController = GetComponent<FirstPersonController>();
            _interactionController = GetComponent<InteractionController>();
            _characterController = GetComponent<CharacterController>();
            _flashlight = GetComponent<Flashlight>();

            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
            {
                _cameraPivot = cam.transform;
            }

            _inputActions = new InputActionMap("Hiding");
            _exitAction = _inputActions.AddAction("Exit", InputActionType.Button);
            _exitAction.AddBinding("<Keyboard>/e");
            _exitAction.AddBinding("<Gamepad>/buttonSouth");

            _lookAction = _inputActions.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            _lookAction.AddBinding("<Mouse>/delta");
        }

        private void OnEnable()
        {
            _inputActions?.Enable();
        }

        private void OnDisable()
        {
            _inputActions?.Disable();
        }

        private void OnDestroy()
        {
            _inputActions?.Dispose();
        }

        private void Update()
        {
            if (_restorePending)
            {
                CompleteExit();
                return;
            }

            if (_isTransitioningIn && CurrentSpot != null)
            {
                Transform target = CurrentSpot.HidePoint;
                float tPos = 1.0f - Mathf.Exp(-moveSpeed * Time.deltaTime);
                float tRot = 1.0f - Mathf.Exp(-rotateSpeed * Time.deltaTime);

                transform.position = Vector3.Lerp(transform.position, target.position, tPos);
                transform.rotation = Quaternion.Slerp(transform.rotation, target.rotation, tRot);

                if ((transform.position - target.position).sqrMagnitude <= 0.0004f &&
                    Quaternion.Angle(transform.rotation, target.rotation) <= 0.5f)
                {
                    transform.SetPositionAndRotation(target.position, target.rotation);
                    _isTransitioningIn = false;
                }
            }
            else if (_isTransitioningOut)
            {
                float tPos = 1.0f - Mathf.Exp(-moveSpeed * Time.deltaTime);
                float tRot = 1.0f - Mathf.Exp(-rotateSpeed * Time.deltaTime);

                transform.position = Vector3.Lerp(transform.position, _exitTargetPos, tPos);
                transform.rotation = Quaternion.Slerp(transform.rotation, _exitTargetRot, tRot);

                if ((transform.position - _exitTargetPos).sqrMagnitude <= 0.0004f &&
                    Quaternion.Angle(transform.rotation, _exitTargetRot) <= 0.5f)
                {
                    transform.SetPositionAndRotation(_exitTargetPos, _exitTargetRot);
                    _isTransitioningOut = false;
                    // Delay restoring controllers by one frame so the exiting E press does not re-enter.
                    _restorePending = true;
                }
                return;
            }

            if (!IsHidden)
            {
                return;
            }

            if (!_isTransitioningIn)
            {
                HandleHiddenLook();
            }

            if (Time.frameCount > _enteredFrame && _exitAction.WasPressedThisFrame())
            {
                Exit();
            }
        }

        public void Enter(HidingSpot spot)
        {
            if (spot == null || IsHidden || _isTransitioningOut || _restorePending)
            {
                return;
            }

            CurrentSpot = spot;
            spot.SetOccupied(true);
            IsHidden = true;
            LastHideEnterTime = Time.time;
            _enteredFrame = Time.frameCount;
            _isTransitioningIn = true;

            _baseYaw = spot.HidePoint.eulerAngles.y;
            _yawOffset = 0.0f;
            _pitch = 0.0f;

            if (_playerController != null)
            {
                _playerController.enabled = false;
            }

            if (_interactionController != null)
            {
                _interactionController.enabled = false;
            }

            if (_characterController != null)
            {
                _characterController.enabled = false;
            }

            ForceFlashlightOff();
            SetMuffledAudio(true);

            if (_cameraPivot != null)
            {
                _cameraPivot.localRotation = Quaternion.identity;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            GameAudio.RaiseNoise(transform.position, hideNoiseLoudness);
        }

        public void Exit()
        {
            if (!IsHidden || _isTransitioningOut)
            {
                return;
            }

            IsHidden = false;
            _isTransitioningIn = false;

            if (CurrentSpot != null)
            {
                _exitTargetPos = CurrentSpot.ExitPoint.position;
                _exitTargetRot = CurrentSpot.ExitPoint.rotation;
                CurrentSpot.SetOccupied(false);
                CurrentSpot = null;
            }
            else
            {
                _exitTargetPos = transform.position;
                _exitTargetRot = transform.rotation;
            }

            _isTransitioningOut = true;
            SetMuffledAudio(false);

            if (_cameraPivot != null)
            {
                _cameraPivot.localRotation = Quaternion.identity;
            }

            GameAudio.RaiseNoise(transform.position, hideNoiseLoudness);
        }

        public void ForceReleaseForCatch()
        {
            IsHidden = false;
            _isTransitioningIn = false;
            _isTransitioningOut = false;
            _restorePending = false;

            if (CurrentSpot != null)
            {
                transform.SetPositionAndRotation(CurrentSpot.ExitPoint.position, CurrentSpot.ExitPoint.rotation);
                CurrentSpot.SetOccupied(false);
                CurrentSpot = null;
            }

            SetMuffledAudio(false);
        }

        public void RestoreAfterRespawn()
        {
            IsHidden = false;
            _isTransitioningIn = false;
            _isTransitioningOut = false;
            _restorePending = false;

            if (CurrentSpot != null)
            {
                CurrentSpot.SetOccupied(false);
                CurrentSpot = null;
            }

            SetMuffledAudio(false);

            if (_playerController != null)
            {
                _playerController.enabled = true;
            }

            if (_interactionController != null)
            {
                _interactionController.enabled = true;
            }

            if (_flashlight != null)
            {
                _flashlight.enabled = true;
            }

            if (_characterController != null)
            {
                _characterController.enabled = true;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void CompleteExit()
        {
            _restorePending = false;

            if (_characterController != null)
            {
                _characterController.enabled = true;
            }

            if (_playerController != null)
            {
                _playerController.enabled = true;
            }

            if (_interactionController != null)
            {
                _interactionController.enabled = true;
            }

            if (_flashlight != null)
            {
                _flashlight.enabled = true;
            }

            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void HandleHiddenLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked || _cameraPivot == null)
            {
                return;
            }

            Vector2 delta = _lookAction.ReadValue<Vector2>() * mouseSensitivity;
            if (delta.sqrMagnitude <= 0.0f)
            {
                return;
            }

            _yawOffset = Mathf.Clamp(_yawOffset + delta.x, -maxYawOffset, maxYawOffset);
            _pitch = Mathf.Clamp(_pitch - delta.y, -maxPitch, maxPitch);

            transform.rotation = Quaternion.Euler(0.0f, _baseYaw + _yawOffset, 0.0f);
            _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0.0f, 0.0f);
        }

        private void ForceFlashlightOff()
        {
            if (_flashlight != null)
            {
                _flashlight.enabled = false;
            }

            if (_flashlightLight == null)
            {
                Light[] lights = GetComponentsInChildren<Light>(true);
                for (int i = 0; i < lights.Length; i++)
                {
                    if (lights[i].type == LightType.Spot)
                    {
                        _flashlightLight = lights[i];
                        break;
                    }
                }
            }

            if (_flashlightLight != null)
            {
                _flashlightLight.enabled = false;
            }
        }

        private void SetMuffledAudio(bool muffled)
        {
            if (muffled)
            {
                if (_lowPassFilter == null)
                {
                    AudioListener listener = FindAnyObjectByType<AudioListener>();
                    if (listener != null)
                    {
                        _lowPassFilter = listener.GetComponent<AudioLowPassFilter>();
                        if (_lowPassFilter == null)
                        {
                            _lowPassFilter = listener.gameObject.AddComponent<AudioLowPassFilter>();
                        }
                    }
                }

                if (_lowPassFilter != null)
                {
                    _lowPassFilter.cutoffFrequency = hiddenLowPassCutoff;
                    _lowPassFilter.enabled = true;
                }
            }
            else if (_lowPassFilter != null)
            {
                _lowPassFilter.enabled = false;
            }
        }

        private void OnGUI()
        {
            if (!IsHidden || Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperCenter,
                    fontSize = 18
                };
                _promptStyle.normal.textColor = Color.white;
            }

            if (_promptShadowStyle == null)
            {
                _promptShadowStyle = new GUIStyle(_promptStyle);
                _promptShadowStyle.normal.textColor = new Color(0.0f, 0.0f, 0.0f, 0.85f);
            }

            Rect rect = new Rect((Screen.width - 260.0f) * 0.5f, (Screen.height * 0.5f) + 24.0f, 260.0f, 32.0f);
            Rect shadow = new Rect(rect.x + 1.0f, rect.y + 1.0f, rect.width, rect.height);
            GUI.Label(shadow, "[E] Leave", _promptShadowStyle);
            GUI.Label(rect, "[E] Leave", _promptStyle);
        }
    }
}
