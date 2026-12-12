using System;
using System.Collections.Generic;
using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Items;

namespace FantasyGame.Quests
{
    /// <summary>
    /// Holds every quest in the game and the player's progress on them. Put ONE on the player
    /// and write the quests in its Quests list. NPC dialogue choices start and hand in quests by id.
    ///
    /// Progress is counted from game events: items in the inventory (Collect), EnemyAI deaths (Kill),
    /// NpcDialogue conversations (TalkTo), QuestArea triggers (Reach) and QuestSignal components (Signal).
    /// </summary>
    public class QuestLog : MonoBehaviour
    {
        public static QuestLog Instance { get; private set; }

        [Tooltip("Every quest in the game. Dialogue choices refer to them by id.")]
        public List<QuestDefinition> quests = new List<QuestDefinition>
        {
            new QuestDefinition
            {
                id = "herbs",
                title = "Herbs for the Healer",
                description = "The healer needs herbs to treat the wounded.",
                objectives = new List<QuestObjective>
                {
                    new QuestObjective { description = "Gather herbs", type = ObjectiveType.Collect, target = "herb", amount = 3 },
                },
                turnInText = "Bring the herbs to the healer",
            },
        };

        [Tooltip("If empty, the Inventory on this object.")]
        public Inventory inventory;

        /// <summary>Quests that have been started (active, waiting for hand-in, or done), in the order they started.</summary>
        public IReadOnlyList<QuestProgress> Started => started;
        /// <summary>The quest shown by the on-screen tracker. Set by the quest log window.</summary>
        public QuestProgress Tracked { get; private set; }

        /// <summary>Something changed: a quest started, progressed, or finished. UI refreshes on this.</summary>
        public event Action Changed;
        public event Action<QuestProgress> QuestStarted;
        public event Action<QuestProgress> QuestCompleted;

        readonly List<QuestProgress> started = new List<QuestProgress>();
        readonly Dictionary<string, QuestProgress> byId = new Dictionary<string, QuestProgress>();

        void Awake()
        {
            if (Instance != null && Instance != this)
                Debug.LogWarning("[QuestLog] There is more than one QuestLog; only the last one is used.", this);
            Instance = this;
            if (inventory == null) inventory = GetComponent<Inventory>();

            foreach (var quest in quests) // so reward icons are known when a save is loaded
                foreach (var reward in quest.rewards)
                    ItemIcons.Register(reward.itemId, reward.icon);

            var seen = new HashSet<string>();
            foreach (var quest in quests)
                if (!seen.Add(quest.id))
                    Debug.LogWarning($"[QuestLog] Two quests share the id \"{quest.id}\". Give each a unique id.", this);
        }

        void OnEnable()
        {
            GameEvents.EnemyKilled += OnEnemyKilled;
            GameEvents.TalkedTo += OnTalkedTo;
            GameEvents.AreaReached += OnAreaReached;
            GameEvents.Signal += OnSignal;
            if (inventory != null) inventory.Changed += OnInventoryChanged;
        }

