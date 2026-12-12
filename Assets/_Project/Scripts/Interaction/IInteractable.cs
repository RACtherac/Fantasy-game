using UnityEngine;

namespace FantasyGame.Interaction
{
    /// <summary>Anything the player can use with the Interact button (pickups, NPCs, doors...).</summary>
    public interface IInteractable
    {
        /// <summary>Text shown on screen, e.g. "Pick up Silver Key".</summary>
        string Prompt { get; }
        Transform transform { get; }
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
