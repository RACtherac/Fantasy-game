using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FantasyGame.CameraSystem;
using FantasyGame.Combat;
using FantasyGame.Core;

namespace FantasyGame.Player
{
    /// <summary>
    /// Melee combat for the player: a light-attack combo (left mouse), a heavy attack (right mouse),
    /// soft aim toward the locked or nearest enemy, input buffering, dodge-cancel during recovery,
    /// and hit reactions (knockback + stagger) when the player is struck.
    /// Animator triggers used when present: each attack's Anim Trigger, plus "Hit".
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Health))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Attacks")]
        public AttackData[] lightCombo =
        {
            new AttackData { name = "Light 1", damage = 18f, staminaCost = 12f, windup = 0.14f, active = 0.1f, recovery = 0.3f,  lunge = 0.6f, knockback = 0.4f, stagger = 0.3f, animTrigger = "Attack1" },
            new AttackData { name = "Light 2", damage = 20f, staminaCost = 12f, windup = 0.12f, active = 0.1f, recovery = 0.32f, lunge = 0.6f, knockback = 0.4f, stagger = 0.3f, animTrigger = "Attack2" },
            new AttackData { name = "Light 3", damage = 30f, staminaCost = 18f, windup = 0.2f,  active = 0.12f, recovery = 0.5f, lunge = 1.0f, knockback = 1.2f, stagger = 0.6f, arc = 160f, animTrigger = "Attack3" },
        };
        public AttackData heavyAttack = new AttackData
        {
            name = "Heavy", damage = 45f, staminaCost = 30f, windup = 0.45f, active = 0.14f, recovery = 0.6f,
            range = 2.6f, arc = 110f, lunge = 1.2f, knockback = 2f, stagger = 0.9f, animTrigger = "HeavyAttack",
        };
        [Tooltip("Seconds after an attack ends during which the next light attack continues the combo.")]
        public float comboResetTime = 0.6f;
        [Tooltip("A press this long before the current attack ends is remembered and used.")]
        public float inputBuffer = 0.35f;

        [Header("Aim")]
        [Tooltip("Without lock-on, attacks turn toward the best enemy within this range...")]
        public float autoAimRange = 4.5f;
        [Tooltip("...and within this angle of where you're pushing the stick / facing.")]
        public float autoAimAngle = 80f;

        [Header("Hits")]
        [Tooltip("Height of the swing above the player's feet.")]
        public float hitHeight = 1f;
        public LayerMask hitMask = ~0;

        [Header("Feel")]
        [Tooltip("Freeze-frame length when a hit lands (seconds, real time). 0 = off.")]
        public float hitStop = 0.06f;
        public float hitShake = 0.15f;
        public float hurtShake = 0.3f;

        [Header("Getting hit")]
        [Tooltip("Heavy attacks can't be interrupted once their swing starts.")]
        public bool heavyHyperArmor = true;

        public bool IsAttacking => attackRoutine != null;
        public bool IsStaggered => staggerRoutine != null;
        public AttackData CurrentAttack { get; private set; }

        PlayerController controller;
        Health health;
        LockOnTargeter lockOn;
        Stamina stamina;
        ThirdPersonCamera cameraRig;
        AnimatorParams anim;

        Coroutine attackRoutine, staggerRoutine, hitStopRoutine;
        bool inActiveFrames;
        int comboIndex;
        float lastAttackEnd = -10f;
        float bufferedLightTime = -10f, bufferedHeavyTime = -10f;
        readonly HashSet<Health> hitThisSwing = new HashSet<Health>();
        readonly object attackLock = new object();
        readonly object staggerLock = new object();

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<Health>();
            lockOn = GetComponent<LockOnTargeter>();
            stamina = GetComponent<Stamina>();
            anim = new AnimatorParams(GetComponentInChildren<Animator>());

            controller.DodgeStarted += CancelAttack;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        void Start()
        {
            cameraRig = FindFirstObjectByType<ThirdPersonCamera>();
        }

        void OnDisable()
        {
            CancelAttack();
            EndStagger();
            if (hitStopRoutine != null) { StopCoroutine(hitStopRoutine); hitStopRoutine = null; Time.timeScale = 1f; }
        }

        void Update()
        {
            if (health.IsDead) return;

            if (GameInput.LightAttack.WasPressedThisFrame()) bufferedLightTime = Time.time;
            if (GameInput.HeavyAttack.WasPressedThisFrame()) bufferedHeavyTime = Time.time;

            if (IsAttacking || IsStaggered || controller.IsDodging) return;
            if (controller.MovementLocked) return; // e.g. another system froze the player

            bool wantLight = Time.time - bufferedLightTime <= inputBuffer;
            bool wantHeavy = Time.time - bufferedHeavyTime <= inputBuffer;
            if (!wantLight && !wantHeavy) return;

            if (Time.time - lastAttackEnd > comboResetTime) comboIndex = 0;

            if (wantHeavy && (!wantLight || bufferedHeavyTime > bufferedLightTime))
            {
                if (TrySpendStamina(heavyAttack))
                {
                    comboIndex = 0;
                    StartAttack(heavyAttack);
                }
            }
            else if (lightCombo != null && lightCombo.Length > 0)
            {
                var attack = lightCombo[comboIndex % lightCombo.Length];
                if (TrySpendStamina(attack))
                {
                    StartAttack(attack);
                    comboIndex = (comboIndex + 1) % lightCombo.Length;
                }
            }
            bufferedLightTime = bufferedHeavyTime = -10f; // a press with no stamina is dropped, not saved for later
        }

        bool TrySpendStamina(AttackData attack) => stamina == null || stamina.TrySpend(attack.staminaCost);

        void StartAttack(AttackData attack)
        {
            CurrentAttack = attack;
            attackRoutine = StartCoroutine(AttackRoutine(attack));
        }

        IEnumerator AttackRoutine(AttackData attack)
        {
            controller.AddMovementLock(attackLock);
            controller.DodgeCancelAllowed = false;
            hitThisSwing.Clear();

            Vector3 aim = AimDirection();
            controller.SnapFace(aim);
            anim.SetTrigger(attack.animTrigger);
            if (attack.lunge > 0f) controller.ForcedMove(aim, attack.lunge, Mathf.Max(0.05f, attack.windup + attack.active * 0.5f));

            // Wind-up
            yield return Wait(attack.windup);

            // Active: check every frame so fast-moving enemies still get caught.
            inActiveFrames = true;
            float end = Time.time + attack.active;
            do
            {
                int hits = MeleeAttack.Resolve(transform, health.team, attack, hitHeight, hitMask, hitThisSwing);
                if (hits > 0) OnHitLanded();
                yield return null;
            } while (Time.time < end);
            inActiveFrames = false;

            // Recovery: a dodge may cancel, and a buffered attack chains as soon as it ends.
            controller.DodgeCancelAllowed = true;
            yield return Wait(attack.recovery);

            FinishAttack();
        }

        static IEnumerator Wait(float seconds)
        {
            if (seconds > 0f) yield return new WaitForSeconds(seconds);
        }

        void FinishAttack()
        {
            attackRoutine = null;
            inActiveFrames = false;
            CurrentAttack = null;
            lastAttackEnd = Time.time;
            controller.DodgeCancelAllowed = false;
            controller.RemoveMovementLock(attackLock);
        }

        /// <summary>Stops the current attack at once (dodge, getting hit, death).</summary>
        public void CancelAttack()
        {
            if (attackRoutine == null) return;
            StopCoroutine(attackRoutine);
            FinishAttack();
            comboIndex = 0;
        }

        Vector3 AimDirection()
        {
            Vector3 input = controller.MoveInput;
            Vector3 preferred = input.sqrMagnitude > 0.01f ? input : transform.forward;

            var target = lockOn != null ? lockOn.Current : null;
            if (target == null) target = FindAutoAimTarget(preferred);
            if (target != null)
            {
                Vector3 to = target.transform.position - transform.position;
                to.y = 0f;
                if (to.sqrMagnitude > 0.0001f) return to.normalized;
            }
            return preferred;
        }

        LockOnTarget FindAutoAimTarget(Vector3 direction)
        {
            LockOnTarget best = null;
            float bestScore = float.MaxValue;
            foreach (var t in LockOnTarget.All)
            {
                if (!t.IsValid || t.transform.IsChildOf(transform)) continue;
                if (t.Health != null && !t.Health.CanBeHitBy(health.team)) continue;
                Vector3 to = t.transform.position - transform.position;
                to.y = 0f;
                float distance = to.magnitude;
                if (distance > autoAimRange) continue;
                float angle = distance > 0.01f ? Vector3.Angle(direction, to) : 0f;
                if (angle > autoAimAngle) continue;
                float score = distance + angle * 0.05f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = t;
                }
            }
            return best;
        }

        // ---------- Feedback ----------

        void OnHitLanded()
        {
            if (cameraRig != null && hitShake > 0f) cameraRig.Shake(hitShake, 0.15f);
            if (hitStop > 0f && hitStopRoutine == null && Time.timeScale > 0f) hitStopRoutine = StartCoroutine(HitStopRoutine());
        }

        IEnumerator HitStopRoutine()
        {
            float previous = Time.timeScale;
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(hitStop);
            if (!GamePause.IsPaused) Time.timeScale = previous; // paused during the freeze: leave time stopped
            hitStopRoutine = null;
        }

        // ---------- Getting hit ----------

        void OnDamaged(DamageInfo info)
        {
            if (cameraRig != null && hurtShake > 0f) cameraRig.Shake(hurtShake, 0.25f);
            if (health.IsDead) return;

            bool armored = heavyHyperArmor && CurrentAttack == heavyAttack && inActiveFrames;
            if (armored || info.stagger <= 0f) return;

            CancelAttack();
            controller.StopForcedMove();
            if (info.knockback > 0f) controller.ForcedMove(info.direction, info.knockback, 0.2f);
            anim.SetTrigger("Hit");

            EndStagger();
            staggerRoutine = StartCoroutine(StaggerRoutine(info.stagger));
        }

        IEnumerator StaggerRoutine(float duration)
        {
            controller.AddMovementLock(staggerLock);
            yield return new WaitForSeconds(duration);
            staggerRoutine = null;
            controller.RemoveMovementLock(staggerLock);
        }

        void EndStagger()
        {
            if (staggerRoutine != null) StopCoroutine(staggerRoutine);
            staggerRoutine = null;
            controller.RemoveMovementLock(staggerLock);
        }

        void OnDied()
        {
            CancelAttack();
            EndStagger();
        }
    }
}
