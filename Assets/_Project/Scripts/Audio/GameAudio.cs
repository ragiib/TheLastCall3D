using System;
using System.Collections;
using UnityEngine;

namespace TheLastCall.Audio
{
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        public static event Action<Vector3, float> OnNoise;

        [Header("Mixer")]
        [Range(0.0f, 1.0f)]
        [SerializeField] private float masterVolume = 0.6f;
        [SerializeField] private int poolSize = 16;

        [Header("Optional Clip Overrides")]
        [SerializeField] private AudioClip rainLoopOverride;
        [SerializeField] private AudioClip thunderOverride;
        [SerializeField] private AudioClip[] footstepWoodOverrides;
        [SerializeField] private AudioClip doorCreakOverride;
        [SerializeField] private AudioClip doorSlamOverride;
        [SerializeField] private AudioClip distantThumpOverride;

        public float MasterVolume
        {
            get => masterVolume;
            set => masterVolume = Mathf.Clamp01(value);
        }

        public float SilenceMultiplier => _silenceMultiplier;
        public float EffectiveVolumeMultiplier => masterVolume * _silenceMultiplier;

        public AudioClip RainLoopClip => rainLoopOverride != null ? rainLoopOverride : ProceduralSounds.RainLoop;
        public AudioClip ThunderClip => thunderOverride != null ? thunderOverride : ProceduralSounds.Thunder;
        public AudioClip DoorCreakClip => doorCreakOverride != null ? doorCreakOverride : ProceduralSounds.DoorCreak;
        public AudioClip DoorSlamClip => doorSlamOverride != null ? doorSlamOverride : ProceduralSounds.DoorSlam;
        public AudioClip DistantThumpClip => distantThumpOverride != null ? distantThumpOverride : ProceduralSounds.DistantThump;

        private AudioSource[] _pool;
        private float[] _poolBaseVolumes;
        private AudioSource _uiSource;
        private float _uiBaseVolume = 1.0f;
        private int _nextPoolIndex;

        private float _silenceMultiplier = 1.0f;
        private Coroutine _silenceCoroutine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeBeforeSceneLoad()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject audioObject = new GameObject(nameof(GameAudio));
            audioObject.AddComponent<GameAudio>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadResourceOverrides();
            InitializeSources();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            float multiplier = EffectiveVolumeMultiplier;

            if (_uiSource != null && _uiSource.isPlaying)
            {
                _uiSource.volume = _uiBaseVolume * multiplier;
            }

            if (_pool == null)
            {
                return;
            }

