using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FantasyGame.Quests;

namespace FantasyGame.UI
{
    /// <summary>
    /// One row in the quest log. Put this on your entry prefab and drag in its parts.
    /// Every field is optional except the Button, which is needed for clicking.
    /// </summary>
    public class QuestEntryUI : MonoBehaviour
    {
        public Button button;
        public TMP_Text titleText;
        [Tooltip("Shows \"In progress\", \"Ready to hand in\" or \"Completed\".")]
        public TMP_Text stateText;
        [Tooltip("Turned on for the quest shown by the on-screen tracker.")]
        public GameObject trackedMarker;
        [Tooltip("Turned on while this row is selected.")]
        public GameObject selectedHighlight;
        [Tooltip("Optional: faded for completed quests.")]
        public CanvasGroup canvasGroup;
        [Range(0f, 1f)] public float completedAlpha = 0.5f;

        public void Set(QuestProgress progress, bool tracked, Action onClick)
        {
            if (titleText != null) titleText.text = progress.Definition.title;
            if (stateText != null) stateText.text = QuestText.State(progress.State);
            if (trackedMarker != null) trackedMarker.SetActive(tracked);
            if (canvasGroup != null) canvasGroup.alpha = progress.State == QuestState.Completed ? completedAlpha : 1f;
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick?.Invoke());
            }
            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            if (selectedHighlight != null) selectedHighlight.SetActive(selected);
        }
    }
}
