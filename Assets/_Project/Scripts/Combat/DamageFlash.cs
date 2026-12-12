using UnityEngine;

namespace FantasyGame.Combat
{
    /// <summary>
    /// Briefly tints a character's renderers when it takes damage, so hits are easy to see before
    /// there are hit animations or effects. Put it next to a Health component (player or enemy).
    /// Works with the Built-in and URP Lit shaders (sets _Color and _BaseColor).
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class DamageFlash : MonoBehaviour
    {
        public Color flashColor = new Color(1f, 0.25f, 0.2f);
        public float duration = 0.12f;
        [Tooltip("If empty, every renderer on this object and its children.")]
        public Renderer[] renderers;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        Health health;
        MaterialPropertyBlock block;
        float flashUntil = -1f;
        bool flashing;

        void Awake()
        {
            health = GetComponent<Health>();
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<Renderer>();
            block = new MaterialPropertyBlock();
            health.Damaged += OnDamaged;
        }

        void OnDestroy()
        {
            if (health != null) health.Damaged -= OnDamaged;
        }

        void OnDamaged(DamageInfo info)
        {
            flashUntil = Time.time + duration;
            if (flashing) return;
            flashing = true;
            block.Clear();
            block.SetColor(ColorId, flashColor);
            block.SetColor(BaseColorId, flashColor);
            foreach (var r in renderers)
                if (r != null) r.SetPropertyBlock(block);
        }

        void Update()
        {
            if (!flashing || Time.time < flashUntil) return;
            flashing = false;
            foreach (var r in renderers)
                if (r != null) r.SetPropertyBlock(null);
        }
    }
}
