using TheLastCall.UI;
using UnityEngine;

namespace TheLastCall.Interaction
{
    public class ReadableNote : MonoBehaviour, IInteractable
    {
        [Header("Note Content")]
        [SerializeField] private string title = "[PLACEHOLDER] Note Title";
        [TextArea(4, 12)]
        [SerializeField] private string body = "[PLACEHOLDER] Replace this with real story text later.";
        [SerializeField] private string flagToSet;

        public string Title => title;
        public string Body => body;
        public string FlagToSet => flagToSet;
        public bool CanInteract => true;

        public string GetPrompt()
        {
            return "Read note";
        }

        public void Interact(InteractionController interactor)
        {
            if (interactor == null)
            {
                return;
            }

            NoteReaderUI noteReader = interactor.GetComponentInParent<NoteReaderUI>();
            if (noteReader == null)
            {
                Debug.LogError(
                    $"{nameof(ReadableNote)} on '{name}' could not find a {nameof(NoteReaderUI)} on the interactor.",
                    this);
                return;
            }

            noteReader.Open(this);
        }
    }
}
