using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Saving;
using FantasyGame.Interaction;

namespace FantasyGame.Quests
{
    /// <summary>
    /// Sends a signal that "Signal" objectives wait for (pull a lever, read a sign, light a shrine...).
    /// Tick <see cref="useWithInteract"/> to let the player trigger it with E (needs a collider), or call
    /// <see cref="Send"/> from any Inspector event (a UI button's OnClick, an animation event...).
    /// Your own scripts can also call GameEvents.RaiseSignal("id").
    /// </summary>
    public class QuestSignal : MonoBehaviour, IInteractable
    {
        public string signalId = "signal";
        [Tooltip("Only send it the first time.")]
        public bool once = true;

        [Header("Use with E (optional)")]
        public bool useWithInteract;
        [Tooltip("Lower-case action shown in the prompt: \"Press E to pull the lever\".")]
        public string prompt = "use";
        [Tooltip("Optional message shown when it is used.")]
        public string useMessage;

        bool sent;

        string flagId;

        void Awake()
        {
            flagId = "signal:" + SaveId.For(this, null) + ":" + signalId; // from the start position, so moving levers keep their id
            sent = once && WorldState.HasFlag(flagId); // used before this play-through
        }

        public string Prompt => prompt;

        public bool CanInteract(GameObject interactor) => useWithInteract && !(sent && once);

        public void Interact(GameObject interactor) => Send();

        public void Send()
        {
            if (sent && once) return;
            sent = true;
            if (once) WorldState.SetFlag(flagId);
            if (!string.IsNullOrEmpty(useMessage)) GameEvents.Notify(useMessage);
            GameEvents.RaiseSignal(signalId);
        }
    }
}
