using TheLastCall.UI;
using UnityEngine;

namespace TheLastCall.Interaction
{
    public class InspectableObject : MonoBehaviour, IInteractable
    {
        [Header("Inspection")]
        [SerializeField] private string prompt = "Inspect";
        [SerializeField] private string speaker;
        [TextArea(2, 5)]
        [SerializeField] private string subtitleText = "[PLACEHOLDER] Inspection text.";
        [SerializeField] private float duration = 3.5f;

        public bool CanInteract => true;

        public string GetPrompt()
        {
            return prompt;
        }

        public void Interact(InteractionController interactor)
        {
            if (SubtitleSystem.Instance != null)
            {
                SubtitleSystem.Instance.Show(speaker, subtitleText, duration);
            }
        }
    }
}
