using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FantasyGame.UI
{
    /// <summary>
    /// One answer button in the dialogue window. Put this on your choice-button prefab and drag in its parts.
    /// </summary>
    public class DialogueChoiceUI : MonoBehaviour
    {
        public Button button;
        public TMP_Text label;
        [Tooltip("Turned on while this choice is highlighted by keyboard/gamepad.")]
        public GameObject highlight;
        [Tooltip("{0} = choice number, {1} = text. Use \"{1}\" to hide numbers.")]
        public string format = "{0}. {1}";

        public void Set(int number, string text, Action onClick)
        {
            if (label != null) label.text = string.Format(format, number, text);
            if (button != null)
            {
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => onClick?.Invoke());
            }
            SetHighlighted(false);
        }

        public void SetHighlighted(bool on)
        {
            if (highlight != null) highlight.SetActive(on);
        }
    }
}
