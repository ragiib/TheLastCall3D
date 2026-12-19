using TheLastCall.Story;
using UnityEngine;

namespace TheLastCall.Interaction
{
    public class Door : MonoBehaviour, IInteractable
    {
        [Header("Door Settings")]
        [SerializeField] private float openAngle = 100.0f;
        [SerializeField] private float speed = 3.0f;
        [SerializeField] private bool isLocked;
        [SerializeField] private string lockedMessage = "It's locked.";

        [Header("Key Settings")]
        [SerializeField] private ItemData requiredItem;
        [SerializeField] private string unlockFlag;

        public bool IsOpen { get; private set; }

        // Keep CanInteract true while locked so InteractionController still displays lockedMessage.
        public bool CanInteract => true;

        private Quaternion _closedRotation;

        private void Awake()
        {
            _closedRotation = transform.localRotation;
        }

        private void Update()
        {
            Quaternion targetRotation = IsOpen
                ? _closedRotation * Quaternion.Euler(0.0f, openAngle, 0.0f)
                : _closedRotation;

            if (Quaternion.Angle(transform.localRotation, targetRotation) <= 0.05f)
            {
                transform.localRotation = targetRotation;
                return;
            }

            float t = 1.0f - Mathf.Exp(-speed * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, t);
        }

        public string GetPrompt()
        {
            if (isLocked)
            {
                return CanUnlockWith(Inventory.Active) ? "Unlock door" : lockedMessage;
            }

            return IsOpen ? "Close door" : "Open door";
        }

        public void Interact(InteractionController interactor)
        {
            if (isLocked)
            {
                Inventory inventory = interactor != null ? interactor.GetComponentInParent<Inventory>() : null;
                if (CanUnlockWith(inventory))
                {
                    Unlock();
                    if (!string.IsNullOrEmpty(unlockFlag) && StoryState.Instance != null)
                    {
                        StoryState.Instance.SetFlag(unlockFlag);
                    }
                }
                return;
            }

            IsOpen = !IsOpen;
        }

        public void Unlock()
        {
            isLocked = false;
        }

        public void Lock()
        {
            isLocked = true;
        }

        private bool CanUnlockWith(Inventory inventory)
        {
            return isLocked && requiredItem != null && inventory != null && inventory.Has(requiredItem);
        }
    }
}
