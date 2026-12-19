using System.Collections;
using TheLastCall.Audio;
using TheLastCall.Story;
using TheLastCall.UI;
using UnityEngine;

namespace TheLastCall.Interaction
{
    public class PhoneProp : MonoBehaviour, IInteractable
    {
        [Header("Phone Timing")]
        [SerializeField] private float autoRingDelayAfterLanding = 20.0f;
        [SerializeField] private float noiseInterval = 2.0f;
        [SerializeField] private float ringVolume = 0.85f;
        [SerializeField] private float noiseLoudness = 1.0f;
        [SerializeField] private BoxCollider ringTriggerZone;

        public bool IsRinging { get; private set; }
        public bool IsAnswered { get; private set; }
        public bool CanInteract => IsRinging && !IsAnswered;

        private AudioSource _ringSource;
        private float _noiseTimer;
        private float _landingTimer;
        private bool _landingTimerActive;
        private bool _subscribed;
        private Transform _playerTransform;

        private void Awake()
        {
            _ringSource = gameObject.AddComponent<AudioSource>();
            _ringSource.spatialBlend = 1.0f;
            _ringSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _ringSource.minDistance = 2.0f;
            _ringSource.maxDistance = 40.0f;
            _ringSource.dopplerLevel = 0.0f;
            _ringSource.loop = true;
            _ringSource.playOnAwake = false;
            _ringSource.clip = ProceduralSounds.PhoneRing;
        }

        private void OnEnable()
        {
            TrySubscribe();
        }

        private void Start()
        {
            TrySubscribe();
            if (StoryState.Instance != null && StoryState.Instance.HasFlag(StoryFlags.LandingUnlocked))
            {
                _landingTimerActive = true;
            }
        }

        private void OnDisable()
        {
            if (_subscribed && StoryState.Instance != null)
            {
                StoryState.Instance.OnChanged -= HandleFlagChanged;
                _subscribed = false;
            }
        }

        private void Update()
        {
            if (IsAnswered)
            {
                return;
            }

            if (!IsRinging && ringTriggerZone != null)
            {
                if (_playerTransform == null)
                {
                    TheLastCall.Player.FirstPersonController fpc = FindAnyObjectByType<TheLastCall.Player.FirstPersonController>();
                    if (fpc != null) _playerTransform = fpc.transform;
                }

                if (_playerTransform != null && ringTriggerZone.bounds.Contains(_playerTransform.position + (Vector3.up * 0.9f)))
                {
                    StartRinging();
                }
            }

            if (!IsRinging && _landingTimerActive)
            {
                _landingTimer += Time.deltaTime;
                if (_landingTimer >= autoRingDelayAfterLanding)
                {
                    StartRinging();
                }
            }

            if (!IsRinging)
            {
                return;
            }

            float mix = GameAudio.Instance != null ? GameAudio.Instance.EffectiveVolumeMultiplier : 1.0f;
            _ringSource.volume = ringVolume * mix;

            _noiseTimer -= Time.deltaTime;
            if (_noiseTimer <= 0.0f)
            {
                _noiseTimer = noiseInterval;
                GameAudio.RaiseNoise(transform.position, noiseLoudness);
            }
        }

        public void StartRinging()
        {
            if (IsRinging || IsAnswered)
            {
                return;
            }

            IsRinging = true;
            _landingTimerActive = false;
            _noiseTimer = 0.1f;

            float mix = GameAudio.Instance != null ? GameAudio.Instance.EffectiveVolumeMultiplier : 1.0f;
            _ringSource.volume = ringVolume * mix;
            _ringSource.Play();

            if (StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(TestStoryText.FlagPhoneRinging);
            }

            Debug.Log("[Phone] Started ringing.");
        }

        public string GetPrompt()
        {
            return "Answer";
        }

        public void Interact(InteractionController interactor)
        {
            if (!CanInteract)
            {
                return;
            }

            IsRinging = false;
            IsAnswered = true;
            _ringSource.Stop();

            if (StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(TestStoryText.FlagPhoneAnswered);
            }

            StartCoroutine(AnswerRoutine());
        }

        private IEnumerator AnswerRoutine()
        {
            if (SubtitleSystem.Instance != null)
            {
                SubtitleSystem.Instance.Show(TestStoryText.SpeakerUnknown, TestStoryText.LinePhoneCall, 3.6f);
            }

            yield return new WaitForSeconds(3.2f);

            if (FinalChoiceUI.Active != null)
            {
                FinalChoiceUI.Active.Show();
            }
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
            if (!IsRinging && !IsAnswered &&
                (flag == StoryFlags.LandingUnlocked || flag == null) &&
                StoryState.Instance != null &&
                StoryState.Instance.HasFlag(StoryFlags.LandingUnlocked))
            {
                _landingTimerActive = true;
            }
        }
    }
}
