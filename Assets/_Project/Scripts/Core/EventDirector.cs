using System;
using System.Collections;
using System.Collections.Generic;
using TheLastCall.Audio;
using TheLastCall.Interaction;
using TheLastCall.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using EventType = TheLastCall.Core.EventType;

namespace TheLastCall.Core
{
    public class EventDirector : MonoBehaviour
    {
        public static EventDirector Instance { get; private set; }

        [Header("Timing")]
        [SerializeField] private float minGlobalGapSeconds = 4.0f;

        [Header("Flicker Settings")]
        [SerializeField] private float flickerDuration = 2.5f;
        [SerializeField] private float flickerRadius = 20.0f;

        [Header("Audio Volumes")]
        [Range(0.0f, 1.0f)]
        [SerializeField] private float doorSlamVolume = 0.9f;
        [Range(0.0f, 1.0f)]
        [SerializeField] private float distantThumpVolume = 0.9f;

        private readonly Queue<EventType> _queuedTypes = new Queue<EventType>();
        private readonly Queue<Transform> _queuedTargets = new Queue<Transform>();
        private readonly Queue<Action> _queuedCallbacks = new Queue<Action>();

        private float _lastEventTime = float.NegativeInfinity;
        private FirstPersonController _cachedPlayer;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private InputActionMap _debugActions;
        private InputAction _debugDoorSlamAction;
        private InputAction _debugFlickerAction;
        private InputAction _debugFootstepsAction;
        private InputAction _debugSilenceAction;
        private Transform _debugFootstepTarget;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeBeforeSceneLoad()
        {
            if (Instance != null)
            {
                return;
            }

            GameObject directorObject = new GameObject(nameof(EventDirector));
            directorObject.AddComponent<EventDirector>();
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
            if (_debugFootstepTarget != null)
            {
                Destroy(_debugFootstepTarget.gameObject);
            }
#endif
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            HandleDebugKeys();
#endif
            if (_queuedTypes.Count > 0 && Time.time - _lastEventTime >= minGlobalGapSeconds)
            {
                EventType type = _queuedTypes.Dequeue();
                Transform target = _queuedTargets.Dequeue();
                Action onExecuted = _queuedCallbacks.Dequeue();
                ExecuteEvent(type, target, onExecuted);
            }
        }

        public void Run(EventType type, Transform target = null)
        {
            Run(type, target, null);
        }

        public void Run(EventType type, Transform target, Action onExecuted)
        {
            string targetName = target != null ? target.name : "none";
            Debug.Log($"[EventDirector] Request {type} (target: {targetName}) at {Time.time:0.00}s");

            bool canRunNow = _queuedTypes.Count == 0 && (Time.time - _lastEventTime >= minGlobalGapSeconds);
            if (canRunNow)
            {
                ExecuteEvent(type, target, onExecuted);
            }
            else
            {
                _queuedTypes.Enqueue(type);
                _queuedTargets.Enqueue(target);
                _queuedCallbacks.Enqueue(onExecuted);
                Debug.Log($"[EventDirector] Queued {type} (target: {targetName}, queue: {_queuedTypes.Count}) at {Time.time:0.00}s");
            }
        }

        private void ExecuteEvent(EventType type, Transform target, Action onExecuted)
        {
            _lastEventTime = Time.time;
            string targetName = target != null ? target.name : "none";

            onExecuted?.Invoke();
            Debug.Log($"[EventDirector] Start {type} (target: {targetName}) at {Time.time:0.00}s");

            StartCoroutine(RunEventRoutine(type, target, targetName));
        }

        private IEnumerator RunEventRoutine(EventType type, Transform target, string targetName)
        {
            switch (type)
            {
                case EventType.DoorSlam:
                    yield return DoorSlamRoutine(target);
                    break;
                case EventType.LightsFlicker:
                    yield return LightsFlickerRoutine(target);
                    break;
                case EventType.SuddenSilence:
                    yield return SuddenSilenceRoutine();
                    break;
                case EventType.UpstairsFootsteps:
                    yield return UpstairsFootstepsRoutine(target);
                    break;
            }

            Debug.Log($"[EventDirector] Finish {type} (target: {targetName}) at {Time.time:0.00}s");
        }

