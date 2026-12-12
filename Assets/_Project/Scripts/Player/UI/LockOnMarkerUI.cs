using TMPro;
using UnityEngine;
using UnityEngine.UI;
using FantasyGame.Combat;

namespace FantasyGame.UI
{
    /// <summary>
    /// Puts your lock-on marker over the locked enemy and hides it when nothing is locked.
    ///
    /// Setup: put this on your Canvas (or any always-active UI object) and drag in the marker
    /// (e.g. a reticle Image). The name text and health fill can be children of the marker so they move with it.
    /// </summary>
    public class LockOnMarkerUI : MonoBehaviour
    {
        [Tooltip("The player's LockOnTargeter. If empty, found on the object tagged \"Player\".")]
        public LockOnTargeter targeter;

        [Header("Your UI")]
        [Tooltip("Moved over the target's aim point.")]
        public RectTransform marker;
        [Tooltip("Optional: the enemy's name.")]
        public TMP_Text nameText;
        [Tooltip("Optional: an Image with Image Type = Filled, showing the enemy's health.")]
        public Image healthFill;
        [Tooltip("Optional: hidden for enemies without Health.")]
        public GameObject healthBar;

        [Header("Feel")]
        [Tooltip("Gentle pulse of the marker's scale. 0 = off.")]
        public float pulseAmount = 0.08f;
        public float pulseSpeed = 6f;

        Camera cam;
        LockOnTarget lastTarget;

        void Start()
        {
            if (targeter == null)
            {
                var player = UIUtil.FindPlayer();
                if (player != null) targeter = player.GetComponent<LockOnTargeter>();
            }
            if (marker != null) marker.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (marker == null) return;
            if (cam == null) cam = Camera.main;

            var target = targeter != null ? targeter.Current : null;
            bool visible = target != null && UIUtil.PlaceOverWorldPoint(marker, target.AimPoint, cam);
            if (marker.gameObject.activeSelf != visible) marker.gameObject.SetActive(visible);
            if (!visible)
            {
                lastTarget = null;
                return;
            }

            if (target != lastTarget)
            {
                lastTarget = target;
                if (nameText != null) nameText.text = target.displayName;
                if (healthBar != null) healthBar.SetActive(target.Health != null);
            }

            if (healthFill != null && target.Health != null) healthFill.fillAmount = target.Health.Normalized;
            if (pulseAmount > 0f) marker.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * pulseSpeed) * pulseAmount);
        }
    }
}
