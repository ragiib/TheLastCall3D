using TheLastCall.Audio;
using UnityEngine;

namespace TheLastCall.Player
{
    [RequireComponent(typeof(FirstPersonController))]
    public class FootstepSystem : MonoBehaviour
    {
        [Header("Stride Distance (meters)")]
        [SerializeField] private float walkStride = 1.6f;
        [SerializeField] private float runStride = 2.2f;
        [SerializeField] private float crouchStride = 1.0f;
        [SerializeField] private float minMoveSpeed = 0.2f;

        [Header("Volume")]
        [Range(0.0f, 1.0f)]
        [SerializeField] private float crouchVolume = 0.18f;
        [Range(0.0f, 1.0f)]
        [SerializeField] private float walkVolume = 0.42f;
        [Range(0.0f, 1.0f)]
        [SerializeField] private float runVolume = 0.72f;
        [SerializeField] private float volumeVariation = 0.05f;

        [Header("Pitch")]
        [SerializeField] private float crouchPitch = 0.88f;
        [SerializeField] private float walkPitch = 1.0f;
        [SerializeField] private float runPitch = 1.08f;
        [SerializeField] private float pitchVariation = 0.06f;

        [Header("Enemy Hearing Loudness")]
        [SerializeField] private float crouchLoudness = 0.2f;
        [SerializeField] private float walkLoudness = 0.5f;
        [SerializeField] private float runLoudness = 1.0f;

        private FirstPersonController _playerController;
        private CharacterController _characterController;
        private float _distanceAccumulated;

        private void Awake()
        {
            _playerController = GetComponent<FirstPersonController>();
            _characterController = GetComponent<CharacterController>();
        }

        private void Update()
        {
            if (!_playerController.IsGrounded || _playerController.CurrentSpeed <= minMoveSpeed)
            {
                _distanceAccumulated = 0.0f;
                return;
            }

            float stride = GetCurrentStride();
            _distanceAccumulated += _playerController.CurrentSpeed * Time.deltaTime;

            if (_distanceAccumulated < stride)
            {
                return;
            }

            _distanceAccumulated -= stride;
            if (_distanceAccumulated > stride)
            {
                _distanceAccumulated = 0.0f;
            }

            PlayFootstep();
        }

        private float GetCurrentStride()
        {
            if (_playerController.IsCrouching)
            {
                return Mathf.Max(0.2f, crouchStride);
            }

            return _playerController.IsRunning
                ? Mathf.Max(0.2f, runStride)
                : Mathf.Max(0.2f, walkStride);
        }

        private void PlayFootstep()
        {
            float baseVolume;
            float basePitch;
            float loudness;

            if (_playerController.IsCrouching)
            {
                baseVolume = crouchVolume;
                basePitch = crouchPitch;
                loudness = crouchLoudness;
            }
            else if (_playerController.IsRunning)
            {
                baseVolume = runVolume;
                basePitch = runPitch;
                loudness = runLoudness;
            }
            else
            {
                baseVolume = walkVolume;
                basePitch = walkPitch;
                loudness = walkLoudness;
            }

            float volume = Mathf.Clamp01(baseVolume + Random.Range(-volumeVariation, volumeVariation));
            float pitch = Mathf.Max(0.5f, basePitch + Random.Range(-pitchVariation, pitchVariation));
            Vector3 footPosition = GetFootPosition();

            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.Play3D(GameAudio.Instance.GetFootstepWoodClip(), footPosition, volume, pitch);
            }

            GameAudio.RaiseNoise(footPosition, loudness);
        }

        private Vector3 GetFootPosition()
        {
            if (_characterController == null)
            {
                return transform.position;
            }

            float bottomLocalY = _characterController.center.y - (_characterController.height * 0.5f);
            Vector3 bottomLocal = new Vector3(_characterController.center.x, bottomLocalY, _characterController.center.z);
            return transform.TransformPoint(bottomLocal);
        }
    }
}