        private IEnumerator DoorSlamRoutine(Transform target)
        {
            if (target == null)
            {
                Debug.LogWarning("[EventDirector] DoorSlam had no target.");
                yield break;
            }

            Door door = target.GetComponentInChildren<Door>(true);
            if (door == null)
            {
                door = target.GetComponentInParent<Door>();
            }

            if (door == null)
            {
                Debug.LogWarning($"[EventDirector] DoorSlam target '{target.name}' has no Door component.");
                yield break;
            }

            door.SlamShut();

            // Trigger the slam impact sound right as the door meets the frame.
            yield return new WaitForSeconds(0.13f);

            Vector3 soundPosition = door.transform.position;
            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.Play3D(
                    GameAudio.Instance.DoorSlamClip,
                    soundPosition,
                    doorSlamVolume,
                    UnityEngine.Random.Range(0.95f, 1.05f));
            }

            GameAudio.RaiseNoise(soundPosition, 1.0f);
        }

        private IEnumerator LightsFlickerRoutine(Transform target)
        {
            List<Light> lights = CollectFlickerLights(target);
            if (lights.Count == 0)
            {
                Debug.LogWarning("[EventDirector] LightsFlicker found 0 lights to affect.");
                yield break;
            }

            Debug.Log($"[EventDirector] LightsFlicker affecting {lights.Count} light(s).");

            float[] originalIntensities = new float[lights.Count];
            Renderer[] renderers = new Renderer[lights.Count];
            Color[] originalEmissions = new Color[lights.Count];
            bool[] hasEmission = new bool[lights.Count];
            MaterialPropertyBlock propBlock = new MaterialPropertyBlock();
            int emissionId = Shader.PropertyToID("_EmissionColor");

            for (int i = 0; i < lights.Count; i++)
            {
                originalIntensities[i] = lights[i].intensity;
                Renderer renderer = lights[i].GetComponent<Renderer>();
                if (renderer == null && lights[i].transform.parent != null)
                {
                    renderer = lights[i].transform.parent.GetComponent<Renderer>();
                }

                if (renderer != null && renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty(emissionId))
                {
                    renderers[i] = renderer;
                    originalEmissions[i] = renderer.sharedMaterial.GetColor(emissionId);
                    hasEmission[i] = true;
                }
            }

            float elapsed = 0.0f;
            int step = 0;

            while (elapsed < flickerDuration)
            {
                step++;
                bool darkGap = (step % 4 == 1) || (UnityEngine.Random.value < 0.35f);
                float scale = darkGap ? 0.0f : UnityEngine.Random.Range(0.75f, 1.25f);
                float wait = darkGap
                    ? UnityEngine.Random.Range(0.06f, 0.16f)
                    : UnityEngine.Random.Range(0.05f, 0.18f);

                for (int i = 0; i < lights.Count; i++)
                {
                    if (lights[i] == null)
                    {
                        continue;
                    }

                    lights[i].intensity = originalIntensities[i] * scale;

                    if (hasEmission[i] && renderers[i] != null)
                    {
                        propBlock.Clear();
                        propBlock.SetColor(emissionId, originalEmissions[i] * scale);
                        renderers[i].SetPropertyBlock(propBlock);
                    }
                }

                elapsed += wait;
                yield return new WaitForSeconds(wait);
            }

            for (int i = 0; i < lights.Count; i++)
            {
                if (lights[i] != null)
                {
                    lights[i].intensity = originalIntensities[i];
                }

                if (hasEmission[i] && renderers[i] != null)
                {
                    renderers[i].SetPropertyBlock(null);
                }
            }
        }

        private List<Light> CollectFlickerLights(Transform target)
        {
            List<Light> result = new List<Light>();
            Transform playerTransform = GetPlayerTransform();

            if (target != null)
            {
                Light[] targetLights = target.GetComponentsInChildren<Light>(true);
                for (int i = 0; i < targetLights.Length; i++)
                {
                    if (!IsPlayerFlashlight(targetLights[i], playerTransform))
                    {
                        result.Add(targetLights[i]);
                    }
                }
                return result;
            }

            Vector3 origin = playerTransform != null ? playerTransform.position : Vector3.zero;
            float sqrRadius = flickerRadius * flickerRadius;
            Light[] allLights = FindObjectsByType<Light>(FindObjectsSortMode.None);

            for (int i = 0; i < allLights.Length; i++)
            {
                Light candidate = allLights[i];
                if (IsPlayerFlashlight(candidate, playerTransform))
                {
                    continue;
                }

                if ((candidate.transform.position - origin).sqrMagnitude <= sqrRadius)
                {
                    result.Add(candidate);
                }
            }

            return result;
        }

        private static bool IsPlayerFlashlight(Light candidate, Transform playerTransform)
        {
            if (candidate == null || candidate.type != LightType.Spot)
            {
                return false;
            }

            if (candidate.gameObject.name == "Flashlight_SpotLight")
            {
                return true;
            }

            return playerTransform != null && candidate.transform.IsChildOf(playerTransform);
        }

