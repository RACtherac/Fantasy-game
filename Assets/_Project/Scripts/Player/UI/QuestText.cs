using System.Text;
using FantasyGame.Quests;

namespace FantasyGame.UI
{
    /// <summary>Turns quest progress into text for the quest log and tracker.</summary>
    public static class QuestText
    {
        /// <summary>
        /// One line per objective. Finished ones use <paramref name="doneFormat"/>, the rest <paramref name="todoFormat"/>
        /// ({0} = the objective text). In-order quests hide objectives that aren't unlocked yet.
        /// A quest waiting to be handed in ends with its turn-in line.
        /// </summary>
        public static string Objectives(QuestProgress progress, string todoFormat, string doneFormat)
        {
            if (progress == null) return "";
            var sb = new StringBuilder();
            var objectives = progress.Definition.objectives;
            for (int i = 0; i < objectives.Count; i++)
            {
                if (!progress.IsObjectiveUnlocked(i)) break;
                if (sb.Length > 0) sb.Append('\n');
                string text = progress.ObjectiveText(i);
                sb.AppendFormat(progress.IsObjectiveDone(i) || progress.State == QuestState.Completed ? doneFormat : todoFormat, text);
            }
            if (progress.State == QuestState.ReadyToTurnIn && !string.IsNullOrEmpty(progress.Definition.turnInText))
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.AppendFormat(todoFormat, progress.Definition.turnInText);
            }
            return sb.ToString();
        }

        public static string State(QuestState state)
        {
            switch (state)
            {
                case QuestState.Active: return "In progress";
                case QuestState.ReadyToTurnIn: return "Ready to hand in";
                case QuestState.Completed: return "Completed";
                default: return "";
            }
        }

        public static string Rewards(QuestDefinition quest)
        {
            var sb = new StringBuilder();
            foreach (var reward in quest.rewards)
            {
                if (string.IsNullOrEmpty(reward.itemId)) continue;
                if (sb.Length > 0) sb.Append('\n');
                string name = string.IsNullOrEmpty(reward.itemName) ? reward.itemId : reward.itemName;
                sb.Append(reward.amount > 1 ? $"{reward.amount} x {name}" : name);
            }
            return sb.ToString();
        }
    }
}
