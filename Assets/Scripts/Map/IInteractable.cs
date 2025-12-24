using SmileorDie.Player;

namespace SmileorDie.Map
{
    public interface IInteractable
    {
        bool CanInteract(PlayerController player);
        void Interact(PlayerController player);
        string GetInteractionHint();
    }
}
