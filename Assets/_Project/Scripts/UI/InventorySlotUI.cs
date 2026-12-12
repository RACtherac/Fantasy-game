using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FantasyGame.Items;

namespace FantasyGame.UI
{
    /// <summary>
    /// One row/slot in the inventory window. Put this on your slot prefab and drag in its parts.
    /// Every field is optional except the Button, which is needed for clicking.
    /// </summary>
    public class InventorySlotUI : MonoBehaviour
    {
        public Button button;
        public TMP_Text nameText;
        [Tooltip("Shows \"x3\" for stacks; hidden for single items.")]
        public TMP_Text countText;
        public Image icon;
        [Tooltip("Turned on while this slot is selected.")]
        public GameObject selectedHighlight;

        public void Set(ItemStack stack, Action onClick)
        {
            if (nameText != null) nameText.text = stack.displayName;
            if (countText != null)
            {
                countText.text = stack.count > 1 ? $"x{stack.count}" : "";
                countText.gameObject.SetActive(stack.count > 1);
            }
            if (icon != null)
            {
                icon.sprite = stack.icon;
                icon.enabled = stack.icon != null;
            }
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
