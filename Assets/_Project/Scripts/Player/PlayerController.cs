using System;
using System.Collections.Generic;
using UnityEngine;
using FantasyGame.CameraSystem;
using FantasyGame.Combat;
using FantasyGame.Core;

namespace FantasyGame.Player
{
    /// <summary>
    /// Camera-relative third-person movement: run, sprint, jump, gravity and a dodge roll with i-frames.
    /// Normally the player turns to face where they walk; while locked on they face the target and strafe.
    /// Other scripts (combat) can freeze movement with <see cref="AddMovementLock"/> and push the player
    /// with <see cref="ForcedMove"/> (attack lunges, knockback).
    /// Animator parameters used when present: Speed (float), Grounded (bool), Jump, Dodge, Die (triggers).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float runSpeed = 4.5f;
        public float sprintSpeed = 7f;
        public float acceleration = 30f;
        public float turnSpeed = 720f;

        [Header("Jump & Gravity")]
        public float jumpHeight = 1.2f;
        public float gravity = -22f;

        [Header("Dodge")]
        public float dodgeDistance = 4f;
        public float dodgeDuration = 0.4f;
        public float dodgeCooldown = 0.15f;
        [Tooltip("Seconds after the dodge starts during which hits are ignored.")]
        public Vector2 dodgeInvulnerability = new Vector2(0.02f, 0.3f);

        [Header("Stamina (used when the player has a Stamina component)")]
        public float dodgeStaminaCost = 20f;
        [Tooltip("Stamina per second while sprinting.")]
        public float sprintStaminaPerSecond = 12f;

        [Header("References")]
        [Tooltip("If empty, the ThirdPersonCamera in the scene is used.")]
        public ThirdPersonCamera cameraRig;

        public bool IsGrounded => cc.isGrounded;
        public bool IsSprinting { get; private set; }
        public bool IsDodging { get; private set; }
        public bool MovementLocked => movementLocks.Count > 0;
        /// <summary>Set by combat during attack recovery: lets a dodge interrupt the attack.</summary>
        public bool DodgeCancelAllowed { get; set; }
        public Vector3 PlanarVelocity => planarVelocity;
        /// <summary>Camera-relative move input (length 0..1).</summary>
        public Vector3 MoveInput { get; private set; }

        /// <summary>Raised when a dodge starts, before it moves. Combat cancels attacks here.</summary>
        public event Action DodgeStarted;

        CharacterController cc;
        LockOnTargeter lockOn;
        Stamina stamina;
        Health health;
        AnimatorParams anim;

        Vector3 planarVelocity;
        float verticalVelocity;
        float lastDodgeEnd = -10f;
        readonly HashSet<object> movementLocks = new HashSet<object>();

