using TheLastCall.Player;
using UnityEngine;

namespace TheLastCall.Core
{
    [RequireComponent(typeof(BoxCollider))]
    public class SequenceTrigger : MonoBehaviour
    {
        [Header("Sequence Settings")]
        [SerializeField] private SequenceRunner runner;
        [SerializeField] private string sequenceId;
        [SerializeField] private bool once = true;

        private BoxCollider _boxCollider;
        private FirstPersonController _player;
        private bool _wasInside;
        private bool _hasFired;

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
                _hasFired = true;
                Debug.Log($"[Sequence] Trigger '{name}' entered -> '{sequenceId}'");

                if (runner != null)
                {
                    runner.RunSequence(sequenceId);
                }
                else
                {
                    Debug.LogWarning($"[Sequence] Trigger '{name}' has no SequenceRunner assigned.");
                }
            }

            _wasInside = isInside;
        }

        public void ResetTrigger()
        {
            _hasFired = false;
            _wasInside = false;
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

            Gizmos.color = new Color(0.25f, 0.78f, 1.0f, 0.14f);
            Gizmos.DrawCube(box.center, box.size);

            Gizmos.color = new Color(0.25f, 0.78f, 1.0f, 0.58f);
            Gizmos.DrawWireCube(box.center, box.size);

            Gizmos.matrix = previousMatrix;

#if UNITY_EDITOR
            Vector3 labelPosition = transform.TransformPoint(box.center + (Vector3.up * ((box.size.y * 0.5f) + 0.2f)));
            UnityEditor.Handles.Label(labelPosition, gameObject.name);
#endif
        }
    }
}
