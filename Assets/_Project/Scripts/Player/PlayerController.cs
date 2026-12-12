using UnityEngine;
using FantasyGame.CameraSystem;
using FantasyGame.Combat;
using FantasyGame.Core;

namespace FantasyGame.Player
{
    /// <summary>
    /// Camera-relative third-person movement: run, sprint, jump, gravity.
    /// Normally the player turns to face where they walk; while locked on they face the target and strafe.
    /// If a child has an Animator, it gets "Speed" (float), "Grounded" (bool) and "Jump" (trigger) when those parameters exist.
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

        [Header("References")]
        [Tooltip("If empty, the ThirdPersonCamera in the scene is used.")]
        public ThirdPersonCamera cameraRig;

        public bool IsGrounded => cc.isGrounded;
        public bool IsSprinting { get; private set; }
        public Vector3 PlanarVelocity => planarVelocity;

        CharacterController cc;
        LockOnTargeter lockOn;
        Health health;
        Animator animator;
        bool hasSpeed, hasGrounded, hasJump;

        Vector3 planarVelocity;
        float verticalVelocity;

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        static readonly int GroundedHash = Animator.StringToHash("Grounded");
        static readonly int JumpHash = Animator.StringToHash("Jump");

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            lockOn = GetComponent<LockOnTargeter>();
            health = GetComponent<Health>();
            animator = GetComponentInChildren<Animator>();
            if (animator != null)
            {
                foreach (var p in animator.parameters)
                {
                    if (p.nameHash == SpeedHash && p.type == AnimatorControllerParameterType.Float) hasSpeed = true;
                    if (p.nameHash == GroundedHash && p.type == AnimatorControllerParameterType.Bool) hasGrounded = true;
                    if (p.nameHash == JumpHash && p.type == AnimatorControllerParameterType.Trigger) hasJump = true;
                }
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
            Vector3 move = alive ? ReadMoveInput() : Vector3.zero;

            // --- Horizontal ---
            IsSprinting = alive && GameInput.Sprint.IsPressed() && move.sqrMagnitude > 0.1f;
            float speed = IsSprinting ? sprintSpeed : runSpeed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, move * speed, acceleration * dt);

            // --- Facing ---
            var target = lockOn != null ? lockOn.Current : null;
            if (alive && target != null && !IsSprinting)
                RotateTowards(target.transform.position - transform.position, dt); // strafe around the target
            else if (planarVelocity.sqrMagnitude > 0.05f)
                RotateTowards(planarVelocity, dt);

            // --- Vertical ---
            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f; // keep snapped to slopes
            if (alive && cc.isGrounded && GameInput.Jump.WasPressedThisFrame())
            {
                verticalVelocity = Mathf.Sqrt(-2f * gravity * jumpHeight);
                if (hasJump) animator.SetTrigger(JumpHash);
            }
            verticalVelocity += gravity * dt;

            Vector3 motion = planarVelocity * dt;
            motion.y = verticalVelocity * dt;
            cc.Move(motion);

            if (hasSpeed) animator.SetFloat(SpeedHash, planarVelocity.magnitude);
            if (hasGrounded) animator.SetBool(GroundedHash, cc.isGrounded);
        }

        /// <summary>World-space, camera-relative move direction (length 0..1).</summary>
        Vector3 ReadMoveInput()
        {
            Vector2 raw = GameInput.Move.ReadValue<Vector2>(); // zero while a window is open
            Vector3 forward = cameraRig != null ? cameraRig.PlanarForward : Vector3.forward;
            Vector3 right = cameraRig != null ? cameraRig.PlanarRight : Vector3.right;
            return Vector3.ClampMagnitude(forward * raw.y + right * raw.x, 1f);
        }

        /// <summary>Turns the player instantly, e.g. to face an NPC when a conversation starts.</summary>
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
    }
}
