using System;
using UnityEngine;
using FantasyGame.Combat;

namespace FantasyGame.Player
{
    /// <summary>
    /// Stamina for the player. Attacks and dodges cost a chunk, sprinting drains it over time,
    /// and it refills after a short pause once you stop using it.
    ///
    /// Put it on the player next to PlayerController and PlayerCombat; they find it themselves.
    /// Without this component, attacking and dodging are free.
    /// </summary>
    public class Stamina : MonoBehaviour
    {
        public float maxStamina = 100f;

        [Header("Regeneration")]
        [Tooltip("Stamina per second while refilling.")]
        public float regenRate = 35f;
        [Tooltip("Seconds after spending stamina before it starts to refill.")]
        public float regenDelay = 0.8f;
        [Tooltip("Longer pause when it was emptied completely.")]
        public float emptyRegenDelay = 1.5f;

        [Header("Rules")]
        [Tooltip("On: an action is allowed while you have any stamina left, and takes you down to 0 " +
                 "(forgiving, like most action games). Off: you need the full cost.")]
        public bool allowOverdraw = true;
        [Tooltip("After running out, sprinting stays off until stamina is back up to this much.")]
        public float sprintResumeAmount = 25f;

        public float Current { get; private set; }
        public float Normalized => maxStamina > 0f ? Current / maxStamina : 0f;
        public bool IsFull => Current >= maxStamina;
        /// <summary>True after running dry, until stamina is back to <see cref="sprintResumeAmount"/>.</summary>
        public bool Exhausted { get; private set; }

        /// <summary>Raised when something tried to spend stamina and there wasn't enough (UI can flash the bar).</summary>
        public event Action Failed;
        public event Action Changed;

        float regenAt;

        void Awake()
        {
            Current = maxStamina;
            var health = GetComponent<Health>();
            if (health != null) health.Revived += Refill;
        }

        void Update()
        {
            if (Exhausted && Current >= Mathf.Min(sprintResumeAmount, maxStamina)) Exhausted = false;
            if (Current >= maxStamina || Time.time < regenAt) return;
            Set(Current + regenRate * Time.deltaTime);
        }

        /// <summary>True if an action costing <paramref name="cost"/> may happen now.</summary>
        public bool CanSpend(float cost)
        {
            if (cost <= 0f) return true;
            return allowOverdraw ? Current > 0.01f : Current >= cost;
        }

        /// <summary>Spends stamina for an action. Returns false (and raises <see cref="Failed"/>) if there isn't enough.</summary>
        public bool TrySpend(float cost)
        {
            if (cost <= 0f) return true;
            if (!CanSpend(cost))
            {
                Failed?.Invoke();
                return false;
            }
            Drain(cost);
            return true;
        }

        /// <summary>Takes stamina without checking (sprinting). Pauses regeneration.</summary>
        public void Drain(float amount)
        {
            if (amount <= 0f) return;
            Set(Current - amount);
            bool empty = Current <= 0.01f;
            if (empty) Exhausted = true;
            regenAt = Time.time + (empty ? emptyRegenDelay : regenDelay);
        }

        public void Refill()
        {
            Exhausted = false;
            regenAt = 0f;
            Set(maxStamina);
        }

        void Set(float value)
        {
            value = Mathf.Clamp(value, 0f, maxStamina);
            if (Mathf.Approximately(value, Current)) return;
            Current = value;
            Changed?.Invoke();
        }
    }
}
