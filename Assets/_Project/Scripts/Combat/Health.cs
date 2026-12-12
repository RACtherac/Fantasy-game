using System;
using UnityEngine;

namespace FantasyGame.Combat
{
    public enum Team
    {
        /// <summary>Can be hurt by everyone (barrels, training dummies...).</summary>
        Neutral,
        Player,
        Enemy,
    }

    /// <summary>Everything about one hit.</summary>
    public struct DamageInfo
    {
        public float amount;
        public GameObject source;
        public Team sourceTeam;
        /// <summary>Direction the hit pushes (flat, normalised).</summary>
        public Vector3 direction;
        public Vector3 point;
        /// <summary>Metres the target is shoved back.</summary>
        public float knockback;
        /// <summary>Seconds the target is staggered (interrupted). 0 = no stagger.</summary>
        public float stagger;
    }

    /// <summary>
    /// Hit points for the player and enemies. Hits from the same team are ignored (enemies don't hurt each other).
    /// A dead target can no longer be locked on to.
    /// </summary>
    public class Health : MonoBehaviour
    {
        public float maxHealth = 100f;
        [Tooltip("Hits from the same team are ignored. Neutral can be hurt by anyone.")]
        public Team team = Team.Neutral;

        public float Current { get; private set; }
        public bool IsDead { get; private set; }
        /// <summary>While true, hits are ignored (dodge i-frames).</summary>
        public bool Invulnerable { get; set; }
        public float Normalized => maxHealth > 0f ? Current / maxHealth : 0f;

        /// <summary>Raised after damage is applied.</summary>
        public event Action<DamageInfo> Damaged;
        public event Action Died;
        public event Action Revived;

        void Awake()
        {
            Current = maxHealth;
        }

        public bool CanBeHitBy(Team attacker) => !IsDead && !Invulnerable && (team == Team.Neutral || team != attacker);

        /// <summary>Applies a hit. Returns true if it landed.</summary>
        public bool TakeDamage(DamageInfo info)
        {
            if (!CanBeHitBy(info.sourceTeam) || info.amount <= 0f) return false;

            Current = Mathf.Max(0f, Current - info.amount);
            Damaged?.Invoke(info);

            if (Current <= 0f)
            {
                IsDead = true;
                Invulnerable = false;
                Died?.Invoke();
            }
            return true;
        }

        /// <summary>Simple damage with no source (traps, falling, scripts).</summary>
        public bool TakeDamage(float amount) => TakeDamage(new DamageInfo { amount = amount, sourceTeam = Team.Neutral, direction = -transform.forward, point = transform.position });

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0f) return;
            Current = Mathf.Min(maxHealth, Current + amount);
        }


        /// <summary>Sets health directly (loading a save). Never kills: values at or below 0 are ignored.</summary>
        public void SetCurrent(float value)
        {
            if (IsDead || value <= 0f) return;
            Current = Mathf.Min(maxHealth, value);
        }
        /// <summary>Brings a dead character back with full health.</summary>
        public void Revive()
        {
            IsDead = false;
            Invulnerable = false;
            Current = maxHealth;
            Revived?.Invoke();
        }
    }
}
