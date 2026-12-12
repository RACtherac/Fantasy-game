using UnityEngine;

namespace FantasyGame.UI
{
    /// <summary>
    /// Shared look for the placeholder UI. Everything is drawn with IMGUI (OnGUI), so the game needs
    /// no UI prefabs, fonts or sprites. Layout uses a virtual 1080-pixel-tall screen that scales to fit.
    /// Swap for uGUI / UI Toolkit later when there is real UI art.
    /// </summary>
    public static class HudStyle
    {
        public const float ReferenceHeight = 1080f;

        public static readonly Color Panel = new Color(0.05f, 0.04f, 0.03f, 0.82f);
        public static readonly Color PanelLight = new Color(1f, 1f, 1f, 0.06f);
        public static readonly Color Accent = new Color(0.91f, 0.76f, 0.35f, 1f);
        public static readonly Color Highlight = new Color(0.91f, 0.76f, 0.35f, 0.22f);

        public static GUIStyle Label, Title, Small, Center, Wrap, WrapSmall, Button, ButtonLeft;

        /// <summary>Virtual screen width after scaling.</summary>
        public static float Width { get; private set; }
        public static float Height => ReferenceHeight;
        public static float Scale { get; private set; } = 1f;

        /// <summary>Call first in every OnGUI.</summary>
        public static void Begin()
        {
            EnsureStyles();
            Scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1f));
            Width = Screen.width / Scale;
        }

        /// <summary>Screen pixel position (origin bottom-left, e.g. from WorldToScreenPoint) to virtual GUI position.</summary>
        public static Vector2 FromScreen(Vector3 screen) => new Vector2(screen.x / Scale, (Screen.height - screen.y) / Scale);

        public static void Fill(Rect rect, Color color)
        {
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, 0f);
        }

        public static void Frame(Rect rect, Color color, float thickness = 2f)
        {
            Fill(new Rect(rect.x, rect.y, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            Fill(new Rect(rect.x, rect.y, thickness, rect.height), color);
            Fill(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }

        public static void Bar(Rect rect, float fill, Color color)
        {
            Fill(rect, new Color(0f, 0f, 0f, 0.65f));
            Fill(new Rect(rect.x + 1f, rect.y + 1f, (rect.width - 2f) * Mathf.Clamp01(fill), rect.height - 2f), color);
        }

        static void EnsureStyles()
        {
            if (Label != null) return;
            Label = new GUIStyle(GUI.skin.label) { fontSize = 22, richText = true };
            Label.normal.textColor = new Color(0.95f, 0.92f, 0.85f);
            Title = new GUIStyle(Label) { fontSize = 34, fontStyle = FontStyle.Bold };
            Title.normal.textColor = Accent;
            Small = new GUIStyle(Label) { fontSize = 18 };
            Center = new GUIStyle(Label) { alignment = TextAnchor.MiddleCenter };
            Wrap = new GUIStyle(Label) { wordWrap = true };
            WrapSmall = new GUIStyle(Small) { wordWrap = true };
            Button = new GUIStyle(GUI.skin.button) { fontSize = 20, alignment = TextAnchor.MiddleCenter, richText = true };
            ButtonLeft = new GUIStyle(Button) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(16, 16, 4, 4) };
        }
    }
}
