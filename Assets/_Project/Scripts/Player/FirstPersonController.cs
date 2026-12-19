using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastCall.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraPivot;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 3.0f;
        [SerializeField] private float runSpeed = 5.5f;
        [SerializeField] private float crouchSpeed = 1.5f;
        [SerializeField] private float gravity = -20.0f;
        [SerializeField] private float groundedStickVelocity = -2.0f;

        [Header("Crouch")]
        [SerializeField] private float standingHeight = 1.8f;
        [SerializeField] private float crouchedHeight = 1.0f;
        [SerializeField] private float standingEyeHeight = 1.6f;
        [SerializeField] private float crouchedEyeHeight = 0.9f;
        [SerializeField] private float crouchTransitionSpeed = 10.0f;
        [SerializeField] private float ceilingCheckInset = 0.02f;
        [SerializeField] private LayerMask ceilingMask = ~0;

        [Header("Look")]
        [SerializeField] private float mouseSensitivity = 0.12f;
        [SerializeField] private float gamepadLookSensitivity = 120.0f;
        [SerializeField] private float minPitch = -85.0f;
        [SerializeField] private float maxPitch = 85.0f;

        public bool IsRunning { get; private set; }
        public bool IsCrouching { get; private set; }
        public bool IsGrounded { get; private set; }
        public float CurrentSpeed { get; private set; }

        private CharacterController _controller;
        private InputActionMap _playerActions;
        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _runAction;
        private InputAction _crouchAction;
        private InputAction _unlockCursorAction;
        private InputAction _lockCursorAction;

        private readonly Collider[] _ceilingHits = new Collider[8];

        private float _baseBottomLocalY;
        private float _currentHeight;
        private float _currentEyeHeight;
        private float _verticalVelocity;
        private float _pitch;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            if (cameraPivot == null)
            {
                Debug.LogError(
                    $"{nameof(FirstPersonController)} on '{name}' requires cameraPivot to be assigned. Disabling component.",
                    this);
                enabled = false;
                return;
            }

            // Preserve the capsule's initial bottom height in local space so both
            // feet-at-origin and center-at-origin rigs keep the capsule grounded when crouching.
            _baseBottomLocalY = _controller.center.y - (_controller.height * 0.5f);
            _currentHeight = standingHeight;
            _currentEyeHeight = standingEyeHeight;
            ApplyHeightAndCamera(_currentHeight, _currentEyeHeight);

            float initialPitch = cameraPivot.localEulerAngles.x;
            if (initialPitch > 180.0f)
            {
                initialPitch -= 360.0f;
            }
            _pitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);

            CreateInputActions();
        }

        private void OnEnable()
        {
            _playerActions?.Enable();
        }

        private void OnDisable()
        {
            _playerActions?.Disable();
        }

        private void OnDestroy()
        {
            _playerActions?.Dispose();
        }

        private void Start()
        {
            LockCursor();
        }

        private void Update()
        {
            if (!UpdateCursorLockState())
            {
                HandleLook();
            }

            HandleCrouch();
            HandleMovement();
        }

        private void CreateInputActions()
        {
            _playerActions = new InputActionMap("Player");

            _moveAction = _playerActions.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddBinding("<Gamepad>/leftStick");

            _lookAction = _playerActions.AddAction("Look", InputActionType.Value, expectedControlLayout: "Vector2");
            _lookAction.AddBinding("<Mouse>/delta");
            _lookAction.AddBinding("<Gamepad>/rightStick");

            _runAction = _playerActions.AddAction("Run", InputActionType.Button);
            _runAction.AddBinding("<Keyboard>/leftShift");

            _crouchAction = _playerActions.AddAction("Crouch", InputActionType.Button);
            _crouchAction.AddBinding("<Keyboard>/leftCtrl");
            _crouchAction.AddBinding("<Keyboard>/c");

            _unlockCursorAction = _playerActions.AddAction("UnlockCursor", InputActionType.Button);
            _unlockCursorAction.AddBinding("<Keyboard>/escape");

            _lockCursorAction = _playerActions.AddAction("LockCursor", InputActionType.Button);
            _lockCursorAction.AddBinding("<Mouse>/leftButton");
        }

        private bool UpdateCursorLockState()
        {
            if (_unlockCursorAction.WasPressedThisFrame())
            {
                UnlockCursor();
                return true;
            }

            if (Cursor.lockState != CursorLockMode.Locked && _lockCursorAction.WasPressedThisFrame())
            {
                LockCursor();
                // Skip mouse look on the re-lock click frame to avoid a sudden camera jump.
                return true;
            }

            return false;
        }

        private void HandleLook()
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            Vector2 lookInput = _lookAction.ReadValue<Vector2>();
            if (lookInput.sqrMagnitude <= 0.0f)
            {
                return;
            }

            bool isGamepad = _lookAction.activeControl?.device is Gamepad;
            Vector2 lookDelta = isGamepad
                ? lookInput * (gamepadLookSensitivity * Time.deltaTime)
                : lookInput * mouseSensitivity;

            transform.Rotate(Vector3.up * lookDelta.x);

            _pitch = Mathf.Clamp(_pitch - lookDelta.y, minPitch, maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0.0f, 0.0f);
        }

        private void HandleCrouch()
        {
            bool wantsToCrouch = _crouchAction.IsPressed();

            if (wantsToCrouch)
            {
                IsCrouching = true;
            }
            else if (IsCrouching && CanStandUp())
            {
                IsCrouching = false;
            }

            float targetHeight = IsCrouching ? crouchedHeight : standingHeight;
            float targetEyeHeight = IsCrouching ? crouchedEyeHeight : standingEyeHeight;
            float lerpFactor = 1.0f - Mathf.Exp(-crouchTransitionSpeed * Time.deltaTime);

            _currentHeight = Mathf.Lerp(_currentHeight, targetHeight, lerpFactor);
            _currentEyeHeight = Mathf.Lerp(_currentEyeHeight, targetEyeHeight, lerpFactor);

            ApplyHeightAndCamera(_currentHeight, _currentEyeHeight);
        }

        private void HandleMovement()
        {
            Vector2 moveInput = _moveAction.ReadValue<Vector2>();
            if (moveInput.sqrMagnitude > 1.0f)
            {
                moveInput.Normalize();
            }

            bool hasMoveInput = moveInput.sqrMagnitude > 0.001f;
            IsRunning = _runAction.IsPressed() && !IsCrouching && hasMoveInput;

            float targetSpeed = IsCrouching ? crouchSpeed : (IsRunning ? runSpeed : walkSpeed);
            Vector3 moveDirection = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
            Vector3 velocity = moveDirection * targetSpeed;

            if (_controller.isGrounded && _verticalVelocity < 0.0f)
            {
                _verticalVelocity = groundedStickVelocity;
            }
            else
            {
                _verticalVelocity += gravity * Time.deltaTime;
            }

            velocity.y = _verticalVelocity;
            _controller.Move(velocity * Time.deltaTime);

            IsGrounded = _controller.isGrounded;
            Vector3 horizontalVelocity = new Vector3(_controller.velocity.x, 0.0f, _controller.velocity.z);
            CurrentSpeed = horizontalVelocity.magnitude;
        }

        private void ApplyHeightAndCamera(float height, float eyeHeight)
        {
            Vector3 center = _controller.center;
            center.y = _baseBottomLocalY + (height * 0.5f);
            _controller.height = height;
            _controller.center = center;

            Vector3 pivotLocalPos = cameraPivot.localPosition;
            pivotLocalPos.y = _baseBottomLocalY + eyeHeight;
            cameraPivot.localPosition = pivotLocalPos;
        }

        private bool CanStandUp()
        {
            float checkRadius = Mathf.Max(0.01f, _controller.radius - ceilingCheckInset);
            Vector3 center = _controller.center;

            // Check only the headroom volume between the current capsule top and standing top.
            Vector3 currentTopLocal = new Vector3(center.x, _baseBottomLocalY + _currentHeight - _controller.radius, center.z);
            Vector3 standingTopLocal = new Vector3(center.x, _baseBottomLocalY + standingHeight - _controller.radius, center.z);

            Vector3 point0 = transform.TransformPoint(currentTopLocal);
            Vector3 point1 = transform.TransformPoint(standingTopLocal);

            int hitCount = Physics.OverlapCapsuleNonAlloc(
                point0,
                point1,
                checkRadius,
                _ceilingHits,
                ceilingMask,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < hitCount; i++)
            {
                Collider hit = _ceilingHits[i];
                if (hit != null && !hit.transform.IsChildOf(transform))
                {
                    return false;
                }
            }

            return true;
        }

        private static void LockCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }
}
