using System;
using System.Collections.Generic;
using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Items;
using FantasyGame.Quests;

namespace FantasyGame.Dialogue
{
    /// <summary>
    /// Runs one conversation at a time. DialogueUI shows it and calls <see cref="Continue"/> / <see cref="Choose"/>.
    /// While a conversation runs, gameplay input is off and the cursor is free.
    /// </summary>
    public static class DialogueRunner
    {
        static readonly object uiKey = new object();
        static readonly List<DialogueChoice> visibleChoices = new List<DialogueChoice>();

        public static NpcDialogue Npc { get; private set; }
        public static int NodeIndex { get; private set; }
        /// <summary>True from Begin until End, even if the NPC object is destroyed mid-talk (call End then).</summary>
        public static bool IsActive { get; private set; }

        public static DialogueNode CurrentNode =>
            Npc != null && NodeIndex >= 0 && NodeIndex < Npc.nodes.Count ? Npc.nodes[NodeIndex] : null;

        public static string CurrentSpeaker
        {
            get
            {
                var node = CurrentNode;
                if (node == null) return "";
                return string.IsNullOrEmpty(node.speaker) ? Npc.displayName : node.speaker;
            }
        }

        /// <summary>Choices of the current node the player is allowed to pick (item and quest conditions met).</summary>
        public static IReadOnlyList<DialogueChoice> Choices => visibleChoices;

        public static event Action Started;
        public static event Action Ended;

        static Inventory playerInventory;

        public static void Begin(NpcDialogue npc, GameObject player)
        {
            if (npc == null || npc.nodes.Count == 0 || IsActive) return;
            Npc = npc;
            IsActive = true;
            playerInventory = player != null ? player.GetComponent<Inventory>() : null;
            UIState.Push(uiKey);
            Started?.Invoke();
            GoTo(npc.StartNode);
        }

        /// <summary>True when the current node shows a Continue button instead of choices.</summary>
        public static bool ShowsContinue => IsActive && visibleChoices.Count == 0;

        /// <summary>
        /// Advance a node that shows no choices. A node whose choices are all hidden (missing items)
        /// ends the conversation instead, so the player is never stuck.
        /// </summary>
        public static void Continue()
        {
            var node = CurrentNode;
            if (node == null || visibleChoices.Count > 0) return;
            if (node.choices.Count == 0) GoTo(node.next);
            else End();
        }

        /// <summary>Pick one of <see cref="Choices"/> by index.</summary>
        public static void Choose(int index)
        {
            if (!IsActive || index < 0 || index >= visibleChoices.Count) return;
            var choice = visibleChoices[index];

            // Hand in first: the quest takes its own items, before this choice takes or gives any.
            var quests = QuestLog.Instance;
            if (quests != null && !string.IsNullOrEmpty(choice.completeQuestId)) quests.CompleteQuest(choice.completeQuestId);

            if (playerInventory != null)
            {
                if (choice.takeRequiredItem && !string.IsNullOrEmpty(choice.requiresItemId))
                {
                    string name = NameOf(choice.requiresItemId);
                    if (playerInventory.Remove(choice.requiresItemId, choice.requiresAmount))
                        GameEvents.Notify(choice.requiresAmount > 1 ? $"-{choice.requiresAmount} {name}" : $"- {name}");
                }
                if (!string.IsNullOrEmpty(choice.giveItemId))
                {
                    string name = string.IsNullOrEmpty(choice.giveItemName) ? choice.giveItemId : choice.giveItemName;
                    playerInventory.Add(choice.giveItemId, name, choice.giveItemDescription, choice.giveAmount, choice.giveItemIcon);
                    GameEvents.Notify(choice.giveAmount > 1 ? $"+{choice.giveAmount} {name}" : $"+ {name}");
                }
            }

            if (quests != null)
            {
                if (!string.IsNullOrEmpty(choice.startQuestId)) quests.StartQuest(choice.startQuestId);
            }
            else if (!string.IsNullOrEmpty(choice.startQuestId) || !string.IsNullOrEmpty(choice.completeQuestId))
            {
                Debug.LogWarning("[Dialogue] A choice uses a quest but there is no QuestLog. Add one to the player.");
            }

            GoTo(choice.nextNode);
        }

        public static void End()
        {
            if (!IsActive) return;
            Npc = null;
            IsActive = false;
            playerInventory = null;
            visibleChoices.Clear();
            UIState.Pop(uiKey);
            Ended?.Invoke();
        }

        static void GoTo(int index)
        {
            if (Npc == null || index < 0 || index >= Npc.nodes.Count)
            {
                End();
                return;
            }

            NodeIndex = index;
            visibleChoices.Clear();
            foreach (var choice in Npc.nodes[index].choices)
                if (IsAvailable(choice))
                    visibleChoices.Add(choice);

            if (Npc.nodes[index].choices.Count > 0 && visibleChoices.Count == 0)
                Debug.LogWarning($"[Dialogue] {Npc.displayName}: node {index} has no available choices; Continue will end the conversation.", Npc);
        }

        static bool IsAvailable(DialogueChoice choice)
        {
            if (!string.IsNullOrEmpty(choice.requiresItemId)
                && (playerInventory == null || !playerInventory.Has(choice.requiresItemId, choice.requiresAmount)))
                return false;

            var quests = QuestLog.Instance;
            bool usesQuests = !string.IsNullOrEmpty(choice.startQuestId) || !string.IsNullOrEmpty(choice.completeQuestId)
                              || !string.IsNullOrEmpty(choice.showIfQuestId);
            if (!usesQuests) return true;
            if (quests == null) return string.IsNullOrEmpty(choice.completeQuestId) && string.IsNullOrEmpty(choice.showIfQuestId);

            if (!string.IsNullOrEmpty(choice.startQuestId) && quests.GetState(choice.startQuestId) != QuestState.NotStarted)
                return false; // already taken
            if (!string.IsNullOrEmpty(choice.completeQuestId) && quests.GetState(choice.completeQuestId) != QuestState.ReadyToTurnIn)
                return false; // nothing to hand in yet
            if (!string.IsNullOrEmpty(choice.showIfQuestId) && quests.GetState(choice.showIfQuestId) != choice.showIfQuestState)
                return false;
            return true;
        }

        static string NameOf(string itemId)
        {
            if (playerInventory != null)
                foreach (var stack in playerInventory.items)
                    if (stack.id == itemId)
                        return stack.displayName;
            return itemId;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            Npc = null;
            IsActive = false;
            playerInventory = null;
            visibleChoices.Clear();
            Started = null;
            Ended = null;
        }
    }
}
