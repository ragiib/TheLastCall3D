using UnityEngine;

namespace TheLastCall.Interaction
{
    public class Drawer : MonoBehaviour, IInteractable
    {
        [Header("Drawer Settings")]
        [SerializeField] private Transform slidingPart;
        [SerializeField] private Vector3 openOffset = new Vector3(0.0f, 0.0f, 0.4f);
        [SerializeField] private float speed = 5.0f;

        public bool IsOpen { get; private set; }
        public bool CanInteract => _slidingPart != null;

        private Transform _slidingPart;
        private Vector3 _closedLocalPosition;

        private void Awake()
        {
            _slidingPart = slidingPart;
            if (_slidingPart == null && transform.childCount > 0)
            {
                _slidingPart = transform.GetChild(0);
            }

            if (_slidingPart == null)
            {
                Debug.LogError(
                    $"{nameof(Drawer)} on '{name}' has no slidingPart assigned and no child transform. Disabling component.",
                    this);
                enabled = false;
                return;
            }

            _closedLocalPosition = _slidingPart.localPosition;
            SetPickupCollidersEnabled(false);
        }

        private void Update()
        {
            Vector3 targetLocalPosition = IsOpen
                ? _closedLocalPosition + openOffset
                : _closedLocalPosition;

            if ((_slidingPart.localPosition - targetLocalPosition).sqrMagnitude <= 0.000001f)
            {
                _slidingPart.localPosition = targetLocalPosition;
                return;
            }

            float t = 1.0f - Mathf.Exp(-speed * Time.deltaTime);
            _slidingPart.localPosition = Vector3.Lerp(_slidingPart.localPosition, targetLocalPosition, t);
        }

        public string GetPrompt()
        {
            return IsOpen ? "Close drawer" : "Open drawer";
        }

        public void Interact(InteractionController interactor)
        {
            IsOpen = !IsOpen;
            SetPickupCollidersEnabled(IsOpen);
        }

        private void SetPickupCollidersEnabled(bool isEnabled)
        {
            Pickup[] pickups = _slidingPart.GetComponentsInChildren<Pickup>(true);
            for (int i = 0; i < pickups.Length; i++)
            {
                Collider[] colliders = pickups[i].GetComponentsInChildren<Collider>(true);
                for (int j = 0; j < colliders.Length; j++)
                {
                    colliders[j].enabled = isEnabled;
                }
            }
        }
    }
}
