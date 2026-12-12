using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FantasyGame.Player;

namespace FantasyGame.UI
{
    /// <summary>
    /// Fills an Image from the player's Stamina. Put it on your stamina bar and drag in an Image whose
    /// Image Type is Filled. The bar can flash when you try to attack or dodge without enough stamina,
    /// and can fade out while stamina is full.
    /// </summary>
    public class StaminaBarUI : MonoBehaviour
    {
        [Tooltip("If empty, the player's Stamina (object tagged \"Player\").")]
        public Stamina stamina;
        [Tooltip("Image with Image Type = Filled.")]
        public Image fill;
        [Tooltip("Optional: shows \"60 / 100\".")]
        public TMP_Text valueText;
        [Tooltip("How fast the bar catches up. 0 = instant.")]
        public float smoothSpeed = 6f;

        [Header("Colours")]
        [Tooltip("Tint of the fill normally. Leave alpha at 0 to keep the Image's own colour.")]
        public Color normalColor = new Color(0f, 0f, 0f, 0f);
        [Tooltip("Tint while exhausted (ran dry, sprint locked).")]
        public Color exhaustedColor = new Color(0.55f, 0.45f, 0.2f, 1f);
        [Tooltip("Flash when an action failed for lack of stamina.")]
        public Color failFlashColor = new Color(1f, 0.25f, 0.2f, 1f);
        public float failFlashTime = 0.35f;

        [Header("Hide when full (optional)")]
        [Tooltip("Fades this object out while stamina is full. Needs nothing else: a CanvasGroup is added.")]
        public bool hideWhenFull;
        [Tooltip("Seconds stamina must stay full before the bar fades.")]
        public float hideDelay = 1.5f;
        public float fadeSpeed = 4f;

        float shown = 1f;
        float flashUntil = -10f;
        float fullSince;
        Color baseColor;
        CanvasGroup group;

        void Start()
        {
            if (stamina == null)
            {
                var player = UIUtil.FindPlayer();
                if (player != null) stamina = player.GetComponent<Stamina>();
            }
            if (stamina == null)
            {
                Debug.LogWarning("[StaminaBarUI] No Stamina found. Add a Stamina component to the player.", this);
                return;
            }
            stamina.Failed += OnFailed;
            shown = stamina.Normalized;
            if (fill != null) baseColor = normalColor.a > 0f ? normalColor : fill.color;
            if (hideWhenFull)
            {
                group = GetComponent<CanvasGroup>();
                if (group == null) group = gameObject.AddComponent<CanvasGroup>();
            }
        }

        void OnDestroy()
        {
            if (stamina != null) stamina.Failed -= OnFailed;
        }

        void OnFailed() => flashUntil = Time.unscaledTime + failFlashTime;

        void Update()
        {
            if (stamina == null) return;
            float dt = Time.unscaledDeltaTime;

            float target = stamina.Normalized;
            shown = smoothSpeed > 0f ? Mathf.MoveTowards(shown, target, smoothSpeed * dt) : target;

            if (fill != null)
            {
                fill.fillAmount = shown;
                Color color = stamina.Exhausted ? exhaustedColor : baseColor;
                if (Time.unscaledTime < flashUntil)
                {
                    float t = (flashUntil - Time.unscaledTime) / Mathf.Max(0.01f, failFlashTime);
                    color = Color.Lerp(color, failFlashColor, Mathf.PingPong(t * 4f, 1f));
                }
                fill.color = color;
            }

            if (valueText != null)
                valueText.text = $"{Mathf.FloorToInt(stamina.Current)} / {Mathf.CeilToInt(stamina.maxStamina)}";

            if (group != null)
            {
                if (!stamina.IsFull || Time.unscaledTime < flashUntil) fullSince = Time.unscaledTime;
                float wanted = Time.unscaledTime - fullSince > hideDelay ? 0f : 1f;
                group.alpha = Mathf.MoveTowards(group.alpha, wanted, fadeSpeed * dt);
            }
        }
    }
}
