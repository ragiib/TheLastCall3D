using TheLastCall.Player;
using UnityEngine;

namespace TheLastCall.Core
{
    public class RainFollower : MonoBehaviour
    {
        [SerializeField] private float heightAboveGround = 12.0f;

        private Transform _target;

        private void LateUpdate()
        {
            if (_target == null)
            {
                FirstPersonController player = FindAnyObjectByType<FirstPersonController>();
                if (player != null)
                {
                    _target = player.transform;
                }
                else
                {
                    return;
                }
            }

            Vector3 pos = _target.position;
            transform.position = new Vector3(pos.x, heightAboveGround, pos.z);
        }
    }
}
