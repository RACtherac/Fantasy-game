using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FantasyGame.Combat;

namespace FantasyGame.UI
{
    /// <summary>
    /// Fills an Image from a Health component. With no Health set, it shows the player's.
    /// Put it on your health bar and drag in an Image whose Image Type is Filled.
    /// </summary>
    public class HealthBarUI : MonoBehaviour
    {
        [Tooltip("If empty, the player's Health (object tagged \"Player\").")]
        public Health health;
        [Tooltip("Image with Image Type = Filled.")]
        public Image fill;
        [Tooltip("Optional: shows \"75 / 100\".")]
        public TMP_Text valueText;
        [Tooltip("How fast the bar catches up. 0 = instant.")]
        public float smoothSpeed = 4f;

        float shown = 1f;

        void Start()
        {
            if (health == null)
            {
                var player = UIUtil.FindPlayer();
                if (player != null) health = player.GetComponent<Health>();
            }
            if (health != null) shown = health.Normalized;
        }

        void Update()
        {
            if (health == null) return;
            float target = health.Normalized;
            shown = smoothSpeed > 0f ? Mathf.MoveTowards(shown, target, smoothSpeed * Time.unscaledDeltaTime) : target;
            if (fill != null) fill.fillAmount = shown;
            if (valueText != null) valueText.text = $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.maxHealth)}";
        }
    }
}
