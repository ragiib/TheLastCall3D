using System.Collections;
using TheLastCall.AI;
using TheLastCall.Player;
using TheLastCall.Story;
using TheLastCall.UI;
using UnityEngine;

namespace TheLastCall.Core
{
    public class CheckpointSystem : MonoBehaviour
    {
        public static CheckpointSystem Instance { get; private set; }

        [Header("Default Hall Checkpoint")]
        [SerializeField] private Transform autoHallCheckpoint;
        [SerializeField] private float fadeDuration = 0.7f;
        [SerializeField] private float entityDormantAfterRespawn = 8.0f;

        private Vector3 _checkpointPosition;
        private Quaternion _checkpointRotation = Quaternion.identity;
        private bool _hasCheckpoint;
        private bool _isRespawning;
        private bool _subscribedStory;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
        }

        private void Start()
        {
            FirstPersonController player = FindAnyObjectByType<FirstPersonController>();
            if (player != null && !_hasCheckpoint)
            {
                _checkpointPosition = player.transform.position;
                _checkpointRotation = player.transform.rotation;
                _hasCheckpoint = true;
            }

            TrySubscribeStory();
        }

        private void OnEnable()
        {
            TrySubscribeStory();
        }

        private void OnDisable()
        {
            if (_subscribedStory && StoryState.Instance != null)
            {
                StoryState.Instance.OnChanged -= HandleStoryChanged;
                _subscribedStory = false;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetCheckpoint(Transform checkpoint)
        {
            if (checkpoint == null)
            {
                return;
            }

            _checkpointPosition = checkpoint.position;
            _checkpointRotation = checkpoint.rotation;
            _hasCheckpoint = true;
            Debug.Log($"[Checkpoint] Set to '{checkpoint.name}' at {_checkpointPosition}");
        }

        public void RespawnPlayer()
        {
            if (_isRespawning)
            {
                return;
            }

            StartCoroutine(RespawnRoutine());
        }

        private IEnumerator RespawnRoutine()
        {
            _isRespawning = true;

            if (ScreenFader.Instance != null)
            {
                yield return ScreenFader.Instance.FadeOutRoutine(fadeDuration);
            }

            FirstPersonController player = FindAnyObjectByType<FirstPersonController>();
            if (player != null && _hasCheckpoint)
            {
                CharacterController cc = player.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.enabled = false;
                }

                player.transform.SetPositionAndRotation(_checkpointPosition, _checkpointRotation);

                Camera cam = player.GetComponentInChildren<Camera>();
                if (cam != null)
                {
                    cam.transform.localRotation = Quaternion.identity;
                }

                HidingController hiding = player.GetComponent<HidingController>();
                if (hiding != null)
                {
                    hiding.RestoreAfterRespawn();
                }
                else
                {
                    if (cc != null)
                    {
                        cc.enabled = true;
                    }
                    player.enabled = true;
                }
            }

            if (StalkerEntity.Active != null)
            {
                StalkerEntity.Active.ResetAfterRespawn(entityDormantAfterRespawn);
            }

            TensionSystem.ResetTension();
            Debug.Log($"[Checkpoint] Respawned player at {_checkpointPosition}");

            if (ScreenFader.Instance != null)
            {
                yield return ScreenFader.Instance.FadeInRoutine(fadeDuration);
            }

            _isRespawning = false;
        }

        private void TrySubscribeStory()
        {
            if (!_subscribedStory && StoryState.Instance != null)
            {
                StoryState.Instance.OnChanged += HandleStoryChanged;
                _subscribedStory = true;
            }
        }

        private void HandleStoryChanged(string flag)
        {
            if ((flag == StoryFlags.HeardVoice || flag == null) &&
                autoHallCheckpoint != null &&
                StoryState.Instance != null &&
                StoryState.Instance.HasFlag(StoryFlags.HeardVoice))
            {
                SetCheckpoint(autoHallCheckpoint);
            }
        }
    }
}
