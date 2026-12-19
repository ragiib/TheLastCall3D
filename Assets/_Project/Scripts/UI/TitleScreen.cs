using TheLastCall.Core;
using TheLastCall.Interaction;
using TheLastCall.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastCall.UI
{
    public class TitleScreen : MonoBehaviour
    {
        public static TitleScreen Active { get; private set; }

        public bool IsShowing => _isShowing;

        private bool _isShowing;
        private float _controlsHintTimer;

        private FirstPersonController _playerController;
        private InteractionController _interactionController;
        private InputActionMap _inputActions;
        private InputAction _beginAction;

        private Texture2D _bgTexture;
        private GUIStyle _titleStyle;
        private GUIStyle _promptStyle;
        private GUIStyle _noteStyle;
        private GUIStyle _hintStyle;

        private void Awake()
        {
            Active = this;

            _inputActions = new InputActionMap("TitleScreen");
            _beginAction = _inputActions.AddAction("Begin", InputActionType.Button);
            _beginAction.AddBinding("<Keyboard>/enter");
            _beginAction.AddBinding("<Keyboard>/numpadEnter");
        }

        private void Start()
        {
            _playerController = FindAnyObjectByType<FirstPersonController>();
            if (_playerController != null)
            {
                _interactionController = _playerController.GetComponent<InteractionController>();
            }

            if (GameFlow.ShouldSkipTitleOnNextLoad())
            {
                _isShowing = false;
                _controlsHintTimer = 8.0f;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return;
            }

            _isShowing = true;
            SetGameplayEnabled(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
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
            if (_bgTexture != null)
            {
                Destroy(_bgTexture);
                _bgTexture = null;
            }

            if (Active == this)
            {
                Active = null;
            }
        }

        private void Update()
        {
            if (_isShowing)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                SetGameplayEnabled(false);

                if (_beginAction.WasPressedThisFrame())
                {
                    BeginGame();
                }
                return;
            }

            if (_controlsHintTimer > 0.0f)
            {
                _controlsHintTimer -= Time.deltaTime;
            }
        }

        private void BeginGame()
        {
            _isShowing = false;
            _controlsHintTimer = 8.0f;
            SetGameplayEnabled(true);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (ScreenFader.Instance != null)
            {
                ScreenFader.Instance.FadeIn(1.2f);
            }
        }

        private void SetGameplayEnabled(bool isEnabled)
        {
            if (_playerController != null)
            {
                _playerController.enabled = isEnabled;
            }

            if (_interactionController != null)
            {
                _interactionController.enabled = isEnabled;
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (_isShowing)
            {
                int prevDepth = GUI.depth;
                GUI.depth = -1500;

                GUI.DrawTexture(new Rect(0.0f, 0.0f, Screen.width, Screen.height), _bgTexture);

                float w = Mathf.Min(760.0f, Screen.width - 60.0f);
                float cx = (Screen.width - w) * 0.5f;
                float cy = Screen.height * 0.34f;

                GUI.Label(new Rect(cx, cy, w, 72.0f), "THE LAST CALL", _titleStyle);
                GUI.Label(new Rect(cx, cy + 86.0f, w, 40.0f), "Press Enter to begin", _promptStyle);
                GUI.Label(new Rect(cx, Screen.height - 86.0f, w, 32.0f), "Use headphones.", _noteStyle);

                GUI.depth = prevDepth;
                return;
            }

            if (_controlsHintTimer > 0.0f && Cursor.lockState == CursorLockMode.Locked)
            {
                Rect hintRect = new Rect(0.0f, Screen.height - 34.0f, Screen.width, 28.0f);
                GUI.Label(hintRect, "WASD move  |  Shift run  |  Ctrl/C crouch  |  E interact  |  F flashlight  |  P pause  |  Esc cursor", _hintStyle);
            }
        }

        private void EnsureStyles()
        {
            if (_bgTexture == null)
            {
                _bgTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _bgTexture.SetPixel(0, 0, new Color(0.02f, 0.02f, 0.03f, 0.96f));
                _bgTexture.Apply();
            }

            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 48,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _titleStyle.normal.textColor = new Color(0.92f, 0.90f, 0.86f, 1.0f);
            }

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 22,
                    alignment = TextAnchor.MiddleCenter
                };
                _promptStyle.normal.textColor = new Color(0.82f, 0.80f, 0.75f, 1.0f);
            }

            if (_noteStyle == null)
            {
                _noteStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    alignment = TextAnchor.MiddleCenter
                };
                _noteStyle.normal.textColor = new Color(0.60f, 0.60f, 0.62f, 1.0f);
            }

            if (_hintStyle == null)
            {
                _hintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter
                };
                _hintStyle.normal.textColor = new Color(0.85f, 0.84f, 0.80f, 0.85f);
            }
        }
    }
}
