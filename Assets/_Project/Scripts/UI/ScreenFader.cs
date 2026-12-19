using System.Collections;
using UnityEngine;

namespace TheLastCall.UI
{
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        public float Alpha => _alpha;

        private float _alpha;
        private Texture2D _blackTexture;
        private Coroutine _fadeCoroutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeBeforeSceneLoad()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject obj = new GameObject(nameof(ScreenFader));
            obj.AddComponent<ScreenFader>();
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
            if (_blackTexture != null)
            {
                Destroy(_blackTexture);
                _blackTexture = null;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public Coroutine FadeOut(float duration)
        {
            return StartFade(1.0f, duration);
        }

        public Coroutine FadeIn(float duration)
        {
            return StartFade(0.0f, duration);
        }

        public IEnumerator FadeOutRoutine(float duration)
        {
            yield return FadeRoutine(1.0f, duration);
        }

        public IEnumerator FadeInRoutine(float duration)
        {
            yield return FadeRoutine(0.0f, duration);
        }

        private Coroutine StartFade(float targetAlpha, float duration)
        {
            if (_fadeCoroutine != null)
            {
                StopCoroutine(_fadeCoroutine);
            }

            _fadeCoroutine = StartCoroutine(FadeRoutine(targetAlpha, duration));
            return _fadeCoroutine;
        }

        private IEnumerator FadeRoutine(float targetAlpha, float duration)
        {
            float startAlpha = _alpha;
            float safeDuration = Mathf.Max(0.01f, duration);
            float elapsed = 0.0f;

            while (elapsed < safeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                _alpha = Mathf.Lerp(startAlpha, targetAlpha, Mathf.Clamp01(elapsed / safeDuration));
                yield return null;
            }

            _alpha = targetAlpha;
            _fadeCoroutine = null;
        }

        private void OnGUI()
        {
            if (_alpha <= 0.001f)
            {
                return;
            }

            if (_blackTexture == null)
            {
                _blackTexture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
                {
                    hideFlags = HideFlags.HideAndDontSave
                };
                _blackTexture.SetPixel(0, 0, Color.black);
                _blackTexture.Apply();
            }

            Color prev = GUI.color;
            int prevDepth = GUI.depth;
            GUI.depth = -1000;
            GUI.color = new Color(1.0f, 1.0f, 1.0f, _alpha);
            GUI.DrawTexture(new Rect(0.0f, 0.0f, Screen.width, Screen.height), _blackTexture);
            GUI.color = prev;
            GUI.depth = prevDepth;
        }
    }
}
