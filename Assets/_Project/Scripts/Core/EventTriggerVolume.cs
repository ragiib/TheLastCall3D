using System.Collections;
using TheLastCall.Player;
using TheLastCall.Story;
using UnityEngine;
using EventType = TheLastCall.Core.EventType;

namespace TheLastCall.Core
{
    [RequireComponent(typeof(BoxCollider))]
    public class EventTriggerVolume : MonoBehaviour
    {
        [Header("Event Settings")]
        [SerializeField] private EventType eventType;
        [SerializeField] private Transform target;
        [SerializeField] private bool once = true;
        [SerializeField] private string requiredFlag;
        [SerializeField] private string setFlag;
        [SerializeField] private float delay;

        private BoxCollider _boxCollider;
        private FirstPersonController _player;
        private bool _wasInside;
        private bool _hasFired;
        private bool _isPending;

        private void Awake()
        {
            _boxCollider = GetComponent<BoxCollider>();
            _boxCollider.isTrigger = true;
        }

        private void FixedUpdate()
        {
            if (once && _hasFired)
            {
                return;
            }

            if (_player == null)
            {
                _player = FindAnyObjectByType<FirstPersonController>();
                if (_player == null)
                {
                    return;
                }
            }

            Vector3 playerCenter = _player.transform.position + (Vector3.up * 0.9f);
            bool isInside = _boxCollider.bounds.Contains(playerCenter);

            if (isInside && !_wasInside)
            {
                HandlePlayerEntered();
            }

            _wasInside = isInside;
        }

        private void HandlePlayerEntered()
        {
            if (!string.IsNullOrEmpty(requiredFlag) &&
                (StoryState.Instance == null || !StoryState.Instance.HasFlag(requiredFlag)))
            {
                Debug.Log($"[Trigger] {name} blocked, needs flag {requiredFlag}");
                return;
            }

            if (once && _isPending)
            {
                return;
            }

            Debug.Log($"[Trigger] {name} entered, fired {eventType}");

            if (delay > 0.0f)
            {
                StartCoroutine(TriggerAfterDelay());
            }
            else
            {
                RequestEvent();
            }
        }

        private IEnumerator TriggerAfterDelay()
        {
            _isPending = true;
            yield return new WaitForSeconds(delay);
            _isPending = false;

            RequestEvent();
        }

        private void RequestEvent()
        {
            if (EventDirector.Instance != null)
            {
                EventDirector.Instance.Run(eventType, target, OnEventExecuted);
            }
            else
            {
                OnEventExecuted();
            }
        }

        private void OnEventExecuted()
        {
            _hasFired = true;

            if (!string.IsNullOrEmpty(setFlag) && StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(setFlag);
            }
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = _boxCollider != null ? _boxCollider : GetComponent<BoxCollider>();
            if (box == null)
            {
                return;
            }

            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;

            Gizmos.color = new Color(1.0f, 0.72f, 0.15f, 0.14f);
            Gizmos.DrawCube(box.center, box.size);

            Gizmos.color = new Color(1.0f, 0.72f, 0.15f, 0.58f);
            Gizmos.DrawWireCube(box.center, box.size);

            Gizmos.matrix = previousMatrix;

#if UNITY_EDITOR
            Vector3 labelPosition = transform.TransformPoint(box.center + (Vector3.up * ((box.size.y * 0.5f) + 0.2f)));
            UnityEditor.Handles.Label(labelPosition, gameObject.name);
#endif
        }
    }
}
