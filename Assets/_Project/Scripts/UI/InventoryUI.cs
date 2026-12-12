using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using FantasyGame.Core;
using FantasyGame.Dialogue;
using FantasyGame.Items;

namespace FantasyGame.UI
{
    /// <summary>
    /// Press I to open/close the inventory window; Esc also closes it. One slot is made per item kind.
    /// Click a slot (or use W/S, arrows, d-pad) to show its name, description and icon in the details area.
    ///
    /// Setup: put this on your Canvas (or any always-active UI object), then drag in:
    /// the window panel, the container the slots go in (e.g. an object with a Vertical Layout Group
    /// or Grid Layout Group), and a slot prefab that has <see cref="InventorySlotUI"/> on it.
    /// The slot prefab may be a disabled child of the container; it is used as a template.
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [Tooltip("The player's inventory. If empty, found on the object tagged \"Player\".")]
        public Inventory inventory;

        [Header("Window")]
        [Tooltip("The inventory panel to show/hide.")]
        public GameObject window;
        [Tooltip("Where slots are created (give it a Layout Group).")]
        public Transform slotContainer;
        public InventorySlotUI slotPrefab;
        [Tooltip("Optional: shown when the inventory is empty.")]
        public GameObject emptyMessage;

        [Header("Details (all optional)")]
        [Tooltip("Shown only while an item is selected.")]
        public GameObject detailsPanel;
        public TMP_Text detailName;
        public TMP_Text detailDescription;
        public TMP_Text detailCount;
        public Image detailIcon;

        public bool IsOpen { get; private set; }

        readonly List<InventorySlotUI> slots = new List<InventorySlotUI>();
        readonly object uiKey = new object();
        int selected;

        void Start()
        {
            if (inventory == null)
            {
                var player = UIUtil.FindPlayer();
                if (player != null) inventory = player.GetComponent<Inventory>();
            }
            if (inventory == null) Debug.LogWarning("[InventoryUI] No Inventory found. Add one to the player.", this);
            else inventory.Changed += OnInventoryChanged;

            if (slotPrefab != null && slotPrefab.transform.parent == slotContainer)
                slotPrefab.gameObject.SetActive(false); // template living in the container

            UIUtil.SetVisible(window, this, false);
        }

        void OnDestroy()
        {
            if (inventory != null) inventory.Changed -= OnInventoryChanged;
            if (IsOpen) UIState.Pop(uiKey);
        }

        void Update()
        {
            if (inventory == null) return;

            if (GameInput.Inventory.WasPressedThisFrame())
            {
                if (IsOpen) Close();
                else if (!DialogueRunner.IsActive) Open();
                return;
            }
            if (!IsOpen) return;

            if (GameInput.Cancel.WasPressedThisFrame())
            {
                Close();
                return;
            }

            int step = NavigationStep();
            if (step != 0 && slots.Count > 0) Select((selected + step + slots.Count) % slots.Count);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            selected = 0;
            UIUtil.SetVisible(window, this, true);
            Rebuild();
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

        void OnInventoryChanged()
        {
            if (IsOpen) Rebuild();
        }

        void Rebuild()
        {
            foreach (var slot in slots)
                if (slot != null) Destroy(slot.gameObject);
            slots.Clear();

            var items = inventory.items;
            if (slotPrefab != null && slotContainer != null)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    var slot = Instantiate(slotPrefab, slotContainer);
                    slot.gameObject.SetActive(true);
                    int index = i;
                    slot.Set(items[i], () => Select(index));
                    slots.Add(slot);
                }
            }
            else
            {
                Debug.LogWarning("[InventoryUI] Slot Prefab or Slot Container is not set.", this);
            }

            if (emptyMessage != null) emptyMessage.SetActive(items.Count == 0);
            Select(Mathf.Clamp(selected, 0, Mathf.Max(0, items.Count - 1)));
        }

        void Select(int index)
        {
            var items = inventory.items;
            selected = index;
            for (int i = 0; i < slots.Count; i++) slots[i].SetSelected(i == index);

            bool has = index >= 0 && index < items.Count;
            if (detailsPanel != null) detailsPanel.SetActive(has);
            var stack = has ? items[index] : null;

            if (detailName != null) detailName.text = stack != null ? stack.displayName : "";
            if (detailDescription != null) detailDescription.text = stack != null ? stack.description : "";
            if (detailCount != null) detailCount.text = stack != null ? $"Carried: {stack.count}" : "";
            if (detailIcon != null)
            {
                detailIcon.sprite = stack != null ? stack.icon : null;
                detailIcon.enabled = stack != null && stack.icon != null;
            }
        }

        static int NavigationStep()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) return -1;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) return 1;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame) return -1;
                if (pad.dpad.down.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame) return 1;
            }
            return 0;
        }
    }
}
