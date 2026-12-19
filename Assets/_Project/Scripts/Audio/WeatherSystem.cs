using System.Collections;
using UnityEngine;

namespace TheLastCall.Audio
{
    public class WeatherSystem : MonoBehaviour
    {
        [Header("Rain")]
        [Range(0.0f, 1.0f)]
        [SerializeField] private float rainVolume = 0.2f;

        [Header("Lightning & Thunder")]
        [SerializeField] private float minThunderInterval = 25.0f;
        [SerializeField] private float maxThunderInterval = 70.0f;
        [SerializeField] private float minThunderDelay = 0.5f;
        [SerializeField] private float maxThunderDelay = 3.0f;
        [Range(0.0f, 1.0f)]
        [SerializeField] private float maxThunderVolume = 0.65f;
        [SerializeField] private float flashDuration = 0.25f;
        [SerializeField] private float flashMultiplierMin = 2.0f;
        [SerializeField] private float flashMultiplierMax = 3.0f;
        [SerializeField] private Light mainDirectionalLight;

        private AudioSource _rainSource;
        private AudioSource _thunderSource;
        private float _activeThunderVolume;
        private float _nextThunderTimer;

        private bool _isFlashing;
        private float _savedLightIntensity;
        private float _savedAmbientIntensity;
        private Color _savedAmbientLight;
        private Coroutine _lightningCoroutine;

        private void Start()
        {
            if (mainDirectionalLight == null)
            {
                mainDirectionalLight = FindMainDirectionalLight();
            }

            CreateAudioSources();
            ScheduleNextThunder();
        }

        private void OnDisable()
        {
            if (_isFlashing)
            {
                RestoreLighting();
            }
        }

        private void Update()
        {
            float multiplier = GameAudio.Instance != null ? GameAudio.Instance.EffectiveVolumeMultiplier : 1.0f;

            if (_rainSource != null)
            {
                _rainSource.volume = rainVolume * multiplier;
            }

            if (_thunderSource != null && _thunderSource.isPlaying)
            {
                _thunderSource.volume = _activeThunderVolume * multiplier;
            }

            _nextThunderTimer -= Time.deltaTime;
            if (_nextThunderTimer <= 0.0f)
            {
                TriggerLightning();
            }
        }

        public void TriggerLightning()
        {
            ScheduleNextThunder();

            if (_lightningCoroutine != null)
            {
                StopCoroutine(_lightningCoroutine);
                if (_isFlashing)
                {
                    RestoreLighting();
                }
            }

            _lightningCoroutine = StartCoroutine(LightningRoutine());
        }

        private void CreateAudioSources()
        {
            GameObject rainObject = new GameObject("Rain_AudioSource");
            rainObject.transform.SetParent(transform, false);
            _rainSource = rainObject.AddComponent<AudioSource>();
            _rainSource.spatialBlend = 0.0f;
            _rainSource.loop = true;
            _rainSource.playOnAwake = false;
            _rainSource.clip = GameAudio.Instance != null ? GameAudio.Instance.RainLoopClip : ProceduralSounds.RainLoop;
            _rainSource.volume = rainVolume * (GameAudio.Instance != null ? GameAudio.Instance.EffectiveVolumeMultiplier : 1.0f);
            _rainSource.Play();

            GameObject thunderObject = new GameObject("Thunder_AudioSource");
            thunderObject.transform.SetParent(transform, false);
            _thunderSource = thunderObject.AddComponent<AudioSource>();
            _thunderSource.spatialBlend = 0.0f;
            _thunderSource.loop = false;
            _thunderSource.playOnAwake = false;
        }

        private IEnumerator LightningRoutine()
        {
            float multiplier = Random.Range(flashMultiplierMin, flashMultiplierMax);
            SaveLighting();
            _isFlashing = true;

            float peakTime = flashDuration * 0.25f;
            float elapsed = 0.0f;

            while (elapsed < flashDuration)
            {
                elapsed += Time.deltaTime;
                float normalized;
                if (elapsed < peakTime)
                {
                    normalized = Mathf.Clamp01(elapsed / Mathf.Max(0.01f, peakTime));
                }
                else
                {
                    normalized = 1.0f - Mathf.Clamp01((elapsed - peakTime) / Mathf.Max(0.01f, flashDuration - peakTime));
                }

                float scale = Mathf.Lerp(1.0f, multiplier, normalized);
                ApplyLightingScale(scale);
                yield return null;
            }

            RestoreLighting();

            float thunderDelay = Random.Range(minThunderDelay, maxThunderDelay);
            yield return new WaitForSeconds(thunderDelay);

            PlayThunder();
            _lightningCoroutine = null;
        }

        private void PlayThunder()
        {
            if (_thunderSource == null)
            {
                return;
            }

            AudioClip clip = GameAudio.Instance != null ? GameAudio.Instance.ThunderClip : ProceduralSounds.Thunder;
            if (clip == null)
            {
                return;
            }

            _activeThunderVolume = Mathf.Min(Random.Range(0.45f, 0.7f), maxThunderVolume);
            float volumeMultiplier = GameAudio.Instance != null ? GameAudio.Instance.EffectiveVolumeMultiplier : 1.0f;

            _thunderSource.clip = clip;
            _thunderSource.pitch = Random.Range(0.88f, 1.08f);
            _thunderSource.volume = _activeThunderVolume * volumeMultiplier;
            _thunderSource.Play();
        }

        private void SaveLighting()
        {
            if (mainDirectionalLight != null)
            {
                _savedLightIntensity = mainDirectionalLight.intensity;
            }

            _savedAmbientIntensity = RenderSettings.ambientIntensity;
            _savedAmbientLight = RenderSettings.ambientLight;
        }

        private void ApplyLightingScale(float scale)
        {
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.intensity = _savedLightIntensity * scale;
            }

            RenderSettings.ambientIntensity = _savedAmbientIntensity * scale;
            // Scale flat ambient color as well so flashes read clearly when ambientMode is Flat.
            RenderSettings.ambientLight = _savedAmbientLight * scale;
        }

        private void RestoreLighting()
        {
            if (mainDirectionalLight != null)
            {
                mainDirectionalLight.intensity = _savedLightIntensity;
            }

            RenderSettings.ambientIntensity = _savedAmbientIntensity;
            RenderSettings.ambientLight = _savedAmbientLight;
            _isFlashing = false;
        }

        private void ScheduleNextThunder()
        {
            _nextThunderTimer = Random.Range(minThunderInterval, maxThunderInterval);
        }

        private static Light FindMainDirectionalLight()
        {
            if (RenderSettings.sun != null)
            {
                return RenderSettings.sun;
            }

            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    return lights[i];
                }
            }

            return null;
        }
    }
}
