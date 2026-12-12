using TMPro;
using UnityEngine;
using FantasyGame.Quests;

namespace FantasyGame.UI
{
    /// <summary>
    /// The on-screen quest tracker: the tracked quest's title and objectives, always visible while playing.
    /// The newest quest is tracked automatically; picking a quest in the quest log (J) tracks that one instead.
    /// Put it on your Canvas (or another always-active object) and drag in a panel and two texts.
    /// </summary>
    public class QuestTrackerUI : MonoBehaviour
    {
        [Tooltip("If empty, the QuestLog in the scene.")]
        public QuestLog questLog;
        [Tooltip("Hidden when no quest is tracked.")]
        public GameObject panel;
        public TMP_Text titleText;
        public TMP_Text objectivesText;

        [Header("Formatting ({0} = objective)")]
        public string todoFormat = "• {0}";
        [Tooltip("TextMeshPro rich text works: <s> strikes through, <color=#888> greys out.")]
        public string doneFormat = "<color=#8a8a8a><s>{0}</s></color>";

        void Start()
        {
            if (questLog == null) questLog = QuestLog.Instance;
            if (questLog == null) questLog = FindFirstObjectByType<QuestLog>();
            if (questLog == null)
            {
                Debug.LogWarning("[QuestTrackerUI] No QuestLog found. Add one to the player.", this);
                UIUtil.SetVisible(panel, this, false);
                return;
            }
            questLog.Changed += Refresh;
            Refresh();
        }

        void OnDestroy()
        {
            if (questLog != null) questLog.Changed -= Refresh;
        }

        void Refresh()
        {
            var tracked = questLog.Tracked;
            bool show = tracked != null && tracked.State != QuestState.Completed;
            UIUtil.SetVisible(panel, this, show);
            if (!show) return;
            if (titleText != null) titleText.text = tracked.Definition.title;
            if (objectivesText != null) objectivesText.text = QuestText.Objectives(tracked, todoFormat, doneFormat);
        }
    }
}
