using System.Collections.Generic;
using UnityEngine;

namespace TheLastCall.UI
{
    public class SubtitleSystem : MonoBehaviour
    {
        public static SubtitleSystem Instance { get; private set; }

        [Header("Display")]
        [SerializeField] private int fontSize = 20;
        [SerializeField] private float bottomMargin = 48.0f;
        [SerializeField] private float maxWidthFraction = 0.7f;

        private readonly Queue<SubtitleEntry> _queue = new Queue<SubtitleEntry>();
        private SubtitleEntry _current;
        private float _remainingTime;

        private Texture2D _bgTexture;
        private GUIStyle _boxStyle;
        private GUIStyle _textStyle;
        private GUIStyle _shadowStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeBeforeSceneLoad()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject obj = new GameObject(nameof(SubtitleSystem));
            obj.AddComponent<SubtitleSystem>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_bgTexture != null)
            {
                Destroy(_bgTexture);
                _bgTexture = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (_current != null)
            {
                _remainingTime -= Time.deltaTime;
                if (_remainingTime <= 0.0f)
                {
                    _current = null;
                }
            }

            if (_current == null && _queue.Count > 0)
            {
                _current = _queue.Dequeue();
                _remainingTime = _current.Duration;
            }
        }

        public void Show(string speaker, string text, float duration = 3.0f)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }

            _queue.Enqueue(new SubtitleEntry(speaker, text, Mathf.Max(0.5f, duration)));
        }

        public void Clear()
        {
            _queue.Clear();
            _current = null;
            _remainingTime = 0.0f;
        }

        private void OnGUI()
        {
            if (_current == null)
            {
                return;
            }

            EnsureStyles();

            string displayText = string.IsNullOrEmpty(_current.Speaker)
                ? _current.Text
                : $"{_current.Speaker}: {_current.Text}";

            GUIContent content = new GUIContent(displayText);
            float maxWidth = Mathf.Min(820.0f, Screen.width * maxWidthFraction);
            float paddingX = 20.0f;
            float paddingY = 10.0f;
            float textWidth = maxWidth - (paddingX * 2.0f);
            float textHeight = _textStyle.CalcHeight(content, textWidth);

            float boxWidth = Mathf.Min(maxWidth, Mathf.Max(220.0f, _textStyle.CalcSize(content).x + (paddingX * 2.0f)));
            float boxHeight = textHeight + (paddingY * 2.0f);

            Rect boxRect = new Rect(
                (Screen.width - boxWidth) * 0.5f,
                Screen.height - bottomMargin - boxHeight,
                boxWidth,
                boxHeight);

            GUI.Box(boxRect, GUIContent.none, _boxStyle);

            Rect textRect = new Rect(boxRect.x + paddingX, boxRect.y + paddingY, boxWidth - (paddingX * 2.0f), textHeight);
            Rect shadowRect = new Rect(textRect.x + 1.0f, textRect.y + 1.0f, textRect.width, textRect.height);

            GUI.Label(shadowRect, content, _shadowStyle);
            GUI.Label(textRect, content, _textStyle);
        }

        private void EnsureStyles()
        {
            if (_bgTexture == null)
            {
                _bgTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _bgTexture.SetPixel(0, 0, new Color(0.0f, 0.0f, 0.0f, 0.74f));
                _bgTexture.Apply();
                _boxStyle = null;
            }

            if (_boxStyle == null)
            {
                _boxStyle = new GUIStyle(GUI.skin.box);
                _boxStyle.normal.background = _bgTexture;
            }

            if (_textStyle == null)
            {
                _textStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = fontSize,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    richText = false
                };
                _textStyle.normal.textColor = new Color(0.95f, 0.94f, 0.90f, 1.0f);
            }

            if (_shadowStyle == null)
            {
                _shadowStyle = new GUIStyle(_textStyle);
                _shadowStyle.normal.textColor = new Color(0.0f, 0.0f, 0.0f, 0.9f);
            }
        }
    }
}
