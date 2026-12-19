using System.Collections;
using System.Collections.Generic;
using TheLastCall.Audio;
using TheLastCall.Core;
using TheLastCall.Interaction;
using TheLastCall.Player;
using TheLastCall.Story;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastCall.AI
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class StalkerEntity : MonoBehaviour
    {
        [Header("Activation")]
        [SerializeField] private string activateFlag = StoryFlags.HeardVoice;
        [SerializeField] private Transform[] waypoints;

        [Header("Speeds")]
        [SerializeField] private float patrolSpeed = 1.6f;
        [SerializeField] private float investigateSpeed = 2.4f;
        [SerializeField] private float chaseSpeed = 5.0f;

        [Header("Senses")]
        [SerializeField] private float sightRange = 12.0f;
        [SerializeField] private float sightRangeFlashlight = 18.0f;
        [SerializeField] private float sightAngle = 90.0f;
        [SerializeField] private float eyeHeight = 1.7f;
        [SerializeField] private float hearingScale = 14.0f;

        [Header("Combat & Timing")]
        [SerializeField] private float catchDistance = 1.3f;
        [SerializeField] private float loseSightTime = 4.0f;
        [SerializeField] private float searchTime = 12.0f;

        [Header("Audio")]
        [SerializeField] private float stepStride = 1.35f;
        [SerializeField] private float creakIntervalMin = 15.0f;
        [SerializeField] private float creakIntervalMax = 30.0f;

        public static StalkerEntity Active { get; private set; }

        public EntityState State { get; private set; } = EntityState.Dormant;
        public float Awareness { get; private set; }
        public float DistanceToPlayer { get; private set; }

        private NavMeshAgent _agent;
        private FirstPersonController _playerController;
        private HidingController _hidingController;
        private Flashlight _flashlight;
        private Light _flashlightLight;
        private Camera _playerCamera;

        private Vector3 _lastKnownPosition;
        private Vector3 _lastStepPosition;
        private float _timeSinceSawPlayer = float.PositiveInfinity;
        private float _patrolPauseTimer;
        private float _doorWaitTimer;
        private float _searchElapsed;
        private float _dormantReturnTimer;
        private float _creakTimer;
        private int _currentWaypointIndex = -1;
        private bool _hasLastKnownPosition;
        private bool _subscribedStory;
        private bool _catchRunning;
        private float _godModeCooldown;

        private readonly List<HidingSpot> _checkedSpots = new List<HidingSpot>();
        private HidingSpot _currentSpotToCheck;
        private bool _searchCheckedSpots;
        private bool _lookingAround;
        private float _lookTimer;
        private float _lookBaseYaw;

        private void Awake()
        {
            Active = this;
            _agent = GetComponent<NavMeshAgent>();
            _lastStepPosition = transform.position;
            ScheduleNextCreak();
        }

        private void Start()
        {
            ResolvePlayer();
            TrySubscribeStory();

            if (!string.IsNullOrEmpty(activateFlag) && StoryState.Instance != null && StoryState.Instance.HasFlag(activateFlag))
            {
                Activate();
            }
        }

        private void OnEnable()
        {
            GameAudio.OnNoise += HandleNoise;
            TrySubscribeStory();
        }

        private void OnDisable()
        {
            GameAudio.OnNoise -= HandleNoise;
            if (_subscribedStory && StoryState.Instance != null)
            {
                StoryState.Instance.OnChanged -= HandleStoryChanged;
                _subscribedStory = false;
            }
        }

        private void OnDestroy()
        {
            if (Active == this)
            {
                Active = null;
            }
        }

        private void Update()
        {
            if (_playerController == null)
            {
                ResolvePlayer();
            }

            if (_playerController != null)
            {
                DistanceToPlayer = Vector3.Distance(transform.position, _playerController.transform.position);
            }

            if (_godModeCooldown > 0.0f)
            {
                _godModeCooldown -= Time.deltaTime;
            }

            if (State == EntityState.Dormant)
            {
                if (_dormantReturnTimer > 0.0f)
                {
                    _dormantReturnTimer -= Time.deltaTime;
                    if (_dormantReturnTimer <= 0.0f)
                    {
                        SetState(EntityState.Patrol);
                        PickNextWaypoint();
                    }
                }
                return;
            }

            if (State == EntityState.Catch)
            {
                return;
            }

            UpdateFootsteps();
            UpdateAmbientCreak();

            if (_doorWaitTimer > 0.0f)
            {
                _doorWaitTimer -= Time.deltaTime;
                SetAgentStopped(true);
                return;
            }

            SetAgentStopped(false);

            bool canSeePlayer = UpdateSightAndAwareness();
            CheckDoorsAhead();

            if (canSeePlayer && DistanceToPlayer <= catchDistance && _godModeCooldown <= 0.0f)
            {
                TriggerCatch(false);
                return;
            }

            switch (State)
            {
                case EntityState.Patrol:
                    UpdatePatrol();
                    break;
                case EntityState.Investigate:
                    UpdateInvestigate();
                    break;
                case EntityState.Chase:
                    UpdateChase(canSeePlayer);
                    break;
                case EntityState.Search:
                    UpdateSearch();
                    break;
            }
        }

        public void Activate()
        {
            if (State != EntityState.Dormant)
            {
                return;
            }

            _dormantReturnTimer = 0.0f;
            SetState(EntityState.Patrol);
            PickNextWaypoint();
        }

        public void Deactivate()
        {
            _dormantReturnTimer = 0.0f;
            Awareness = 0.0f;
            _catchRunning = false;
            StopAllCoroutines();
            SetAgentStopped(true);
            SetState(EntityState.Dormant);
        }

        public void ForceInvestigate(Vector3 position)
        {
            _lastKnownPosition = position;
            _hasLastKnownPosition = true;
            _dormantReturnTimer = 0.0f;
            SetState(EntityState.Investigate);
            SetDestinationSafe(position);
        }

        public void ResetAfterRespawn(float dormantSeconds = 8.0f)
        {
            StopAllCoroutines();
            _catchRunning = false;
            Awareness = 0.0f;
            _timeSinceSawPlayer = float.PositiveInfinity;
            _checkedSpots.Clear();
            _currentSpotToCheck = null;
            _hasLastKnownPosition = false;
            _searchElapsed = 0.0f;
            _patrolPauseTimer = 0.0f;
            _doorWaitTimer = 0.0f;
            _godModeCooldown = 0.0f;

            Transform farWaypoint = GetFurthestWaypointFromPlayer();
            if (farWaypoint != null)
            {
                Teleport(farWaypoint.position);
            }

            SetAgentStopped(true);
            _dormantReturnTimer = dormantSeconds;
            SetState(EntityState.Dormant);
        }

        public void Teleport(Vector3 position)
        {
            if (_agent != null && _agent.enabled && NavMesh.SamplePosition(position, out NavMeshHit hit, 3.0f, NavMesh.AllAreas))
            {
                _agent.Warp(hit.position);
            }
            else
            {
                transform.position = position;
            }

            _lastStepPosition = transform.position;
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
            if (State == EntityState.Dormant &&
                !string.IsNullOrEmpty(activateFlag) &&
                (flag == activateFlag || flag == null) &&
                StoryState.Instance != null &&
                StoryState.Instance.HasFlag(activateFlag))
            {
                Activate();
            }
        }

        private void HandleNoise(Vector3 position, float loudness)
        {
            if (State == EntityState.Dormant || State == EntityState.Chase || State == EntityState.Catch)
            {
                return;
            }

            float maxHearDistance = loudness * hearingScale;
            if ((position - transform.position).sqrMagnitude <= maxHearDistance * maxHearDistance)
            {
                _lastKnownPosition = position;
                _hasLastKnownPosition = true;
                SetState(EntityState.Investigate);
                SetDestinationSafe(position);
            }
        }

        private bool UpdateSightAndAwareness()
        {
            bool visible = CheckSight(out float effectiveRange);

            if (visible)
            {
                _timeSinceSawPlayer = 0.0f;
                _lastKnownPosition = _playerController.transform.position;
                _hasLastKnownPosition = true;

                float proximityFactor = Mathf.Clamp01(1.0f - (DistanceToPlayer / Mathf.Max(0.1f, effectiveRange))) * 1.2f;
                float rate = 0.3f + proximityFactor;
                if (IsPlayerFlashlightOn()) rate += 0.4f;
                if (_playerController.IsRunning) rate += 0.4f;
                if (_playerController.IsCrouching) rate -= 0.25f;
                if (_playerController.CurrentSpeed < 0.1f) rate *= 0.5f;

                Awareness = Mathf.Clamp01(Awareness + (Mathf.Max(0.05f, rate) * Time.deltaTime));

                if (Awareness >= 1.0f && State != EntityState.Chase)
                {
                    SetState(EntityState.Chase);
                }
                else if (Awareness >= 0.4f && (State == EntityState.Patrol || State == EntityState.Search))
                {
                    SetState(EntityState.Investigate);
                    SetDestinationSafe(_lastKnownPosition);
                }
            }
            else
            {
                _timeSinceSawPlayer += Time.deltaTime;
                Awareness = Mathf.Max(0.0f, Awareness - (0.25f * Time.deltaTime));
            }

            return visible;
        }

        private bool CheckSight(out float effectiveRange)
        {
            effectiveRange = sightRange;
            if (_playerController == null)
            {
                return false;
            }

            if (_hidingController != null && _hidingController.IsHidden)
            {
                return false;
            }

            effectiveRange = IsPlayerFlashlightOn() ? sightRangeFlashlight : sightRange;

            Vector3 eyePos = transform.position + (Vector3.up * eyeHeight);
            Vector3 playerChest = _playerController.transform.position + (Vector3.up * 1.2f);
            Vector3 toPlayer = playerChest - eyePos;
            float dist = toPlayer.magnitude;

            if (dist > effectiveRange)
            {
                return false;
            }

            Vector3 flatForward = new Vector3(transform.forward.x, 0.0f, transform.forward.z).normalized;
            Vector3 flatToPlayer = new Vector3(toPlayer.x, 0.0f, toPlayer.z).normalized;
            if (Vector3.Angle(flatForward, flatToPlayer) > sightAngle * 0.5f)
            {
                return false;
            }

            if (Physics.Raycast(eyePos, toPlayer / dist, out RaycastHit hit, dist, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform))
                {
                    return true;
                }

                return hit.transform.IsChildOf(_playerController.transform);
            }

            return true;
        }

        private void UpdatePatrol()
        {
            SetAgentSpeed(patrolSpeed);

            if (waypoints == null || waypoints.Length == 0)
            {
                return;
            }

            if (_patrolPauseTimer > 0.0f)
            {
                _patrolPauseTimer -= Time.deltaTime;
                LookLeftRight();
                if (_patrolPauseTimer <= 0.0f)
                {
                    PickNextWaypoint();
                }
                return;
            }

            if (HasReachedDestination(0.6f))
            {
                _patrolPauseTimer = Random.Range(2.0f, 4.0f);
                _lookBaseYaw = transform.eulerAngles.y;
                _lookTimer = 0.0f;
            }
        }

        private void UpdateInvestigate()
        {
            SetAgentSpeed(investigateSpeed);

            if (!_hasLastKnownPosition)
            {
                SetState(EntityState.Patrol);
                PickNextWaypoint();
                return;
            }

            SetDestinationSafe(_lastKnownPosition);

            if (HasReachedDestination(0.7f))
            {
                SetState(EntityState.Search);
            }
        }

        private void UpdateChase(bool canSeePlayer)
        {
            SetAgentSpeed(chaseSpeed);

            if (canSeePlayer && _playerController != null)
            {
                _lastKnownPosition = _playerController.transform.position;
                _hasLastKnownPosition = true;
            }

            if (_hasLastKnownPosition)
            {
                SetDestinationSafe(_lastKnownPosition);
            }

            if (!canSeePlayer && _timeSinceSawPlayer >= loseSightTime)
            {
                SetState(EntityState.Search);
            }
        }

        private void UpdateSearch()
        {
            SetAgentSpeed(investigateSpeed);
            _searchElapsed += Time.deltaTime;

            if (_searchElapsed >= searchTime)
            {
                Awareness = 0.0f;
                _checkedSpots.Clear();
                _currentSpotToCheck = null;
                SetState(EntityState.Patrol);
                PickNextWaypoint();
                return;
            }

            if (_currentSpotToCheck != null)
            {
                if (HasReachedDestination(1.0f))
                {
                    CheckHidingSpot(_currentSpotToCheck);
                    _checkedSpots.Add(_currentSpotToCheck);
                    _currentSpotToCheck = null;
                }
                return;
            }

            if (_lookingAround)
            {
                LookLeftRight();
                if (_lookTimer >= 3.0f)
                {
                    _lookingAround = false;
                    _searchCheckedSpots = true;
                }
                return;
            }

            if (!_searchCheckedSpots)
            {
                if (HasReachedDestination(0.8f))
                {
                    _lookingAround = true;
                    _lookBaseYaw = transform.eulerAngles.y;
                    _lookTimer = 0.0f;
                }
                else if (_hasLastKnownPosition)
                {
                    SetDestinationSafe(_lastKnownPosition);
                }
                return;
            }

            HidingSpot nextSpot = FindNearbyUncheckedSpot(8.0f);
            if (nextSpot != null)
            {
                _currentSpotToCheck = nextSpot;
                SetDestinationSafe(nextSpot.ExitPoint.position);
            }
            else
            {
                LookLeftRight();
            }
        }

        private void CheckHidingSpot(HidingSpot spot)
        {
            if (spot == null || !spot.IsOccupied || _hidingController == null || _hidingController.CurrentSpot != spot)
            {
                return;
            }

            bool seenEnteringRecently = (Time.time - _hidingController.LastHideEnterTime <= 3.0f) && _timeSinceSawPlayer <= 3.5f;
            if (seenEnteringRecently || Random.value < 0.25f)
            {
                Debug.Log($"[Entity] Found player hiding in '{spot.DisplayName}'!");
                TriggerCatch(true);
            }
        }

        private void TriggerCatch(bool pulledFromSpot)
        {
            if (_catchRunning)
            {
                return;
            }

            if (DebugOverlay.GodMode)
            {
                Debug.Log("[Entity] caught (god mode)");
                _godModeCooldown = 2.5f;
                SetState(EntityState.Search);
                return;
            }

            StartCoroutine(CatchRoutine(pulledFromSpot));
        }

        private IEnumerator CatchRoutine(bool pulledFromSpot)
        {
            _catchRunning = true;
            SetState(EntityState.Catch);
            SetAgentStopped(true);

            if (pulledFromSpot && _hidingController != null)
            {
                _hidingController.ForceReleaseForCatch();
            }

            if (_playerController != null)
            {
                _playerController.enabled = false;
                CharacterController cc = _playerController.GetComponent<CharacterController>();
                if (cc != null)
                {
                    cc.enabled = false;
                }
                InteractionController ic = _playerController.GetComponent<InteractionController>();
                if (ic != null)
                {
                    ic.enabled = false;
                }
            }

            if (_playerCamera != null && _playerController != null)
            {
                Vector3 headTarget = transform.position + (Vector3.up * eyeHeight);
                Vector3 toHead = headTarget - _playerCamera.transform.position;
                Quaternion targetWorldRot = Quaternion.LookRotation(toHead, Vector3.up);
                Quaternion startPlayerRot = _playerController.transform.rotation;
                Quaternion targetPlayerRot = Quaternion.Euler(0.0f, targetWorldRot.eulerAngles.y, 0.0f);
                Quaternion startCamRot = _playerCamera.transform.localRotation;
                float pitch = targetWorldRot.eulerAngles.x;
                if (pitch > 180.0f) pitch -= 360.0f;
                Quaternion targetCamRot = Quaternion.Euler(Mathf.Clamp(pitch, -80.0f, 80.0f), 0.0f, 0.0f);

                float elapsed = 0.0f;
                const float duration = 0.4f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.SmoothStep(0.0f, 1.0f, Mathf.Clamp01(elapsed / duration));
                    _playerController.transform.rotation = Quaternion.Slerp(startPlayerRot, targetPlayerRot, t);
                    _playerCamera.transform.localRotation = Quaternion.Slerp(startCamRot, targetCamRot, t);
                    yield return null;
                }
            }

            if (CheckpointSystem.Instance != null)
            {
                CheckpointSystem.Instance.RespawnPlayer();
            }
        }

        private void CheckDoorsAhead()
        {
            if (!_agent.isOnNavMesh || _agent.velocity.sqrMagnitude < 0.04f)
            {
                return;
            }

            Vector3 origin = transform.position + (Vector3.up * 1.1f);
            Vector3 forward = _agent.velocity.normalized;
            if (Physics.Raycast(origin, forward, out RaycastHit hit, 1.3f, ~0, QueryTriggerInteraction.Ignore))
            {
                Door door = hit.collider.GetComponentInParent<Door>();
                if (door != null && !door.IsOpen && !door.IsLocked)
                {
                    if (door.OpenForAI())
                    {
                        _doorWaitTimer = 0.6f;
                    }
                }
            }
        }

        private void UpdateFootsteps()
        {
            if (!_agent.isOnNavMesh || _agent.velocity.sqrMagnitude < 0.05f)
            {
                _lastStepPosition = transform.position;
                return;
            }

            if (Vector3.Distance(transform.position, _lastStepPosition) >= stepStride)
            {
                _lastStepPosition = transform.position;
                float vol = State == EntityState.Chase ? 0.95f : (State == EntityState.Investigate ? 0.68f : 0.48f);
                float pitch = State == EntityState.Chase ? Random.Range(0.9f, 1.05f) : Random.Range(0.75f, 0.9f);

                if (GameAudio.Instance != null)
                {
                    GameAudio.Instance.Play3D(ProceduralSounds.EntityStep, transform.position, vol, pitch);
                }
            }
        }

        private void UpdateAmbientCreak()
        {
            if (State != EntityState.Patrol && State != EntityState.Search)
            {
                return;
            }

            _creakTimer -= Time.deltaTime;
            if (_creakTimer <= 0.0f)
            {
                ScheduleNextCreak();
                if (GameAudio.Instance != null)
                {
                    GameAudio.Instance.Play3D(GameAudio.Instance.DoorCreakClip, transform.position, 0.35f, Random.Range(0.6f, 0.78f));
                }
            }
        }

        private void ScheduleNextCreak()
        {
            _creakTimer = Random.Range(creakIntervalMin, creakIntervalMax);
        }

        private void PickNextWaypoint()
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                return;
            }

            int nextIndex = waypoints.Length == 1
                ? 0
                : Random.Range(0, waypoints.Length);

            if (waypoints.Length > 1 && nextIndex == _currentWaypointIndex)
            {
                nextIndex = (nextIndex + 1) % waypoints.Length;
            }

            _currentWaypointIndex = nextIndex;
            if (waypoints[nextIndex] != null)
            {
                SetDestinationSafe(waypoints[nextIndex].position);
            }
        }

        private Transform GetFurthestWaypointFromPlayer()
        {
            if (waypoints == null || waypoints.Length == 0)
            {
                return null;
            }

            Vector3 refPos = _playerController != null ? _playerController.transform.position : transform.position;
            Transform best = waypoints[0];
            float bestSqr = -1.0f;

            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                float sqr = (waypoints[i].position - refPos).sqrMagnitude;
                if (sqr > bestSqr)
                {
                    bestSqr = sqr;
                    best = waypoints[i];
                }
            }

            return best;
        }

        private HidingSpot FindNearbyUncheckedSpot(float maxDistance)
        {
            IReadOnlyList<HidingSpot> spots = HidingSpot.AllSpots;
            float bestSqr = maxDistance * maxDistance;
            HidingSpot best = null;

            for (int i = 0; i < spots.Count; i++)
            {
                HidingSpot spot = spots[i];
                if (spot == null || _checkedSpots.Contains(spot))
                {
                    continue;
                }

                float sqr = (spot.transform.position - _lastKnownPosition).sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = spot;
                }
            }

            return best;
        }

        private void LookLeftRight()
        {
            _lookTimer += Time.deltaTime;
            float yawOffset = Mathf.Sin(_lookTimer * 1.4f) * 55.0f;
            transform.rotation = Quaternion.Euler(0.0f, _lookBaseYaw + yawOffset, 0.0f);
        }

        private void SetState(EntityState newState)
        {
            if (State == newState)
            {
                return;
            }

            EntityState prev = State;
            State = newState;

            if (newState == EntityState.Search)
            {
                _searchElapsed = 0.0f;
                _searchCheckedSpots = false;
                _lookingAround = false;
                _currentSpotToCheck = null;
                _checkedSpots.Clear();
            }

            Debug.Log($"[Entity] State: {prev} -> {newState} (awareness: {Awareness:0.00})");
        }

        private void SetAgentSpeed(float speed)
        {
            if (_agent != null && _agent.enabled)
            {
                _agent.speed = speed;
            }
        }

        private void SetAgentStopped(bool stopped)
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = stopped;
            }
        }

        private void SetDestinationSafe(Vector3 destination)
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.SetDestination(destination);
            }
        }

        private bool HasReachedDestination(float tolerance)
        {
            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh)
            {
                return true;
            }

            if (_agent.pathPending)
            {
                return false;
            }

            return _agent.remainingDistance <= tolerance;
        }

        private bool IsPlayerFlashlightOn()
        {
            if (_flashlight == null || !_flashlight.enabled || !_flashlight.IsOn)
            {
                return false;
            }

            return _flashlightLight == null || _flashlightLight.enabled;
        }

        private void ResolvePlayer()
        {
            _playerController = FindAnyObjectByType<FirstPersonController>();
            if (_playerController == null)
            {
                return;
            }

            _hidingController = _playerController.GetComponent<HidingController>();
            _flashlight = _playerController.GetComponent<Flashlight>();
            _playerCamera = _playerController.GetComponentInChildren<Camera>();

            Light[] lights = _playerController.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Spot)
                {
                    _flashlightLight = lights[i];
                    break;
                }
            }
        }

        private void OnDrawGizmos()
        {
            Vector3 eyePos = transform.position + (Vector3.up * eyeHeight);

            // Sight cone
            Gizmos.color = State == EntityState.Chase ? new Color(1.0f, 0.2f, 0.2f, 0.7f) : new Color(1.0f, 0.9f, 0.2f, 0.45f);
            float halfAngle = sightAngle * 0.5f;
            Vector3 leftDir = Quaternion.Euler(0.0f, -halfAngle, 0.0f) * transform.forward;
            Vector3 rightDir = Quaternion.Euler(0.0f, halfAngle, 0.0f) * transform.forward;
            Gizmos.DrawLine(eyePos, eyePos + (leftDir * sightRange));
            Gizmos.DrawLine(eyePos, eyePos + (rightDir * sightRange));

            // Hearing radius (for loudness = 1.0)
            Gizmos.color = new Color(0.2f, 0.65f, 1.0f, 0.22f);
            Gizmos.DrawWireSphere(transform.position, hearingScale);

            // Current NavMesh path
            if (_agent != null && _agent.hasPath)
            {
                Gizmos.color = Color.cyan;
                Vector3[] corners = _agent.path.corners;
                for (int i = 0; i < corners.Length - 1; i++)
                {
                    Gizmos.DrawLine(corners[i], corners[i + 1]);
                }
            }

#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + (Vector3.up * 2.4f), $"Entity [{State}] {(Awareness * 100.0f):0}%");
#endif
        }
    }
}