        void OnDisable()
        {
            GameEvents.EnemyKilled -= OnEnemyKilled;
            GameEvents.TalkedTo -= OnTalkedTo;
            GameEvents.AreaReached -= OnAreaReached;
            GameEvents.Signal -= OnSignal;
            if (inventory != null) inventory.Changed -= OnInventoryChanged;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------- Queries ----------

        public QuestDefinition FindDefinition(string questId)
        {
            if (string.IsNullOrEmpty(questId)) return null;
            foreach (var quest in quests)
                if (quest.id == questId)
                    return quest;
            return null;
        }

        public QuestProgress GetProgress(string questId) =>
            !string.IsNullOrEmpty(questId) && byId.TryGetValue(questId, out var progress) ? progress : null;

        public QuestState GetState(string questId)
        {
            var progress = GetProgress(questId);
            return progress != null ? progress.State : QuestState.NotStarted;
        }

        // ---------- Actions ----------

        /// <summary>Starts a quest. Does nothing if it is unknown or already started.</summary>
        public bool StartQuest(string questId)
        {
            if (GetProgress(questId) != null) return false;
            var definition = FindDefinition(questId);
            if (definition == null)
            {
                Debug.LogWarning($"[QuestLog] No quest with id \"{questId}\".", this);
                return false;
            }

            var progress = new QuestProgress(definition) { State = QuestState.Active };
            started.Add(progress);
            byId[questId] = progress;
            if (Tracked == null || Tracked.State == QuestState.Completed) Tracked = progress;

            GameEvents.Notify($"Quest started: {definition.title}");
            QuestStarted?.Invoke(progress);
            Refresh(progress); // items already carried count straight away
            Changed?.Invoke();
            return true;
        }

        /// <summary>Hands in a quest that is ready (all objectives done). Takes collected items and gives rewards.</summary>
        public bool CompleteQuest(string questId)
        {
            var progress = GetProgress(questId);
            if (progress == null || progress.State != QuestState.ReadyToTurnIn) return false;

            // Mark it done first, so taking the items below doesn't drop it back to Active.
            progress.State = QuestState.Completed;
            var definition = progress.Definition;
            if (inventory != null)
            {
                foreach (var objective in definition.objectives)
                    if (objective.type == ObjectiveType.Collect && objective.takeItemsOnTurnIn)
                        inventory.Remove(objective.target, Mathf.Max(1, objective.amount));
            }
            Finish(progress);
            return true;
        }

        /// <summary>Picks the quest shown by the on-screen tracker.</summary>
        public void Track(QuestProgress progress)
        {
            if (Tracked == progress) return;
            Tracked = progress;
            Changed?.Invoke();
        }

        /// <summary>Counts one step of every active objective of this type and target.</summary>
        public void Advance(ObjectiveType type, string target, int amount = 1)
        {
            bool anyChanged = false;
            foreach (var progress in started.ToArray()) // rewards can change the inventory mid-loop
            {
                if (progress.State != QuestState.Active) continue;
                bool changed = false;
                var objectives = progress.Definition.objectives;
                for (int i = 0; i < objectives.Count; i++)
                {
                    var objective = objectives[i];
                    if (objective.type != type || progress.IsObjectiveDone(i) || !progress.IsObjectiveUnlocked(i)) continue;
                    if (!Matches(objective.target, target, type == ObjectiveType.Kill)) continue;

                    progress.Counts[i] = Mathf.Min(progress.Counts[i] + amount, Mathf.Max(1, objective.amount));
                    if (progress.IsObjectiveDone(i)) GameEvents.Notify($"Done: {objective.description}");
                    changed = true;
                }
                if (changed) Refresh(progress); // may unlock the next in-order objective or finish the quest
                anyChanged |= changed;
            }
            if (anyChanged) Changed?.Invoke();
        }


        // ---------- Saving ----------

        /// <summary>A copy of the quest progress for a save file: (id, state, counts) per started quest.</summary>
        public IEnumerable<(string id, QuestState state, int[] counts)> CaptureState()
        {
            foreach (var progress in started)
                yield return (progress.Definition.id, progress.State, (int[])progress.Counts.Clone());
        }

        /// <summary>
        /// Replaces all quest progress with saved progress (loading a save). No pop-ups and no rewards are given.
        /// Quests that no longer exist in the list are skipped; objectives added since the save start at 0.
        /// </summary>
        public void RestoreState(IEnumerable<(string id, QuestState state, int[] counts)> saved, string trackedId)
        {
            started.Clear();
            byId.Clear();
            Tracked = null;

            foreach (var (id, state, counts) in saved)
            {
                var definition = FindDefinition(id);
                if (definition == null || byId.ContainsKey(id) || state == QuestState.NotStarted)
                {
                    if (definition == null) Debug.LogWarning($"[QuestLog] Saved quest \"{id}\" isn't in the Quests list any more; skipped.", this);
                    continue;
                }
                var progress = new QuestProgress(definition) { State = state };
                if (counts != null)
                    for (int i = 0; i < progress.Counts.Length && i < counts.Length; i++)
                        progress.Counts[i] = counts[i];
                started.Add(progress);
                byId[id] = progress;
            }

            Tracked = GetProgress(trackedId);
            if (Tracked == null || Tracked.State == QuestState.Completed) Tracked = FirstActive();
            Changed?.Invoke();
        }
        // ---------- Event handlers ----------

        void OnEnemyKilled(string enemyId) => Advance(ObjectiveType.Kill, enemyId);
        void OnTalkedTo(string npcId) => Advance(ObjectiveType.TalkTo, npcId);
        void OnAreaReached(string areaId) => Advance(ObjectiveType.Reach, areaId);
        void OnSignal(string signalId) => Advance(ObjectiveType.Signal, signalId);

        void OnInventoryChanged()
        {
            bool changed = false;
            foreach (var progress in started.ToArray())
                if (progress.State == QuestState.Active || progress.State == QuestState.ReadyToTurnIn)
                    changed |= Refresh(progress);
            if (changed) Changed?.Invoke();
        }

        // ---------- Internals ----------

        /// <summary>
        /// Re-reads Collect objectives from the inventory and moves the quest between Active and ReadyToTurnIn
        /// (dropping or handing away items can move it back). Returns true if anything changed.
        /// </summary>
        bool Refresh(QuestProgress progress, bool notify = true)
        {
            if (progress.State == QuestState.Completed) return false;
            bool changed = false;
            var objectives = progress.Definition.objectives;

            for (int i = 0; i < objectives.Count; i++)
            {
                var objective = objectives[i];
                if (objective.type != ObjectiveType.Collect) continue;
                bool wasDone = progress.IsObjectiveDone(i);
                int count = inventory != null ? Mathf.Min(inventory.Count(objective.target), Mathf.Max(1, objective.amount)) : 0;
                if (!progress.IsObjectiveUnlocked(i)) count = 0;
                if (count == progress.Counts[i]) continue;
                progress.Counts[i] = count;
                changed = true;
                if (notify && !wasDone && progress.IsObjectiveDone(i)) GameEvents.Notify($"Done: {objective.description}");
            }

            bool allDone = progress.AllObjectivesDone;
            if (allDone && progress.State == QuestState.Active)
            {
                if (progress.Definition.needsTurnIn)
                {
                    progress.State = QuestState.ReadyToTurnIn;
                    GameEvents.Notify(progress.Definition.turnInText);
                }
                else
                {
                    Finish(progress);
                }
                changed = true;
            }
            else if (!allDone && progress.State == QuestState.ReadyToTurnIn)
            {
                progress.State = QuestState.Active;
                changed = true;
            }
            return changed;
        }

        void Finish(QuestProgress progress)
        {
            progress.State = QuestState.Completed;
            var definition = progress.Definition;
            GameEvents.Notify($"Quest complete: {definition.title}");

            if (inventory != null)
                foreach (var reward in definition.rewards)
                {
                    if (string.IsNullOrEmpty(reward.itemId)) continue;
                    string name = string.IsNullOrEmpty(reward.itemName) ? reward.itemId : reward.itemName;
                    inventory.Add(reward.itemId, name, reward.description, reward.amount, reward.icon);
                    GameEvents.Notify(reward.amount > 1 ? $"+{reward.amount} {name}" : $"+ {name}");
                }

            if (Tracked == progress) Tracked = FirstActive();
            QuestCompleted?.Invoke(progress);
            Changed?.Invoke();
        }

        QuestProgress FirstActive()
        {
            foreach (var progress in started.ToArray())
                if (progress.State != QuestState.Completed)
                    return progress;
            return null;
        }

        static bool Matches(string wanted, string actual, bool emptyMeansAny) =>
            string.IsNullOrEmpty(wanted) ? emptyMeansAny : wanted == actual;
    }
}