        private IEnumerator SuddenSilenceRoutine()
        {
            if (GameAudio.Instance != null)
            {
                GameAudio.Instance.Silence(3.0f, 0.3f);
            }

            yield break;
        }

        private IEnumerator UpstairsFootstepsRoutine(Transform target)
        {
            Vector3 basePosition = target != null ? target.position : transform.position;
            int stepCount = UnityEngine.Random.Range(4, 7);

            for (int i = 0; i < stepCount; i++)
            {
                Vector3 offset = new Vector3(
                    UnityEngine.Random.Range(-0.35f, 0.35f),
                    0.0f,
                    UnityEngine.Random.Range(-0.35f, 0.35f));
                Vector3 stepPosition = basePosition + offset;

                if (GameAudio.Instance != null)
                {
                    GameAudio.Instance.Play3D(
                        GameAudio.Instance.DistantThumpClip,
                        stepPosition,
                        Mathf.Clamp01(distantThumpVolume * UnityEngine.Random.Range(0.9f, 1.05f)),
                        UnityEngine.Random.Range(0.88f, 1.08f));
                }

                GameAudio.RaiseNoise(stepPosition, 0.6f);

                if (i < stepCount - 1)
                {
                    yield return new WaitForSeconds(UnityEngine.Random.Range(0.45f, 0.9f));
                }
            }
        }

        private Transform GetPlayerTransform()
        {
            if (_cachedPlayer == null)
            {
                _cachedPlayer = FindAnyObjectByType<FirstPersonController>();
            }

            return _cachedPlayer != null ? _cachedPlayer.transform : null;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private void SetupDebugInput()
        {
            _debugActions = new InputActionMap("EventDirectorDebug");

            _debugDoorSlamAction = _debugActions.AddAction("DebugDoorSlam", InputActionType.Button);
            _debugDoorSlamAction.AddBinding("<Keyboard>/f2");

            _debugFlickerAction = _debugActions.AddAction("DebugFlicker", InputActionType.Button);
            _debugFlickerAction.AddBinding("<Keyboard>/f3");

            _debugFootstepsAction = _debugActions.AddAction("DebugFootsteps", InputActionType.Button);
            _debugFootstepsAction.AddBinding("<Keyboard>/f4");

            _debugSilenceAction = _debugActions.AddAction("DebugSilence", InputActionType.Button);
            _debugSilenceAction.AddBinding("<Keyboard>/f5");
        }

        private void HandleDebugKeys()
        {
            if (_debugActions == null)
            {
                return;
            }

            if (_debugDoorSlamAction.WasPressedThisFrame())
            {
                Door nearestDoor = FindNearestDoor(12.0f);
                if (nearestDoor != null)
                {
                    Run(EventType.DoorSlam, nearestDoor.transform);
                }
                else
                {
                    Debug.LogWarning("[EventDirector] F2 pressed, no Door found within 12 m.");
                }
            }
            else if (_debugFlickerAction.WasPressedThisFrame())
            {
                Run(EventType.LightsFlicker, null);
            }
            else if (_debugFootstepsAction.WasPressedThisFrame())
            {
                Transform player = GetPlayerTransform();
                Vector3 pos = player != null
                    ? player.position + (Vector3.up * 4.0f) - (player.forward * 3.0f)
                    : transform.position + (Vector3.up * 4.0f);

                if (_debugFootstepTarget == null)
                {
                    GameObject temp = new GameObject("EventDirector_DebugFootstepTarget");
                    temp.transform.SetParent(transform, true);
                    _debugFootstepTarget = temp.transform;
                }

                _debugFootstepTarget.position = pos;
                Run(EventType.UpstairsFootsteps, _debugFootstepTarget);
            }
            else if (_debugSilenceAction.WasPressedThisFrame())
            {
                Run(EventType.SuddenSilence, null);
            }
        }

        private Door FindNearestDoor(float maxDistance)
        {
            Transform player = GetPlayerTransform();
            Vector3 origin = player != null ? player.position : transform.position;
            float bestSqrDistance = maxDistance * maxDistance;
            Door nearest = null;

            Door[] doors = FindObjectsByType<Door>(FindObjectsSortMode.None);
            for (int i = 0; i < doors.Length; i++)
            {
                float sqrDistance = (doors[i].transform.position - origin).sqrMagnitude;
                if (sqrDistance <= bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    nearest = doors[i];
                }
            }

            return nearest;
        }
#endif
    }
}
