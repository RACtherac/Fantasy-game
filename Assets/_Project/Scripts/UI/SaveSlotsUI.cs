using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FantasyGame.Core;
using FantasyGame.Saving;

namespace FantasyGame.UI
{
    /// <summary>
    /// The save / load panel: a few slot rows. Opened in Save mode (pause menu) or Load mode
    /// (main menu or pause menu). In Save mode clicking a slot saves into it (overwriting);
    /// in Load mode clicking a filled slot loads it.
    ///
    /// Setup: put this on the Canvas, drag your slots panel into <see cref="panel"/> and the panel to
    /// return to into <see cref="showOnBack"/>. Place one row per slot in the panel (each with
    /// <see cref="SaveSlotUI"/>) and drag them into <see cref="slots"/>: the first is "slot1", and so on.
    /// </summary>
    public class SaveSlotsUI : MonoBehaviour
    {
        public enum Mode { Save, Load }

        [Header("Show / hide")]
        public GameObject panel;
        [Tooltip("Shown again when the panel closes (the pause or main menu panel).")]
        public GameObject showOnBack;
        public bool escapeGoesBack = true;

        [Header("Slots")]
        [Tooltip("One row per save slot, top to bottom: slot1, slot2...")]
        public List<SaveSlotUI> slots = new List<SaveSlotUI>();
        [Tooltip("Optional row for the F5 quick save. Shown in Load mode only.")]
        public SaveSlotUI quickSaveSlot;
        [Tooltip("Ask before overwriting a filled slot: the first click arms it, the second saves.")]
        public bool confirmOverwrite = true;

        [Header("Texts and buttons (optional)")]
        public TMP_Text titleText;
        public string saveTitle = "Save Game";
        public string loadTitle = "Load Game";
        public Button backButton;

        public event Action Closed;

        public bool IsOpen { get; private set; }
        public Mode CurrentMode { get; private set; }

        readonly object uiKey = new object();
        int armedSlot = -1;
        string armedDelete;

        public static string SlotName(int index) => "slot" + (index + 1);

        void Start()
        {
            if (backButton != null) backButton.onClick.AddListener(Back);
            if (!IsOpen) UIUtil.SetVisible(panel, this, false);
        }

        void OnDisable()
        {
            if (IsOpen) UIState.Pop(uiKey);
        }

        void Update()
        {
            if (IsOpen && escapeGoesBack && GameInput.Cancel.WasPressedThisFrame()) Back();
        }

        public void OpenSave() => Open(Mode.Save);
        public void OpenLoad() => Open(Mode.Load);

        public void Open(Mode mode)
        {
            UIUtil.EnsureEventSystem();
            CurrentMode = mode;
            IsOpen = true;
            armedSlot = -1;
            armedDelete = null;
            UIUtil.SetVisible(panel, this, true);
            if (showOnBack != null && showOnBack != panel) showOnBack.SetActive(false);
            UIState.Push(uiKey);
            if (titleText != null) titleText.text = mode == Mode.Save ? saveTitle : loadTitle;
            Refresh();
            if (slots.Count > 0 && slots[0] != null && slots[0].button != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(slots[0].button.gameObject);
        }

        public void Back()
        {
            if (!IsOpen) return;
            IsOpen = false;
            UIUtil.SetVisible(panel, this, false);
            UIState.Pop(uiKey);
            if (showOnBack != null) showOnBack.SetActive(true);
            Closed?.Invoke();
        }

        void Refresh()
        {
            bool saving = CurrentMode == Mode.Save;
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i] == null) continue;
                int index = i;
                string name = SlotName(i);
                var save = SaveSystem.Peek(name);
                string title = armedDelete == name ? "Delete? Click delete again"
                    : armedSlot == i ? "Overwrite? Click again" : $"Slot {i + 1}";
                slots[i].Set(title, save, saving || save != null, () => OnSlotClicked(index), () => Delete(name));
            }

            if (quickSaveSlot != null)
            {
                var quick = SaveSystem.Peek(SaveSystem.QuickSlot);
                quickSaveSlot.gameObject.SetActive(!saving);
                quickSaveSlot.Set(armedDelete == SaveSystem.QuickSlot ? "Delete? Click delete again" : "Quick Save", quick, quick != null, () => LoadSlot(SaveSystem.QuickSlot), () => Delete(SaveSystem.QuickSlot));
            }
        }

        void OnSlotClicked(int index)
        {
            string name = SlotName(index);
            if (CurrentMode == Mode.Load)
            {
                LoadSlot(name);
                return;
            }

            if (confirmOverwrite && SaveSystem.Exists(name) && armedSlot != index)
            {
                armedSlot = index; // first click on a filled slot: ask
                armedDelete = null;
                Refresh();
                return;
            }
            armedSlot = -1;
            armedDelete = null;
            SaveSystem.Save(name);
            Refresh();
        }

        void LoadSlot(string name)
        {
            if (SaveSystem.Load(name)) IsOpen = false; // the scene is changing
        }

        void Delete(string name)
        {
            armedSlot = -1;
            if (armedDelete != name)
            {
                armedDelete = name; // first click: ask
                Refresh();
                return;
            }
            armedDelete = null;
            SaveSystem.Delete(name);
            Refresh();
        }
    }
}
