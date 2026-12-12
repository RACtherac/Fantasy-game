using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using FantasyGame.Combat;
using FantasyGame.Core;
using FantasyGame.Interaction;

namespace FantasyGame.UI
{
    /// <summary>
    /// Always-on HUD: interact prompt, pick-up toasts, lock-on marker with the target's health,
    /// and the player's own health bar. Adding it also adds the Inventory and Dialogue windows.
    /// Put it on any object in the scene (e.g. an empty "UI" object).
    /// </summary>
    [RequireComponent(typeof(InventoryWindow), typeof(DialogueWindow))]
    [DefaultExecutionOrder(-50)] // before the windows, so an Esc that closes a window doesn't also free the cursor
    public class GameHUD : MonoBehaviour
    {
        [Tooltip("The player. If empty, the object tagged \"Player\" is used.")]
        public GameObject player;
        public float toastDuration = 3f;
        public bool showControlsHint = true;

        struct Toast
        {
            public string text;
            public float until;
        }

        readonly List<Toast> toasts = new List<Toast>();
        Interactor interactor;
        LockOnTargeter lockOn;
        Health health;

        void OnEnable() => GameEvents.Notification += OnNotification;
        void OnDisable() => GameEvents.Notification -= OnNotification;

        void Start()
        {
            if (player == null) player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                interactor = player.GetComponent<Interactor>();
                lockOn = player.GetComponent<LockOnTargeter>();
                health = player.GetComponent<Health>();
            }
        }

        void Update()
        {
            toasts.RemoveAll(t => Time.unscaledTime > t.until);

            // Esc with no window open frees the cursor (handy in the editor); clicking the game locks it again.
            if (!UIState.IsBlocking)
            {
                if (GameInput.Cancel.WasPressedThisFrame())
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                {
                    UIState.Apply();
                }
            }
        }

        void OnNotification(string message)
        {
            toasts.Add(new Toast { text = message, until = Time.unscaledTime + toastDuration });
            if (toasts.Count > 5) toasts.RemoveAt(0);
        }

        void OnGUI()
        {
            GUI.depth = 10; // windows draw on top
            HudStyle.Begin();

            DrawLockOnMarker();
            DrawHealth();
            DrawPrompt();
            DrawToasts();
            if (showControlsHint && !UIState.IsBlocking) DrawHint();
        }

        void DrawLockOnMarker()
        {
            var target = lockOn != null ? lockOn.Current : null;
            var cam = Camera.main;
            if (target == null || cam == null) return;

            Vector3 screen = cam.WorldToScreenPoint(target.AimPoint);
            if (screen.z < 0f) return;
            Vector2 p = HudStyle.FromScreen(screen);

            // Pulsing reticle.
            float size = 22f + Mathf.Sin(Time.unscaledTime * 6f) * 2f;
            HudStyle.Frame(new Rect(p.x - size / 2f, p.y - size / 2f, size, size), HudStyle.Accent, 3f);
            HudStyle.Fill(new Rect(p.x - 3f, p.y - 3f, 6f, 6f), HudStyle.Accent);

            float top = p.y - 60f;
            if (target.Health != null)
            {
                HudStyle.Bar(new Rect(p.x - 80f, top + 30f, 160f, 10f), target.Health.Normalized, new Color(0.78f, 0.16f, 0.12f));
            }
            if (!string.IsNullOrEmpty(target.displayName))
                GUI.Label(new Rect(p.x - 160f, top, 320f, 28f), target.displayName, HudStyle.Center);
        }

        void DrawHealth()
        {
            if (health == null) return;
            HudStyle.Bar(new Rect(32f, 32f, 320f, 20f), health.Normalized, new Color(0.7f, 0.15f, 0.12f));
            GUI.Label(new Rect(32f, 54f, 320f, 26f), $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.maxHealth)}", HudStyle.Small);
        }

        void DrawPrompt()
        {
            if (UIState.IsBlocking || interactor == null || interactor.Current == null) return;
            var r = new Rect(HudStyle.Width / 2f - 260f, HudStyle.Height * 0.72f, 520f, 44f);
            HudStyle.Fill(r, HudStyle.Panel);
            GUI.Label(r, $"<color=#e8c25a>[E]</color>  {interactor.Current.Prompt}", HudStyle.Center);
        }

        void DrawToasts()
        {
            float y = 30f;
            foreach (var toast in toasts)
            {
                var r = new Rect(HudStyle.Width / 2f - 260f, y, 520f, 38f);
                HudStyle.Fill(r, HudStyle.Panel);
                GUI.Label(r, toast.text, HudStyle.Center);
                y += 44f;
            }
        }

        void DrawHint()
        {
            const string text = "WASD move   Mouse look   Scroll zoom   Shift sprint   Space jump   E interact   I inventory   Tab / MMB lock on (flick mouse to switch)";
            GUI.Label(new Rect(32f, HudStyle.Height - 40f, HudStyle.Width - 64f, 30f), $"<color=#ffffff99>{text}</color>", HudStyle.Small);
        }
    }
}
