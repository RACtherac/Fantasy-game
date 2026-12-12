using UnityEngine;

namespace FantasyGame.Interaction
{
    /// <summary>Anything the player can use with the Interact button (pickups, NPCs, doors...).</summary>
    public interface IInteractable
    {
        /// <summary>What pressing Interact does, lower-case, e.g. "pick up Silver Key". The prompt shows "Press E to pick up Silver Key".</summary>
        string Prompt { get; }
        Transform transform { get; }
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
