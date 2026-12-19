using TheLastCall.Player;
using TheLastCall.Story;
using UnityEngine;

namespace TheLastCall.Core
{
    [RequireComponent(typeof(BoxCollider))]
    public class CheckpointZone : MonoBehaviour
    {
        [Header("Checkpoint")]
        [SerializeField] private string requiredFlag;
        [SerializeField] private Transform spawnPoint;

        private BoxCollider _boxCollider;
        private FirstPersonController _player;
        private bool _wasInside;
        private bool _activated;

        private void Awake()
        {
            _boxCollider = GetComponent<BoxCollider>();
            _boxCollider.isTrigger = true;
        }

        private void FixedUpdate()
        {
            if (_activated)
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
                if (!string.IsNullOrEmpty(requiredFlag) &&
                    (StoryState.Instance == null || !StoryState.Instance.HasFlag(requiredFlag)))
                {
                    _wasInside = isInside;
                    return;
                }

                _activated = true;
                if (CheckpointSystem.Instance != null)
                {
                    CheckpointSystem.Instance.SetCheckpoint(spawnPoint != null ? spawnPoint : transform);
                }
            }

            _wasInside = isInside;
        }

        private void OnDrawGizmos()
        {
            BoxCollider box = _boxCollider != null ? _boxCollider : GetComponent<BoxCollider>();
            if (box == null)
            {
                return;
            }

            Matrix4x4 prev = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.25f, 1.0f, 0.45f, 0.12f);
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(0.25f, 1.0f, 0.45f, 0.55f);
            Gizmos.DrawWireCube(box.center, box.size);
            Gizmos.matrix = prev;

#if UNITY_EDITOR
            Vector3 labelPos = transform.TransformPoint(box.center + (Vector3.up * ((box.size.y * 0.5f) + 0.2f)));
            UnityEditor.Handles.Label(labelPos, gameObject.name);
#endif
        }
    }
}
