using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastCall.UI
{
    public class NoteReaderUI : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FirstPersonController playerController;
        [SerializeField] private InteractionController interactionController;

        public bool IsOpen => _activeNote != null;

        private InputActionMap _inputActions;
        private InputAction _closeAction;

        private ReadableNote _activeNote;
        private int _openedFrame;
        private bool _restorePending;
        private bool _playerWasEnabled;
        private bool _interactionWasEnabled;
        private CursorLockMode _previousLockState;
        private bool _previousCursorVisible;

        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _hintStyle;

        private void Awake()
        {
            if (playerController == null)
            {
                playerController = GetComponent<FirstPersonController>();
            }

            if (interactionController == null)
            {
                interactionController = GetComponent<InteractionController>();
            }

            _inputActions = new InputActionMap("NoteReader");
            _closeAction = _inputActions.AddAction("Close", InputActionType.Button);
            _closeAction.AddBinding("<Keyboard>/e");
            _closeAction.AddBinding("<Keyboard>/escape");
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
                RestoreState();
                return;
            }

            // Ignore the frame the note opened so the same E press does not immediately close it.
            if (_activeNote != null && Time.frameCount > _openedFrame && _closeAction.WasPressedThisFrame())
            {
                _activeNote = null;
                // Wait one frame before re-enabling controllers so E/Esc does not bleed through.
                _restorePending = true;
            }
        }

        public void Open(ReadableNote note)
        {
            if (note == null || _activeNote != null || _restorePending)
            {
                return;
            }

            _activeNote = note;
            _openedFrame = Time.frameCount;

            _previousLockState = Cursor.lockState;
            _previousCursorVisible = Cursor.visible;

            if (playerController != null)
            {
                _playerWasEnabled = playerController.enabled;
                playerController.enabled = false;
            }

            if (interactionController != null)
            {
                _interactionWasEnabled = interactionController.enabled;
                interactionController.enabled = false;
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (!string.IsNullOrEmpty(note.FlagToSet) && StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(note.FlagToSet);
            }
        }

        private void RestoreState()
        {
            _restorePending = false;

            if (playerController != null)
            {
                playerController.enabled = _playerWasEnabled;
            }

            if (interactionController != null)
            {
                interactionController.enabled = _interactionWasEnabled;
            }

            Cursor.lockState = _previousLockState;
            Cursor.visible = _previousCursorVisible;
        }

        private void OnGUI()
        {
            if (_activeNote == null)
            {
                return;
            }

            EnsureStyles();

            Color prevColor = GUI.color;
            GUI.color = new Color(0.0f, 0.0f, 0.0f, 0.65f);
            GUI.DrawTexture(new Rect(0.0f, 0.0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = prevColor;

            float width = Mathf.Min(560.0f, Screen.width - 40.0f);
            float height = Mathf.Min(420.0f, Screen.height - 40.0f);
            Rect boxRect = new Rect(
                (Screen.width - width) * 0.5f,
                (Screen.height - height) * 0.5f,
                width,
                height);

            GUI.Box(boxRect, GUIContent.none, _boxStyle);

            float padding = 24.0f;
            float innerWidth = width - (padding * 2.0f);

            Rect titleRect = new Rect(boxRect.x + padding, boxRect.y + padding, innerWidth, 34.0f);
            GUI.Label(titleRect, _activeNote.Title, _titleStyle);

            float bodyTop = titleRect.yMax + 12.0f;
            float hintHeight = 28.0f;
            float bodyHeight = Mathf.Max(40.0f, boxRect.yMax - padding - hintHeight - 10.0f - bodyTop);
            Rect bodyRect = new Rect(boxRect.x + padding, bodyTop, innerWidth, bodyHeight);
            GUI.Label(bodyRect, _activeNote.Body, _bodyStyle);

            Rect hintRect = new Rect(boxRect.x + padding, boxRect.yMax - padding - hintHeight, innerWidth, hintHeight);
            GUI.Label(hintRect, "[E] Close", _hintStyle);
        }

        private void EnsureStyles()
        {
            if (_boxStyle == null)
            {
                Texture2D bgTex = new Texture2D(1, 1);
                bgTex.SetPixel(0, 0, new Color(0.11f, 0.10f, 0.09f, 0.96f));
                bgTex.Apply();

                _boxStyle = new GUIStyle(GUI.skin.box);
                _boxStyle.normal.background = bgTex;
            }

            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 22,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft,
                    wordWrap = true
                };
                _titleStyle.normal.textColor = new Color(0.95f, 0.92f, 0.85f, 1.0f);
            }

            if (_bodyStyle == null)
            {
                _bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true
                };
                _bodyStyle.normal.textColor = new Color(0.88f, 0.86f, 0.80f, 1.0f);
            }

            if (_hintStyle == null)
            {
                _hintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    alignment = TextAnchor.MiddleRight
                };
                _hintStyle.normal.textColor = new Color(0.75f, 0.72f, 0.65f, 1.0f);
            }
        }
    }
}
