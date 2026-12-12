using System;
using System.Collections.Generic;
using UnityEngine;

namespace FantasyGame.Combat
{
    /// <summary>One melee attack's numbers. Shared by the player and enemies; edit them in the Inspector.</summary>
    [Serializable]
    public class AttackData
    {
        public string name = "Attack";
        public float damage = 20f;
        [Tooltip("Stamina spent to start the attack (player only; enemies attack for free).")]
        public float staminaCost = 15f;

        [Header("Timing (seconds)")]
        [Tooltip("Wind-up before the hit can land.")]
        public float windup = 0.15f;
        [Tooltip("How long the hit can land.")]
        public float active = 0.12f;
        [Tooltip("Recovery after the hit. The next combo attack can be queued during it.")]
        public float recovery = 0.35f;

        [Header("Reach")]
        [Tooltip("Metres in front of the attacker.")]
        public float range = 2.2f;
        [Tooltip("Width of the swing in degrees (360 = all around).")]
        [Range(10f, 360f)] public float arc = 120f;
        [Tooltip("Metres the attacker steps forward during the wind-up.")]
        public float lunge = 0.6f;

        [Header("Impact")]
        [Tooltip("Metres the target is pushed back.")]
        public float knockback = 0.6f;
        [Tooltip("Seconds the target is interrupted. 0 = no stagger.")]
        public float stagger = 0.35f;

        [Header("Animation")]
        [Tooltip("Animator trigger fired when the attack starts (skipped if the Animator doesn't have it).")]
        public string animTrigger = "Attack";

        public float TotalTime => windup + active + recovery;
    }

    /// <summary>Hit detection for melee swings: everything with Health inside a cone in front of the attacker.</summary>
    public static class MeleeAttack
    {
        static readonly Collider[] buffer = new Collider[64];

        /// <summary>
        /// Damages every valid target in the swing that isn't in <paramref name="alreadyHit"/> (and adds them to it).
        /// Returns how many targets were hit this call.
        /// </summary>
        public static int Resolve(Transform attacker, Team team, AttackData attack, float hitHeight, LayerMask mask, HashSet<Health> alreadyHit)
        {
            Vector3 origin = attacker.position + Vector3.up * hitHeight;
            Vector3 forward = attacker.forward;
            forward.y = 0f;
            forward.Normalize();

            int count = Physics.OverlapSphereNonAlloc(origin, attack.range, buffer, mask, QueryTriggerInteraction.Ignore);
            int hits = 0;
            for (int i = 0; i < count; i++)
            {
                var health = buffer[i].GetComponentInParent<Health>();
                if (health == null || alreadyHit.Contains(health)) continue;
                if (health.transform.IsChildOf(attacker) || attacker.IsChildOf(health.transform)) continue;
                if (!health.CanBeHitBy(team)) continue;

                var col = buffer[i];
                bool exact = col is BoxCollider || col is SphereCollider || col is CapsuleCollider || (col is MeshCollider mc && mc.convex);
                Vector3 closest = exact ? col.ClosestPoint(origin) : col.bounds.ClosestPoint(origin);
                Vector3 to = closest - origin;
                to.y = 0f;
                if (to.sqrMagnitude > 0.0001f && Vector3.Angle(forward, to) > attack.arc * 0.5f) continue;

                Vector3 push = health.transform.position - attacker.position;
                push.y = 0f;
                push = push.sqrMagnitude > 0.0001f ? push.normalized : forward;

                alreadyHit.Add(health);
                bool landed = health.TakeDamage(new DamageInfo
                {
                    amount = attack.damage,
                    source = attacker.gameObject,
                    sourceTeam = team,
                    direction = push,
                    point = closest,
                    knockback = attack.knockback,
                    stagger = attack.stagger,
                });
                if (landed) hits++;
            }
            return hits;
        }
    }
}
