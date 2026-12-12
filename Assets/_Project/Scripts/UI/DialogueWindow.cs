using UnityEngine;
using UnityEngine.InputSystem;
using FantasyGame.Core;
using FantasyGame.Dialogue;

namespace FantasyGame.UI
{
    /// <summary>
    /// Draws the conversation box at the bottom of the screen.
    /// Choices: click, press 1-9, or move with W/S / arrows / d-pad and confirm with Space/Enter.
    /// Lines without choices: Space/Enter or click Continue. Esc leaves the conversation.
    /// Added automatically by GameHUD.
    /// </summary>
    public class DialogueWindow : MonoBehaviour
    {
        int highlighted;
        int shownNode = -1;
        DialogueNode shownNodeRef;

        void Update()
        {
            if (!DialogueRunner.IsActive)
            {
                shownNodeRef = null;
                return;
            }

            // The NPC was destroyed mid-conversation.
            if (DialogueRunner.Npc == null)
            {
                DialogueRunner.End();
                return;
            }

            var node = DialogueRunner.CurrentNode;
            if (node != shownNodeRef || DialogueRunner.NodeIndex != shownNode)
            {
                // New line: reset the highlight, and ignore input this frame so the key that
                // opened the talk (or picked the last choice) doesn't also answer this one.
                shownNodeRef = node;
                shownNode = DialogueRunner.NodeIndex;
                highlighted = 0;
                return;
            }

            if (GameInput.Cancel.WasPressedThisFrame())
            {
                DialogueRunner.End();
                return;
            }

            var choices = DialogueRunner.Choices;
            if (choices.Count == 0)
            {
                if (GameInput.Submit.WasPressedThisFrame()) DialogueRunner.Continue();
                return;
            }

            int number = PressedNumber();
            if (number >= 1 && number <= choices.Count)
            {
                DialogueRunner.Choose(number - 1);
                return;
            }

            int step = NavigationStep();
            if (step != 0) highlighted = (highlighted + step + choices.Count) % choices.Count;
            highlighted = Mathf.Clamp(highlighted, 0, choices.Count - 1);

            if (GameInput.Submit.WasPressedThisFrame()) DialogueRunner.Choose(highlighted);
        }

        static int PressedNumber()
        {
            var kb = Keyboard.current;
            if (kb == null) return 0;
            for (int i = 1; i <= 9; i++)
            {
                var digit = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i - 1);
                var numpad = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Numpad1 + i - 1);
                if (kb[digit].wasPressedThisFrame || kb[numpad].wasPressedThisFrame) return i;
            }
            return 0;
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
            if (!DialogueRunner.IsActive) return;
            var node = DialogueRunner.CurrentNode;
            if (node == null) return;

            GUI.depth = 0;
            HudStyle.Begin();

            var choices = DialogueRunner.Choices;
            const float w = 1100f;
            const float rowH = 48f;
            float h = 190f + choices.Count * rowH;
            var r = new Rect((HudStyle.Width - w) / 2f, HudStyle.Height - h - 40f, w, h);
            HudStyle.Fill(r, HudStyle.Panel);
            HudStyle.Frame(r, HudStyle.Accent * new Color(1f, 1f, 1f, 0.6f));

            GUI.Label(new Rect(r.x + 28f, r.y + 16f, w - 56f, 36f), $"<color=#e8c25a><b>{DialogueRunner.CurrentSpeaker}</b></color>", HudStyle.Label);
            GUI.Label(new Rect(r.x + 28f, r.y + 54f, w - 56f, 110f), node.text, HudStyle.Wrap);

            if (choices.Count == 0)
            {
                if (GUI.Button(new Rect(r.xMax - 260f, r.yMax - 60f, 232f, 42f), "Continue  [Space]", HudStyle.Button))
                    DialogueRunner.Continue();
            }
            else
            {
                float y = r.y + 170f;
                for (int i = 0; i < choices.Count; i++)
                {
                    var row = new Rect(r.x + 28f, y, w - 56f, rowH - 6f);
                    if (i == highlighted) HudStyle.Fill(row, HudStyle.Highlight);
                    if (GUI.Button(row, $"<color=#e8c25a>{i + 1}.</color>  {choices[i].text}", HudStyle.ButtonLeft))
                    {
                        DialogueRunner.Choose(i);
                        break; // the choices list just changed
                    }
                    y += rowH;
                }
            }

            GUI.Label(new Rect(r.x + 28f, r.yMax - 34f, 400f, 26f), "<color=#ffffff88>[Esc] leave</color>", HudStyle.Small);
        }
    }
}
