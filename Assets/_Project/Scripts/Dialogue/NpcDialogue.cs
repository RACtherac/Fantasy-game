using System.Collections.Generic;
using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Interaction;
using FantasyGame.Player;

namespace FantasyGame.Dialogue
{
    /// <summary>
    /// A person the player can talk to. Write the conversation straight into <see cref="nodes"/> in the Inspector;
    /// it starts at node 0. Needs a collider so the player's Interactor can find it.
    /// </summary>
    public class NpcDialogue : MonoBehaviour, IInteractable
    {
        public string npcId = "npc";
        public string displayName = "Stranger";
        [Tooltip("Turn NPC and player to face each other when talking.")]
        public bool faceEachOther = true;

        [Tooltip("The conversation. Starts at node 0.")]
        public List<DialogueNode> nodes = new List<DialogueNode>
        {
            new DialogueNode
            {
                text = "Well met, traveller. What brings you here?",
                choices = new List<DialogueChoice>
                {
                    new DialogueChoice { text = "Just passing through.", nextNode = 1 },
                    new DialogueChoice { text = "Goodbye.", nextNode = -1 },
                },
            },
            new DialogueNode { text = "Then mind the road. It is not as safe as it was." },
        };

        public string Prompt => $"Talk to {displayName}";

        public bool CanInteract(GameObject interactor) => nodes.Count > 0 && !DialogueRunner.IsActive;

        public void Interact(GameObject interactor)
        {
            if (faceEachOther)
            {
                Vector3 toPlayer = interactor.transform.position - transform.position;
                toPlayer.y = 0f;
                if (toPlayer.sqrMagnitude > 0.001f) transform.rotation = Quaternion.LookRotation(toPlayer);
                var controller = interactor.GetComponent<PlayerController>();
                if (controller != null) controller.SnapFace(-toPlayer);
            }

            GameEvents.RaiseTalkedTo(npcId);
            DialogueRunner.Begin(this, interactor);
        }
    }
}
