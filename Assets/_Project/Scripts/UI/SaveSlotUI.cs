using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FantasyGame.Saving;

namespace FantasyGame.UI
{
    /// <summary>
    /// One save slot in the save/load panel. Put it on each slot row and drag in its parts.
    /// The Button is needed; the texts and the delete button are optional.
    /// </summary>
    public class SaveSlotUI : MonoBehaviour
    {
        public Button button;
        [Tooltip("\"Slot 1\", \"Quick Save\"...")]
        public TMP_Text titleText;
        [Tooltip("Where and when it was saved, or \"Empty\".")]
        public TMP_Text detailText;
        [Tooltip("Optional. Hidden for empty slots.")]
        public Button deleteButton;

        public void Set(string title, SaveData save, bool clickable, Action onClick, Action onDelete)
        {
            if (titleText != null) titleText.text = title;
            if (detailText != null) detailText.text = save != null ? Describe(save) : "Empty";
            if (button != null)
            {
                button.interactable = clickable;
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick?.Invoke());
            }
            if (deleteButton != null)
            {
                deleteButton.gameObject.SetActive(save != null && onDelete != null);
                deleteButton.onClick.RemoveAllListeners();
                deleteButton.onClick.AddListener(() => onDelete?.Invoke());
            }
        }

        /// <summary>"Forest  -  12 Dec 14:03  -  1h 02m played"</summary>
        public static string Describe(SaveData save)
        {
            var time = TimeSpan.FromSeconds(save.playTime);
            string played = time.TotalHours >= 1 ? $"{(int)time.TotalHours}h {time.Minutes:00}m" : $"{time.Minutes}m {time.Seconds:00}s";
            var savedAt = save.SavedAtTime;
            string when = savedAt == DateTime.MinValue ? "" : savedAt.ToString("d MMM HH:mm");
            return $"{save.scene}  -  {when}  -  {played} played";
        }
    }
}
