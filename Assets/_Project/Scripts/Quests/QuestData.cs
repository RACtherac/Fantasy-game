using System;
using System.Collections.Generic;
using UnityEngine;

namespace FantasyGame.Quests
{
    public enum QuestState { NotStarted, Active, ReadyToTurnIn, Completed }

    public enum ObjectiveType
    {
        [Tooltip("Carry this many of an item (target = item id). Counts what is in the inventory right now.")]
        Collect,
        [Tooltip("Kill enemies (target = enemy id on EnemyAI; empty = any enemy).")]
        Kill,
        [Tooltip("Talk to an NPC (target = npc id on NpcDialogue).")]
        TalkTo,
        [Tooltip("Walk into a QuestArea (target = its area id).")]
        Reach,
        [Tooltip("Wait for a QuestSignal to be sent (target = signal id).")]
        Signal,
    }

    /// <summary>One thing the player must do, e.g. "Kill 3 wolves".</summary>
    [Serializable]
    public class QuestObjective
    {
        [Tooltip("Shown in the quest log and tracker, e.g. \"Gather herbs\".")]
        public string description = "Do something";
        public ObjectiveType type = ObjectiveType.Collect;
        [Tooltip("Item id, enemy id, npc id, area id or signal id, depending on the type.")]
        public string target;
        [Min(1)] public int amount = 1;
        [Tooltip("Collect only: take the items from the player when the quest is handed in.")]
        public bool takeItemsOnTurnIn = true;
    }

    /// <summary>An item given when the quest completes.</summary>
    [Serializable]
    public class QuestReward
    {
        public string itemId;
        public string itemName;
        [TextArea(1, 3)] public string description;
        public Sprite icon;
        [Min(1)] public int amount = 1;
    }

    /// <summary>A quest, written in the Inspector on the QuestLog.</summary>
    [Serializable]
    public class QuestDefinition
    {
        [Tooltip("Used by dialogue choices to start / hand in this quest. Must be unique.")]
        public string id = "quest";
        public string title = "New Quest";
        [TextArea(2, 5)] public string description;
        [Tooltip("On: objectives unlock one at a time, top to bottom. Off: all at once, any order.")]
        public bool inOrder;
        public List<QuestObjective> objectives = new List<QuestObjective>();

        [Header("Finishing")]
        [Tooltip("On: when every objective is done the quest waits to be handed in through a dialogue choice " +
                 "(Complete Quest Id). Off: it completes by itself.")]
        public bool needsTurnIn = true;
        [Tooltip("Shown in the log while the quest waits to be handed in, e.g. \"Return to Edda\".")]
        public string turnInText = "Return to the quest giver";
        public List<QuestReward> rewards = new List<QuestReward>();
    }

    /// <summary>The player's progress on one quest.</summary>
    public class QuestProgress
    {
        public QuestDefinition Definition { get; }
        public QuestState State { get; internal set; }
        /// <summary>Progress per objective (same order as Definition.objectives).</summary>
        public int[] Counts { get; }

        public QuestProgress(QuestDefinition definition)
        {
            Definition = definition;
            Counts = new int[definition.objectives.Count];
        }

        public bool IsObjectiveDone(int index) =>
            index >= 0 && index < Counts.Length && Counts[index] >= Mathf.Max(1, Definition.objectives[index].amount);

        /// <summary>In-order quests: an objective only counts once all before it are done.</summary>
        public bool IsObjectiveUnlocked(int index)
        {
            if (!Definition.inOrder) return true;
            for (int i = 0; i < index; i++)
                if (!IsObjectiveDone(i))
                    return false;
            return true;
        }

        public bool AllObjectivesDone
        {
            get
            {
                for (int i = 0; i < Counts.Length; i++)
                    if (!IsObjectiveDone(i))
                        return false;
                return true;
            }
        }

        /// <summary>"Gather herbs (2/5)" style text for one objective.</summary>
        public string ObjectiveText(int index)
        {
            var objective = Definition.objectives[index];
            int needed = Mathf.Max(1, objective.amount);
            return needed > 1
                ? $"{objective.description} ({Mathf.Min(Counts[index], needed)}/{needed})"
                : objective.description;
        }
    }
}