            for (int i = 0; i < _pool.Length; i++)
            {
                if (_pool[i] != null && _pool[i].isPlaying)
                {
                    _pool[i].volume = _poolBaseVolumes[i] * multiplier;
                }
            }
        }

        public static void RaiseNoise(Vector3 position, float loudness)
        {
            OnNoise?.Invoke(position, loudness);
        }

        public AudioClip GetFootstepWoodClip()
        {
            if (footstepWoodOverrides != null && footstepWoodOverrides.Length > 0)
            {
                int index = UnityEngine.Random.Range(0, footstepWoodOverrides.Length);
                if (footstepWoodOverrides[index] != null)
                {
                    return footstepWoodOverrides[index];
                }
            }

            return ProceduralSounds.GetFootstepWood();
        }

        public void Play3D(AudioClip clip, Vector3 position, float volume, float pitch = 1.0f)
        {
            if (clip == null || _pool == null || _pool.Length == 0)
            {
                return;
            }

            int index = AcquirePoolIndex();
            AudioSource source = _pool[index];
            source.transform.position = position;
            source.clip = clip;
            source.pitch = pitch;
            _poolBaseVolumes[index] = Mathf.Clamp01(volume);
            source.volume = _poolBaseVolumes[index] * EffectiveVolumeMultiplier;
            source.Play();
        }

        public void PlayUI(AudioClip clip, float volume)
        {
            if (clip == null || _uiSource == null)
            {
                return;
            }

            _uiBaseVolume = Mathf.Clamp01(volume);
            _uiSource.volume = _uiBaseVolume * EffectiveVolumeMultiplier;
            _uiSource.clip = clip;
            _uiSource.Play();
        }

        public void Silence(float duration, float fadeTime)
        {
            if (_silenceCoroutine != null)
            {
                StopCoroutine(_silenceCoroutine);
            }

            _silenceCoroutine = StartCoroutine(SilenceRoutine(Mathf.Max(0.0f, duration), Mathf.Max(0.01f, fadeTime)));
        }

        private IEnumerator SilenceRoutine(float duration, float fadeTime)
        {
            const float duckTarget = 0.02f;

            yield return FadeSilenceTo(duckTarget, fadeTime);
            yield return new WaitForSeconds(duration);
            yield return FadeSilenceTo(1.0f, fadeTime);

            _silenceCoroutine = null;
        }

        private IEnumerator FadeSilenceTo(float target, float fadeTime)
        {
            float start = _silenceMultiplier;
            float elapsed = 0.0f;

            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                _silenceMultiplier = Mathf.Lerp(start, target, Mathf.Clamp01(elapsed / fadeTime));
                yield return null;
            }

            _silenceMultiplier = target;
        }

        private int AcquirePoolIndex()
        {
            for (int i = 0; i < _pool.Length; i++)
            {
                int candidate = (_nextPoolIndex + i) % _pool.Length;
                if (!_pool[candidate].isPlaying)
                {
                    _nextPoolIndex = (candidate + 1) % _pool.Length;
                    return candidate;
                }
            }

            int fallback = _nextPoolIndex;
            _nextPoolIndex = (_nextPoolIndex + 1) % _pool.Length;
            return fallback;
        }

        private void LoadResourceOverrides()
        {
            if (rainLoopOverride == null)
            {
                rainLoopOverride = TryLoadOverride("Rain");
            }

            if (thunderOverride == null)
            {
                thunderOverride = TryLoadOverride("Thunder");
            }

            if (footstepWoodOverrides == null || footstepWoodOverrides.Length == 0)
            {
                AudioClip footstep = TryLoadOverride("Footstep_Wood");
                if (footstep != null)
                {
                    footstepWoodOverrides = new[] { footstep };
                }
            }

            if (doorCreakOverride == null)
            {
                doorCreakOverride = TryLoadOverride("Door_Creak");
            }

            if (doorSlamOverride == null)
            {
                doorSlamOverride = TryLoadOverride("Door_Slam");
            }

            if (distantThumpOverride == null)
            {
                distantThumpOverride = TryLoadOverride("Distant_Thump");
            }
        }

        private static AudioClip TryLoadOverride(string clipName)
        {
            AudioClip loaded = Resources.Load<AudioClip>("Audio/" + clipName);
            if (loaded != null)
            {
                Debug.Log($"[GameAudio] Using clip {clipName}");
            }
            return loaded;
        }

        private void InitializeSources()
        {
            GameObject uiObject = new GameObject("UI_AudioSource");
            uiObject.transform.SetParent(transform, false);
            _uiSource = uiObject.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.loop = false;
            _uiSource.spatialBlend = 0.0f;

            int count = Mathf.Max(1, poolSize);
            _pool = new AudioSource[count];
            _poolBaseVolumes = new float[count];

            for (int i = 0; i < count; i++)
            {
                GameObject sourceObject = new GameObject($"Pooled3D_{i:00}");
                sourceObject.transform.SetParent(transform, false);
                AudioSource source = sourceObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.loop = false;
                source.spatialBlend = 1.0f;
                source.rolloffMode = AudioRolloffMode.Logarithmic;
                source.minDistance = 2.0f;
                source.maxDistance = 40.0f;
                source.dopplerLevel = 0.0f;
                _pool[i] = source;
            }
        }
    }
}
