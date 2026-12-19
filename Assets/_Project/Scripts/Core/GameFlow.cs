using System.Collections;
using TheLastCall.AI;
using TheLastCall.Audio;
using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using TheLastCall.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TheLastCall.Core
{
    public class GameFlow : MonoBehaviour
    {
        public static GameFlow Active { get; private set; }
        public bool IsPaused => _isPaused;
        public bool IsShowingEnding => _showingEnding;

        private static bool _skipTitleOnNextLoad;

        private bool _subscribed;
        private bool _isPaused;
        private bool _showingEnding;
        private bool _endingA;
        private float _savedListenerVolume = 1.0f;

        private InputActionMap _inputActions;
        private InputAction _pauseAction;
        private InputAction _restartAction;
        private InputAction _quitAction;

        private Texture2D _bgTexture;
        private GUIStyle _titleStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _hintStyle;

        public static bool ShouldSkipTitleOnNextLoad()
        {
            if (_skipTitleOnNextLoad)
            {
                _skipTitleOnNextLoad = false;
                return true;
            }

            return false;
        }

        private void Awake()
        {
            Active = this;

            _inputActions = new InputActionMap("GameFlow");
            _pauseAction = _inputActions.AddAction("Pause", InputActionType.Button);
            _pauseAction.AddBinding("<Keyboard>/p");
            _restartAction = _inputActions.AddAction("Restart", InputActionType.Button);
            _restartAction.AddBinding("<Keyboard>/r");
            _quitAction = _inputActions.AddAction("Quit", InputActionType.Button);
            _quitAction.AddBinding("<Keyboard>/escape");
        }

        private void OnEnable()
        {
            _inputActions?.Enable();
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            Time.timeScale = 1.0f;
            AudioListener.volume = 1.0f;
        }

        private void OnDisable()
        {
            _inputActions?.Disable();
            if (_subscribed && StoryState.Instance != null)
            {
                StoryState.Instance.OnChanged -= HandleFlagChanged;
                _subscribed = false;
            }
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
            if (_showingEnding)
            {
                if (_restartAction.WasPressedThisFrame())
                {
                    Restart();
                }
                else if (_quitAction.WasPressedThisFrame())
                {
                    QuitGame();
                }
                return;
            }

            bool onTitle = TitleScreen.Active != null && TitleScreen.Active.IsShowing;
            bool inChoice = FinalChoiceUI.Active != null && FinalChoiceUI.Active.IsShowing;
            if (onTitle || inChoice)
            {
                return;
            }

            if (_pauseAction.WasPressedThisFrame())
            {
                SetPaused(!_isPaused);
            }
            else if (_isPaused)
            {
                if (_restartAction.WasPressedThisFrame())
                {
                    Restart();
                }
                else if (_quitAction.WasPressedThisFrame())
                {
                    QuitGame();
                }
            }
        }

        public void SetPaused(bool paused)
        {
            _isPaused = paused;
            Time.timeScale = paused ? 0.0f : 1.0f;

            if (paused)
            {
                _savedListenerVolume = AudioListener.volume;
                AudioListener.volume = 0.15f;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                AudioListener.volume = _savedListenerVolume;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        public void Restart()
        {
            _isPaused = false;
            _showingEnding = false;
            Time.timeScale = 1.0f;
            AudioListener.volume = 1.0f;
            _skipTitleOnNextLoad = true;

            StoryState.Instance?.ResetAll();
            SubtitleSystem.Instance?.Clear();
            TensionSystem.ResetTension();
            StalkerEntity.Active?.Deactivate();

            if (ScreenFader.Instance != null)
            {
                ScreenFader.Instance.FadeIn(0.4f);
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void TrySubscribe()
        {
            if (!_subscribed && StoryState.Instance != null)
            {
                StoryState.Instance.OnChanged += HandleFlagChanged;
                _subscribed = true;
            }
        }

        private void HandleFlagChanged(string flag)
        {
            if (StoryState.Instance == null)
            {
                return;
            }

            // Trigger hall photo swap automatically after reading the living room note and viewing the hall photo.
            if (!StoryState.Instance.HasFlag(TestStoryText.FlagPhotosChanged) &&
                StoryState.Instance.HasFlag(StoryFlags.NoteRead_1) &&
                StoryState.Instance.HasFlag(TestStoryText.FlagHallPhotoSeen))
            {
                StoryState.Instance.SetFlag(TestStoryText.FlagPhotosChanged);
                Debug.Log("[GameFlow] PhotosChanged set.");
            }

            if (!_showingEnding &&
                (flag == TestStoryText.FlagChapterEnd || flag == null) &&
                StoryState.Instance.HasFlag(TestStoryText.FlagChapterEnd))
            {
                _endingA = StoryState.Instance.HasFlag(TestStoryText.FlagEndingA);
                StartCoroutine(EndingRoutine());
            }
        }

        private IEnumerator EndingRoutine()
        {
            _showingEnding = true;
            _isPaused = false;
            Time.timeScale = 1.0f;

            StalkerEntity.Active?.Deactivate();
            TensionSystem.ResetTension();

            FirstPersonController player = FindAnyObjectByType<FirstPersonController>();
            if (player != null)
            {
                player.enabled = false;
                InteractionController ic = player.GetComponent<InteractionController>();
                if (ic != null)
                {
                    ic.enabled = false;
                }
            }

            if (ScreenFader.Instance != null)
            {
                yield return ScreenFader.Instance.FadeOutRoutine(1.0f);
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void OnGUI()
        {
            if (!_showingEnding && !_isPaused)
            {
                return;
            }

            EnsureStyles();
            int prevDepth = GUI.depth;
            GUI.depth = -1800;

            Color prevColor = GUI.color;
            GUI.color = new Color(1.0f, 1.0f, 1.0f, _showingEnding ? 1.0f : 0.78f);
            GUI.DrawTexture(new Rect(0.0f, 0.0f, Screen.width, Screen.height), _bgTexture);
            GUI.color = prevColor;

            float w = Mathf.Min(720.0f, Screen.width - 80.0f);
            float cx = (Screen.width - w) * 0.5f;

            if (_showingEnding)
            {
                string title = _endingA ? TestStoryText.EndingATitle : TestStoryText.EndingBTitle;
                string body = _endingA ? TestStoryText.EndingABody : TestStoryText.EndingBBody;

                GUI.Label(new Rect(cx, Screen.height * 0.34f, w, 64.0f), title, _titleStyle);
                GUI.Label(new Rect(cx, (Screen.height * 0.34f) + 78.0f, w, 160.0f), body, _bodyStyle);
                GUI.Label(new Rect(cx, Screen.height - 96.0f, w, 40.0f), "Press R to play again     Esc to quit", _hintStyle);
            }
            else
            {
                GUI.Label(new Rect(cx, Screen.height * 0.38f, w, 60.0f), "Paused", _titleStyle);
                GUI.Label(new Rect(cx, (Screen.height * 0.38f) + 72.0f, w, 40.0f), "P to resume  |  R to restart  |  Esc to quit", _hintStyle);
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
                _bgTexture.SetPixel(0, 0, Color.black);
                _bgTexture.Apply();
            }

            if (_titleStyle == null)
            {
                _titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 36,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _titleStyle.normal.textColor = new Color(0.95f, 0.93f, 0.88f, 1.0f);
            }

            if (_bodyStyle == null)
            {
                _bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    alignment = TextAnchor.UpperCenter,
                    wordWrap = true
                };
                _bodyStyle.normal.textColor = new Color(0.84f, 0.82f, 0.78f, 1.0f);
            }

            if (_hintStyle == null)
            {
                _hintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    alignment = TextAnchor.MiddleCenter
                };
                _hintStyle.normal.textColor = new Color(0.72f, 0.72f, 0.72f, 1.0f);
            }
        }
    }
}
