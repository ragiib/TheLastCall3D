using TheLastCall.Story;
using UnityEngine;

namespace TheLastCall.Interaction
{
    public class Pickup : MonoBehaviour, IInteractable
    {
        [Header("Pickup Settings")]
        [SerializeField] private ItemData item;
        [SerializeField] private string flagToSet;

        public bool CanInteract => item != null;

        public string GetPrompt()
        {
            return item != null ? "Take " + item.DisplayName : string.Empty;
        }

        public void Interact(InteractionController interactor)
        {
            if (item == null || interactor == null)
            {
                return;
            }

            Inventory inventory = interactor.GetComponentInParent<Inventory>();
            if (inventory == null)
            {
                Debug.LogError($"{nameof(Pickup)} on '{name}' could not find an {nameof(Inventory)} on the interactor.", this);
                return;
            }

            inventory.Add(item);

            if (!string.IsNullOrEmpty(flagToSet) && StoryState.Instance != null)
            {
                StoryState.Instance.SetFlag(flagToSet);
            }

            Destroy(gameObject);
        }
    }
}
