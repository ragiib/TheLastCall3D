using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastCall.UI
{
    public class FinalChoiceUI : MonoBehaviour
    {
        public static FinalChoiceUI Active { get; private set; }
        public bool IsShowing => _isShowing;

        private bool _isShowing;
        private FirstPersonController _playerController;
        private InteractionController _interactionController;

        private InputActionMap _inputActions;
        private InputAction _choice1Action;
        private InputAction _choice2Action;

        private Texture2D _bgTexture;
        private GUIStyle _boxStyle;
        private GUIStyle _questionStyle;
        private GUIStyle _buttonStyle;

        private void Awake()
        {
            Active = this;

            _inputActions = new InputActionMap("FinalChoice");
            _choice1Action = _inputActions.AddAction("Choice1", InputActionType.Button);
            _choice1Action.AddBinding("<Keyboard>/1");
            _choice2Action = _inputActions.AddAction("Choice2", InputActionType.Button);
            _choice2Action.AddBinding("<Keyboard>/2");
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
            if (!_isShowing)
            {
                return;
            }

            if (_choice1Action.WasPressedThisFrame())
            {
                ChooseEnding(true);
            }
            else if (_choice2Action.WasPressedThisFrame())
            {
                ChooseEnding(false);
            }
        }

        public void Show()
        {
            if (_isShowing)
            {
                return;
            }

            _isShowing = true;

            _playerController = FindAnyObjectByType<FirstPersonController>();
            if (_playerController != null)
            {
                _playerController.enabled = false;
                _interactionController = _playerController.GetComponent<InteractionController>();
                if (_interactionController != null)
                {
                    _interactionController.enabled = false;
                }
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void ChooseEnding(bool chooseA)
        {
            _isShowing = false;

            if (StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(chooseA ? TestStoryText.FlagEndingA : TestStoryText.FlagEndingB);
                StoryState.Instance.SetFlag(TestStoryText.FlagChapterEnd);
            }
        }

        private void OnGUI()
        {
            if (!_isShowing)
            {
                return;
            }

            EnsureStyles();

            int prevDepth = GUI.depth;
            GUI.depth = -1200;

            float width = Mathf.Min(560.0f, Screen.width - 60.0f);
            float height = 210.0f;
            Rect boxRect = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

            GUI.Box(boxRect, GUIContent.none, _boxStyle);
            GUI.Label(new Rect(boxRect.x + 24.0f, boxRect.y + 22.0f, width - 48.0f, 44.0f), TestStoryText.FinalChoiceQuestion, _questionStyle);

            if (GUI.Button(new Rect(boxRect.x + 36.0f, boxRect.y + 84.0f, width - 72.0f, 42.0f), $"[1]  {TestStoryText.FinalChoiceA}", _buttonStyle))
            {
                ChooseEnding(true);
            }

            if (GUI.Button(new Rect(boxRect.x + 36.0f, boxRect.y + 138.0f, width - 72.0f, 42.0f), $"[2]  {TestStoryText.FinalChoiceB}", _buttonStyle))
            {
                ChooseEnding(false);
            }

            GUI.depth = prevDepth;
        }

        private void EnsureStyles()
        {
            if (_bgTexture == null)
            {
                _bgTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _bgTexture.SetPixel(0, 0, new Color(0.05f, 0.05f, 0.07f, 0.90f));
                _bgTexture.Apply();
                _boxStyle = null;
            }

            if (_boxStyle == null)
            {
                _boxStyle = new GUIStyle(GUI.skin.box);
                _boxStyle.normal.background = _bgTexture;
            }

            if (_questionStyle == null)
            {
                _questionStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 24,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _questionStyle.normal.textColor = new Color(0.95f, 0.93f, 0.88f, 1.0f);
            }

            if (_buttonStyle == null)
            {
                _buttonStyle = new GUIStyle(GUI.skin.button)
                {
                    fontSize = 18,
                    alignment = TextAnchor.MiddleLeft
                };
            }
        }
    }
}
