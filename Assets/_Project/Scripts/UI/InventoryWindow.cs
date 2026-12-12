using UnityEngine;
using UnityEngine.InputSystem;
using FantasyGame.Core;
using FantasyGame.Dialogue;
using FantasyGame.Items;

namespace FantasyGame.UI
{
    /// <summary>
    /// Press I to open/close a window listing everything the player has picked up.
    /// Click an item (or use W/S, arrows, d-pad) to read its description. Esc also closes it.
    /// Added automatically by GameHUD.
    /// </summary>
    public class InventoryWindow : MonoBehaviour
    {
        [Tooltip("The player's inventory. If empty, taken from the object tagged \"Player\".")]
        public Inventory inventory;

        public bool IsOpen { get; private set; }

        readonly object uiKey = new object();
        int selected;
        Vector2 scroll;

        void Start()
        {
            if (inventory == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) inventory = player.GetComponent<Inventory>();
            }
        }

        void OnDisable()
        {
            if (IsOpen) Close();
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

            int count = inventory.items.Count;
            if (count == 0) return;
            int step = NavigationStep();
            if (step != 0) selected = (selected + step + count) % count;
            selected = Mathf.Clamp(selected, 0, count - 1);
        }

        public void Open()
        {
            IsOpen = true;
            selected = 0;
            UIState.Push(uiKey);
        }

        public void Close()
        {
            IsOpen = false;
            UIState.Pop(uiKey);
        }

        static int NavigationStep()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) return -1;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) return 1;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame) return -1;
                if (pad.dpad.down.wasPressedThisFrame) return 1;
            }
            return 0;
        }

        void OnGUI()
        {
            if (!IsOpen || inventory == null) return;
            GUI.depth = 0;
            HudStyle.Begin();

            const float w = 960f, h = 640f;
            var r = new Rect((HudStyle.Width - w) / 2f, (HudStyle.Height - h) / 2f, w, h);
            HudStyle.Fill(r, HudStyle.Panel);
            HudStyle.Frame(r, HudStyle.Accent * new Color(1f, 1f, 1f, 0.6f));

            GUI.Label(new Rect(r.x + 28f, r.y + 18f, w - 56f, 44f), "Inventory", HudStyle.Title);

            var items = inventory.items;
            const float listW = 400f;
            var listRect = new Rect(r.x + 28f, r.y + 80f, listW, h - 140f);
            var detailRect = new Rect(listRect.xMax + 24f, listRect.y, w - listW - 80f, listRect.height);
            HudStyle.Fill(listRect, HudStyle.PanelLight);
            HudStyle.Fill(detailRect, HudStyle.PanelLight);

            if (items.Count == 0)
            {
                GUI.Label(new Rect(listRect.x + 16f, listRect.y + 12f, listRect.width - 32f, 60f), "Your pack is empty.", HudStyle.Wrap);
            }
            else
            {
                const float rowH = 46f;
                var view = new Rect(0f, 0f, listRect.width - 20f, items.Count * rowH);
                scroll = GUI.BeginScrollView(listRect, scroll, view);
                for (int i = 0; i < items.Count; i++)
                {
                    var row = new Rect(0f, i * rowH, view.width, rowH - 4f);
                    if (i == selected) HudStyle.Fill(row, HudStyle.Highlight);
                    string countText = items[i].count > 1 ? $"  <color=#e8c25a>x{items[i].count}</color>" : "";
                    if (GUI.Button(row, items[i].displayName + countText, HudStyle.ButtonLeft))
                        selected = i;
                }
                GUI.EndScrollView();

                if (selected >= 0 && selected < items.Count)
                {
                    var stack = items[selected];
                    GUI.Label(new Rect(detailRect.x + 18f, detailRect.y + 14f, detailRect.width - 36f, 36f), $"<b>{stack.displayName}</b>", HudStyle.Label);
                    GUI.Label(new Rect(detailRect.x + 18f, detailRect.y + 50f, detailRect.width - 36f, 28f), $"Carried: {stack.count}", HudStyle.Small);
                    string description = string.IsNullOrEmpty(stack.description) ? "<i>Nothing more to say about it.</i>" : stack.description;
                    GUI.Label(new Rect(detailRect.x + 18f, detailRect.y + 90f, detailRect.width - 36f, detailRect.height - 110f), description, HudStyle.WrapSmall);
                }
            }

            GUI.Label(new Rect(r.x + 28f, r.yMax - 46f, w - 56f, 30f), "[I] / [Esc] close    [W/S] select", HudStyle.Small);
        }
    }
}
