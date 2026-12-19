namespace TheLastCall.Interaction
{
    public interface IInteractable
    {
        string GetPrompt();
        bool CanInteract { get; }
        void Interact(InteractionController interactor);
    }
}