        // Forced move (dodge, lunge, knockback)
        bool forcedActive;
        Vector3 forcedDirection;
        float forcedDistance, forcedDuration, forcedTime, forcedDone;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            lockOn = GetComponent<LockOnTargeter>();
            health = GetComponent<Health>();
            stamina = GetComponent<Stamina>();
            anim = new AnimatorParams(GetComponentInChildren<Animator>());
            if (health != null)
            {
                if (health.team == Team.Neutral) health.team = Team.Player;
                health.Died += OnDied;
            }
        }

        void Start()
        {
            if (cameraRig == null) cameraRig = FindFirstObjectByType<ThirdPersonCamera>();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            bool alive = health == null || !health.IsDead;
            MoveInput = alive ? ReadMoveInput() : Vector3.zero;
            bool canMove = alive && !MovementLocked && !forcedActive;

            if (alive && cc.isGrounded && GameInput.Dodge.WasPressedThisFrame()) TryDodge();

            // --- Horizontal ---
            Vector3 motion;
            if (forcedActive)
            {
                motion = StepForcedMove(dt);
                planarVelocity = Vector3.zero;
                IsSprinting = false;
            }
            else
            {
                IsSprinting = canMove && GameInput.Sprint.IsPressed() && MoveInput.sqrMagnitude > 0.1f
                              && (stamina == null || !stamina.Exhausted);
                if (IsSprinting && stamina != null) stamina.Drain(sprintStaminaPerSecond * dt);
                float speed = IsSprinting ? sprintSpeed : runSpeed;
                Vector3 wanted = canMove ? MoveInput * speed : Vector3.zero;
                planarVelocity = Vector3.MoveTowards(planarVelocity, wanted, acceleration * dt);
                motion = planarVelocity * dt;

                // --- Facing ---
                var target = lockOn != null ? lockOn.Current : null;
                if (canMove && target != null && !IsSprinting)
                    RotateTowards(target.transform.position - transform.position, dt); // strafe around the target
                else if (canMove && planarVelocity.sqrMagnitude > 0.05f)
                    RotateTowards(planarVelocity, dt);
            }

            // --- Vertical ---
            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f; // keep snapped to slopes
            if (canMove && cc.isGrounded && GameInput.Jump.WasPressedThisFrame())
            {
                verticalVelocity = Mathf.Sqrt(-2f * gravity * jumpHeight);
                anim.SetTrigger("Jump");
            }
            verticalVelocity += gravity * dt;
            motion.y = verticalVelocity * dt;

            cc.Move(motion);

            anim.SetFloat("Speed", planarVelocity.magnitude);
            anim.SetBool("Grounded", cc.isGrounded);
        }

        Vector3 ReadMoveInput()
        {
            Vector2 raw = GameInput.Move.ReadValue<Vector2>(); // zero while a window is open
            Vector3 forward = cameraRig != null ? cameraRig.PlanarForward : Vector3.forward;
            Vector3 right = cameraRig != null ? cameraRig.PlanarRight : Vector3.right;
            return Vector3.ClampMagnitude(forward * raw.y + right * raw.x, 1f);
        }

        // ---------- Dodge ----------

        bool TryDodge()
        {
            if (IsDodging || Time.time - lastDodgeEnd < dodgeCooldown) return false;
            if (MovementLocked && !DodgeCancelAllowed) return false;
            if (forcedActive && !DodgeCancelAllowed) return false; // mid-knockback
            if (stamina != null && !stamina.TrySpend(dodgeStaminaCost)) return false;

            DodgeStarted?.Invoke(); // combat drops its movement lock here
            DodgeCancelAllowed = false;

            Vector3 direction = MoveInput.sqrMagnitude > 0.01f ? MoveInput : -transform.forward; // no input = backstep
            bool lockedOn = lockOn != null && lockOn.Current != null;
            if (!lockedOn && MoveInput.sqrMagnitude > 0.01f) SnapFace(direction);

            IsDodging = true;
            ForcedMove(direction, dodgeDistance, dodgeDuration);
            anim.SetTrigger("Dodge");
            return true;
        }

        // ---------- Forced movement ----------

        /// <summary>Moves the player a set distance over time, ignoring input (dodges, lunges, knockback).</summary>
        public void ForcedMove(Vector3 direction, float distance, float duration)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) direction = transform.forward;
            forcedDirection = direction.normalized;
            forcedDistance = distance;
            forcedDuration = Mathf.Max(0.01f, duration);
            forcedTime = 0f;
            forcedDone = 0f;
            forcedActive = distance > 0f;
            if (!forcedActive) EndDodge();
        }

        Vector3 StepForcedMove(float dt)
        {
            forcedTime += dt;
            float t = Mathf.Clamp01(forcedTime / forcedDuration);
            float progress = 1f - (1f - t) * (1f - t); // ease out: fast start, soft stop
            float step = (progress - forcedDone) * forcedDistance;
            forcedDone = progress;

            if (IsDodging && health != null)
                health.Invulnerable = forcedTime >= dodgeInvulnerability.x && forcedTime <= dodgeInvulnerability.y;

            if (t >= 1f)
            {
                forcedActive = false;
                EndDodge();
            }
            return forcedDirection * step;
        }

        void EndDodge()
        {
            if (!IsDodging) return;
            IsDodging = false;
            lastDodgeEnd = Time.time;
            if (health != null) health.Invulnerable = false;
        }

        /// <summary>Stops any lunge/knockback/dodge immediately.</summary>
        public void StopForcedMove()
        {
            forcedActive = false;
            EndDodge();
        }

        // ---------- Locks ----------

        public void AddMovementLock(object owner) => movementLocks.Add(owner);
        public void RemoveMovementLock(object owner) => movementLocks.Remove(owner);

        // ---------- Facing ----------

        /// <summary>Turns the player instantly (attacks, talking to an NPC).</summary>
        public void SnapFace(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(direction);
        }

        void RotateTowards(Vector3 direction, float dt)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * dt);
        }

        void OnDied()
        {
            StopForcedMove();
            movementLocks.Clear();
            DodgeCancelAllowed = false;
            planarVelocity = Vector3.zero;
            anim.SetTrigger("Die");
        }

        /// <summary>Moves the player somewhere instantly (respawn, teleport).</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            StopForcedMove();
            planarVelocity = Vector3.zero;
            verticalVelocity = 0f;
            cc.enabled = false; // CharacterController overrides transform changes while enabled
            transform.SetPositionAndRotation(position, rotation);
            cc.enabled = true;
        }
    }
}
