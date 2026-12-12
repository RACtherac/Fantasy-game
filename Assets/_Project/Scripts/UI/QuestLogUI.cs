using System.Collections.Generic;
using TMPro;
using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Quests;

namespace FantasyGame.UI
{
    /// <summary>
    /// Press J to open/close the quest log; Esc also closes it. One row per started quest, unfinished ones first.
    /// Click a row (or use W/S, arrows, d-pad) to read it; the selected quest also becomes the tracked one.
    ///
    /// Setup: put this on your Canvas (or any always-active UI object), then drag in the window panel,
    /// the container rows go in (give it a Vertical Layout Group) and a row prefab with <see cref="QuestEntryUI"/>.
    /// The row prefab may be a disabled child of the container; it is used as a template.
    /// </summary>
    public class QuestLogUI : MonoBehaviour
    {
        [Tooltip("If empty, the QuestLog in the scene.")]
        public QuestLog questLog;

        [Header("Window")]
        public GameObject window;
        public Transform entryContainer;
        public QuestEntryUI entryPrefab;
        [Tooltip("Optional: shown when no quests have been started.")]
        public GameObject emptyMessage;
        public bool showCompleted = true;
        [Tooltip("Selecting a quest makes the on-screen tracker show it.")]
        public bool trackSelected = true;

        [Header("Details (all optional)")]
        [Tooltip("Shown only while a quest is selected.")]
        public GameObject detailsPanel;
        public TMP_Text detailTitle;
        public TMP_Text detailDescription;
        public TMP_Text detailState;
        public TMP_Text detailObjectives;
        [Tooltip("Lists the reward items. Hidden along with Rewards Panel when there are none.")]
        public TMP_Text detailRewards;
        public GameObject rewardsPanel;

        [Header("Formatting ({0} = objective)")]
        public string todoFormat = "• {0}";
        [Tooltip("TextMeshPro rich text works: <s> strikes through, <color=#888> greys out.")]
        public string doneFormat = "<color=#8a8a8a><s>{0}</s></color>";

        public bool IsOpen { get; private set; }

        readonly List<QuestEntryUI> entries = new List<QuestEntryUI>();
        readonly List<QuestProgress> shown = new List<QuestProgress>();
        readonly object uiKey = new object();
        int selected;

        void Start()
        {
            if (questLog == null) questLog = QuestLog.Instance;
            if (questLog == null) questLog = FindFirstObjectByType<QuestLog>();
            if (questLog == null) Debug.LogWarning("[QuestLogUI] No QuestLog found. Add one to the player.", this);
            else questLog.Changed += OnQuestsChanged;

            if (entryPrefab != null && entryPrefab.transform.parent == entryContainer)
                entryPrefab.gameObject.SetActive(false); // template living in the container

            UIUtil.SetVisible(window, this, false);
        }

        void OnDestroy()
        {
            if (questLog != null) questLog.Changed -= OnQuestsChanged;
            if (IsOpen) UIState.Pop(uiKey);
        }

        void Update()
        {
            if (questLog == null) return;

            if (GameInput.QuestLog.WasPressedThisFrame())
            {
                if (IsOpen) Close();
                else if (!UIState.IsBlocking) Open();
                return;
            }
            if (!IsOpen) return;

            if (GameInput.Cancel.WasPressedThisFrame())
            {
                Close();
                return;
            }

            int step = UIUtil.NavigationStep();
            if (step != 0 && shown.Count > 0) Select((selected + step + shown.Count) % shown.Count);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            UIUtil.SetVisible(window, this, true);
            Rebuild();
            // Start on the tracked quest.
            int tracked = shown.IndexOf(questLog.Tracked);
            Select(tracked >= 0 ? tracked : 0);
            UIState.Push(uiKey);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            UIUtil.SetVisible(window, this, false);
            UIState.Pop(uiKey);
        }

        /// <summary>For a close button on your window: hook its OnClick to this.</summary>
        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        void OnQuestsChanged()
        {
            if (!IsOpen) return;
            var current = selected >= 0 && selected < shown.Count ? shown[selected] : null;
            Rebuild();
            int index = shown.IndexOf(current);
            Select(index >= 0 ? index : Mathf.Clamp(selected, 0, Mathf.Max(0, shown.Count - 1)), track: false);
        }

        void Rebuild()
        {
            foreach (var entry in entries)
                if (entry != null) Destroy(entry.gameObject);
            entries.Clear();

            shown.Clear();
            foreach (var progress in questLog.Started)
                if (progress.State != QuestState.Completed)
                    shown.Add(progress);
            if (showCompleted)
                foreach (var progress in questLog.Started)
                    if (progress.State == QuestState.Completed)
                        shown.Add(progress);

            if (entryPrefab != null && entryContainer != null)
            {
                for (int i = 0; i < shown.Count; i++)
                {
                    var entry = Instantiate(entryPrefab, entryContainer);
                    entry.gameObject.SetActive(true);
                    int index = i;
                    entry.Set(shown[i], shown[i] == questLog.Tracked, () => Select(index));
                    entries.Add(entry);
                }
            }
            else
            {
                Debug.LogWarning("[QuestLogUI] Entry Prefab or Entry Container is not set.", this);
            }

            if (emptyMessage != null) emptyMessage.SetActive(shown.Count == 0);
        }

        void Select(int index) => Select(index, trackSelected);

        void Select(int index, bool track)
        {
            selected = index;
            bool has = index >= 0 && index < shown.Count;
            var progress = has ? shown[index] : null;

            if (track && progress != null && progress.State != QuestState.Completed && progress != questLog.Tracked)
            {
                questLog.Track(progress); // raises Changed -> rebuild; the rebuild keeps this selection
                return;
            }

            for (int i = 0; i < entries.Count; i++) entries[i].SetSelected(i == index);

            if (detailsPanel != null) detailsPanel.SetActive(has);
            if (detailTitle != null) detailTitle.text = progress != null ? progress.Definition.title : "";
            if (detailDescription != null) detailDescription.text = progress != null ? progress.Definition.description : "";
            if (detailState != null) detailState.text = progress != null ? QuestText.State(progress.State) : "";
            if (detailObjectives != null) detailObjectives.text = QuestText.Objectives(progress, todoFormat, doneFormat);

            string rewards = progress != null ? QuestText.Rewards(progress.Definition) : "";
            if (detailRewards != null) detailRewards.text = rewards;
            if (rewardsPanel != null) rewardsPanel.SetActive(rewards.Length > 0);
        }
    }
}
