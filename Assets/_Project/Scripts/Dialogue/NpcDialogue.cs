using System.Collections.Generic;
using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Interaction;
using FantasyGame.Items;
using FantasyGame.Player;
using FantasyGame.Quests;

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

        [Tooltip("Optional: start somewhere other than node 0 depending on quests. The first rule that matches wins.")]
        public List<DialogueStartRule> startRules = new List<DialogueStartRule>();

        public string Prompt => $"talk to {displayName}";

        /// <summary>The node the conversation opens with right now.</summary>
        public int StartNode
        {
            get
            {
                var log = QuestLog.Instance;
                if (log != null)
                    foreach (var rule in startRules)
                        if (!string.IsNullOrEmpty(rule.questId) && log.GetState(rule.questId) == rule.whenState)
                            return rule.startNode;
                return 0;
            }
        }

        void Awake()
        {
            foreach (var node in nodes) // so icons of items this NPC gives are known when a save is loaded
                foreach (var choice in node.choices)
                    ItemIcons.Register(choice.giveItemId, choice.giveItemIcon);
        }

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
