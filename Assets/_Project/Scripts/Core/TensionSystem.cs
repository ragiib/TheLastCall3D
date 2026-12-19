using TheLastCall.AI;
using TheLastCall.Audio;
using UnityEngine;

namespace TheLastCall.Core
{
    public class TensionSystem : MonoBehaviour
    {
        public static TensionSystem Instance { get; private set; }
        public static float Tension { get; private set; }

        [Header("Tuning")]
        [SerializeField] private float smoothSpeed = 2.5f;
        [SerializeField] private float maxTensionDistance = 16.0f;
        [SerializeField] private float maxHeartbeatVolume = 0.65f;
        [SerializeField] private float maxDroneVolume = 0.42f;

        private AudioSource _heartbeatSource;
        private AudioSource _droneSource;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            InitializeAudio();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
                Tension = 0.0f;
            }
        }

        private void Update()
        {
            float target = ComputeTargetTension();
            float lerp = 1.0f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
            Tension = Mathf.Clamp01(Mathf.Lerp(Tension, target, lerp));

            UpdateTensionAudio();
        }

        public static void ResetTension()
        {
            Tension = 0.0f;
        }

        private float ComputeTargetTension()
        {
            StalkerEntity entity = StalkerEntity.Active;
            if (entity == null || entity.State == EntityState.Dormant)
            {
                return 0.0f;
            }

            float distanceFactor = Mathf.Clamp01(1.0f - (entity.DistanceToPlayer / Mathf.Max(1.0f, maxTensionDistance)));
            float stateFloor = 0.0f;

            switch (entity.State)
            {
                case EntityState.Patrol:
                    stateFloor = distanceFactor * 0.35f;
                    break;
                case EntityState.Investigate:
                    stateFloor = Mathf.Max(0.25f, distanceFactor * 0.65f);
                    break;
                case EntityState.Search:
                    stateFloor = Mathf.Max(0.35f, distanceFactor * 0.72f);
                    break;
                case EntityState.Chase:
                case EntityState.Catch:
                    stateFloor = 0.9f;
                    break;
            }

            return Mathf.Clamp01(Mathf.Max(stateFloor, entity.Awareness * 0.85f, distanceFactor * 0.75f));
        }

        private void InitializeAudio()
        {
            GameObject hbObj = new GameObject("Heartbeat_AudioSource");
            hbObj.transform.SetParent(transform, false);
            _heartbeatSource = hbObj.AddComponent<AudioSource>();
            _heartbeatSource.spatialBlend = 0.0f;
            _heartbeatSource.loop = true;
            _heartbeatSource.playOnAwake = false;
            _heartbeatSource.clip = ProceduralSounds.Heartbeat;
            _heartbeatSource.volume = 0.0f;
            _heartbeatSource.Play();

            GameObject droneObj = new GameObject("LowDrone_AudioSource");
            droneObj.transform.SetParent(transform, false);
            _droneSource = droneObj.AddComponent<AudioSource>();
            _droneSource.spatialBlend = 0.0f;
            _droneSource.loop = true;
            _droneSource.playOnAwake = false;
            _droneSource.clip = ProceduralSounds.LowDrone;
            _droneSource.volume = 0.0f;
            _droneSource.Play();
        }

        private void UpdateTensionAudio()
        {
            float mix = GameAudio.Instance != null ? GameAudio.Instance.EffectiveVolumeMultiplier : 1.0f;

            if (_heartbeatSource != null)
            {
                float hbFactor = Tension < 0.15f ? 0.0f : Mathf.InverseLerp(0.15f, 1.0f, Tension);
                _heartbeatSource.volume = hbFactor * maxHeartbeatVolume * mix;
                _heartbeatSource.pitch = Mathf.Lerp(0.9f, 1.4f, hbFactor);
            }

            if (_droneSource != null)
            {
                _droneSource.volume = Tension * maxDroneVolume * mix;
            }
        }
    }
}
