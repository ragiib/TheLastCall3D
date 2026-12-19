using System.Collections;
using TheLastCall.Audio;
using TheLastCall.Interaction;
using TheLastCall.Story;
using TheLastCall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TheLastCall.Core
{
    public class SequenceRunner : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Door frontDoor;
        [SerializeField] private Transform upstairsFootstepTarget;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Transform hallStartPoint;
        [SerializeField] private SequenceTrigger openingTrigger;

        private WeatherSystem _weatherSystem;
        private Coroutine _openingCoroutine;
        private bool _openingRunning;
        private bool _openingCompleted;
        private bool _landingCompleted;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private InputActionMap _debugActions;
        private InputAction _photoSwapAction;
        private InputAction _teleportHallAction;
        private InputAction _resetSequenceAction;
#endif

        private void Awake()
        {
            _weatherSystem = GetComponent<WeatherSystem>();
            if (_weatherSystem == null)
            {
                _weatherSystem = FindAnyObjectByType<WeatherSystem>();
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            SetupDebugInput();
#endif
        }

        private void OnEnable()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debugActions?.Enable();
#endif
        }

        private void OnDisable()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debugActions?.Disable();
#endif
        }

        private void OnDestroy()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            _debugActions?.Dispose();
#endif
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            HandleDebugKeys();
#endif
        }

        public void RunSequence(string sequenceId)
        {
            if (sequenceId == "opening")
            {
                if (_openingRunning || _openingCompleted)
                {
                    return;
                }

                _openingCoroutine = StartCoroutine(OpeningSequenceRoutine());
            }
            else if (sequenceId == "landing")
            {
                if (_landingCompleted)
                {
                    return;
                }

                _landingCompleted = true;
                Debug.Log("[Sequence] Goal reached: LandingUnlocked");

                if (StoryState.Instance != null)
                {
                    StoryState.Instance.SetFlag(StoryFlags.LandingUnlocked);
                }

                if (SubtitleSystem.Instance != null)
                {
                    SubtitleSystem.Instance.Show(string.Empty, "[PLACEHOLDER] End of prototype slice.", 4.5f);
                }
            }
        }

        private IEnumerator OpeningSequenceRoutine()
        {
            _openingRunning = true;

            Debug.Log("[Sequence] Step 1: EnteredHouse");
            if (StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(StoryFlags.EnteredHouse);
            }

            yield return new WaitForSeconds(1.5f);

            Debug.Log("[Sequence] Step 2: Front door slams shut with lightning flash");
            if (_weatherSystem != null)
            {
                _weatherSystem.TriggerLightning();
            }

            if (frontDoor != null)
            {
                frontDoor.SlamShut();
                yield return new WaitForSeconds(0.13f);

                Vector3 slamPos = frontDoor.transform.position;
                if (GameAudio.Instance != null)
                {
                    GameAudio.Instance.Play3D(GameAudio.Instance.DoorSlamClip, slamPos, 0.92f, 0.98f);
                }

                GameAudio.RaiseNoise(slamPos, 1.0f);
            }

            if (StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(StoryFlags.FrontDoorSlammed);
            }

            yield return new WaitForSeconds(2.5f);

            Debug.Log("[Sequence] Step 3: Sudden silence and Adrian: \"Mia?\"");
            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.Silence(2.2f, 0.25f);
            }

            yield return new WaitForSeconds(0.45f);

            if (SubtitleSystem.Instance != null)
            {
                SubtitleSystem.Instance.Show("Adrian", "Mia?", 2.0f);
            }

            yield return new WaitForSeconds(1.9f);

            Debug.Log("[Sequence] Step 4: Upstairs footsteps");
            Vector3 footstepBase = upstairsFootstepTarget != null ? upstairsFootstepTarget.position : transform.position + (Vector3.up * 4.0f);
            int stepCount = 5;
            for (int i = 0; i < stepCount; i++)
            {
                Vector3 offset = new Vector3(
                    UnityEngine.Random.Range(-0.4f, 0.4f),
                    0.0f,
                    UnityEngine.Random.Range(-0.4f, 0.4f));
                Vector3 stepPos = footstepBase + offset;

                if (GameAudio.Instance != null)
                {
                    GameAudio.Instance.Play3D(
                        GameAudio.Instance.DistantThumpClip,
                        stepPos,
                        0.92f,
                        UnityEngine.Random.Range(0.88f, 1.06f));
                }

                GameAudio.RaiseNoise(stepPos, 0.6f);

                if (i < stepCount - 1)
                {
                    yield return new WaitForSeconds(UnityEngine.Random.Range(0.45f, 0.78f));
                }
            }

            yield return new WaitForSeconds(0.4f);

            Debug.Log("[Sequence] Step 5: Voice line and HeardVoice");
            if (SubtitleSystem.Instance != null)
            {
                SubtitleSystem.Instance.Show("???", "You shouldn't have come back.", 3.5f);
            }

            if (StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(StoryFlags.HeardVoice);
            }

            Debug.Log("[Sequence] Step 6: Opening sequence complete — player free to explore.");
            _openingRunning = false;
            _openingCompleted = true;
            _openingCoroutine = null;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void SetupDebugInput()
        {
            _debugActions = new InputActionMap("SequenceDebug");

            _photoSwapAction = _debugActions.AddAction("PhotoSwap", InputActionType.Button);
            _photoSwapAction.AddBinding("<Keyboard>/f6");

            _teleportHallAction = _debugActions.AddAction("TeleportHall", InputActionType.Button);
            _teleportHallAction.AddBinding("<Keyboard>/f7");

            _resetSequenceAction = _debugActions.AddAction("ResetSequence", InputActionType.Button);
            _resetSequenceAction.AddBinding("<Keyboard>/f8");
        }

        private void HandleDebugKeys()
        {
            if (_debugActions == null)
            {
                return;
            }

            if (_photoSwapAction.WasPressedThisFrame())
            {
                if (StoryState.Instance != null)
                {
                    if (StoryState.Instance.HasFlag(StoryFlags.PhotoSwapTest))
                    {
                        StoryState.Instance.ClearFlag(StoryFlags.PhotoSwapTest);
                        Debug.Log("[Sequence] F6 cleared PhotoSwapTest");
                    }
                    else
                    {
                        StoryState.Instance.SetFlag(StoryFlags.PhotoSwapTest);
                        Debug.Log("[Sequence] F6 set PhotoSwapTest");
                    }
                }
            }
            else if (_teleportHallAction.WasPressedThisFrame())
            {
                if (playerTransform != null && hallStartPoint != null)
                {
                    CharacterController controller = playerTransform.GetComponent<CharacterController>();
                    if (controller != null)
                    {
                        controller.enabled = false;
                    }

                    playerTransform.SetPositionAndRotation(hallStartPoint.position, hallStartPoint.rotation);

                    if (controller != null)
                    {
                        controller.enabled = true;
                    }

                    Debug.Log("[Sequence] F7 teleported player to hall start point.");
                }
            }
            else if (_resetSequenceAction.WasPressedThisFrame())
            {
                ResetOpeningSequence();
            }
        }

        private void ResetOpeningSequence()
        {
            if (_openingCoroutine != null)
            {
                StopCoroutine(_openingCoroutine);
                _openingCoroutine = null;
            }

            _openingRunning = false;
            _openingCompleted = false;

            if (StoryState.Instance != null)
            {
                StoryState.Instance.ClearFlag(StoryFlags.EnteredHouse);
                StoryState.Instance.ClearFlag(StoryFlags.FrontDoorSlammed);
                StoryState.Instance.ClearFlag(StoryFlags.HeardVoice);
            }

            if (openingTrigger != null)
            {
                openingTrigger.ResetTrigger();
            }

            if (frontDoor != null)
            {
                frontDoor.Unlock();
                frontDoor.SetOpenInstant(true);
            }

            if (SubtitleSystem.Instance != null)
            {
                SubtitleSystem.Instance.Clear();
            }

            Debug.Log("[Sequence] F8 reset opening sequence and reopened front door.");
        }
#endif
    }
}
