using UnityEngine;
using FantasyGame.Combat;
using FantasyGame.Core;
using FantasyGame.Settings;

namespace FantasyGame.CameraSystem
{
    /// <summary>
    /// Third-person orbit camera. Mouse / right stick spins it freely around the player, scroll zooms,
    /// walls push it in, and while locked on it swings round to keep player and target in view.
    /// Put it on the Main Camera and drag the player into <see cref="target"/>.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        [Header("Target")]
        [Tooltip("The player. If empty, the object tagged \"Player\" is used.")]
        public Transform target;
        [Tooltip("Point the camera orbits, relative to the target's pivot (around the head).")]
        public Vector3 pivotOffset = new Vector3(0f, 1.6f, 0f);
        [Tooltip("If empty, taken from the target.")]
        public LockOnTargeter lockOn;

        [Header("Distance")]
        public float distance = 4.5f;
        public float minZoom = 1.5f;
        public float maxZoom = 9f;
        [Tooltip("Distance change per scroll-wheel notch.")]
        public float zoomStep = 0.8f;
        public float followSmoothTime = 0.05f;

        [Header("Look")]
        public float mouseSensitivity = 0.12f;
        public float stickSensitivity = 180f;
        public bool invertY;
        public float minPitch = -30f;
        public float maxPitch = 75f;

        [Header("Lock-on")]
        public float lockOnTurnSharpness = 8f;
        [Tooltip("Extra downward tilt while locked, so the player stays in frame.")]
        public float lockOnPitchOffset = 12f;

        [Header("Collision")]
        public float collisionRadius = 0.25f;
        public float minDistance = 0.5f;
        public LayerMask collisionMask = ~0;

        [Header("Shake")]
        [Tooltip("Multiplies every shake. 0 = no camera shake.")]
        public float shakeMultiplier = 1f;

        float yaw;
        float pitch = 15f;
        float currentDistance;
        Vector3 followPosition;
        Vector3 followVelocity;
        static readonly RaycastHit[] castHits = new RaycastHit[16];
        float shakeStrength, shakeDuration, shakeTime;

        public float Yaw => yaw;

        /// <summary>Camera forward flattened onto the ground; used for camera-relative movement.</summary>
        public Vector3 PlanarForward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        public Vector3 PlanarRight => Quaternion.Euler(0f, yaw, 0f) * Vector3.right;

        Camera cam;

        void Awake() => cam = GetComponent<Camera>();

        void Start()
        {
            if (target == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) target = player.transform;
            }
            if (lockOn == null && target != null) lockOn = target.GetComponentInParent<LockOnTargeter>();

            yaw = target != null ? target.eulerAngles.y : transform.eulerAngles.y;
            currentDistance = distance;
            if (target != null) followPosition = target.position + pivotOffset;
            UIState.Apply(); // lock the cursor at start
        }

        void LateUpdate()
        {
            if (target == null) return;
            float dt = Time.unscaledDeltaTime;

            // Values read as zero while gameplay input is off (inventory, dialogue).
            var settings = SettingsManager.Current; // player settings: sensitivity, invert Y, shake, field of view
            Vector2 mouse = GameInput.LookMouse.ReadValue<Vector2>() * (mouseSensitivity * settings.lookSensitivity);
            Vector2 stick = GameInput.LookStick.ReadValue<Vector2>() * (stickSensitivity * settings.lookSensitivity * dt);
            if (cam != null && !Mathf.Approximately(cam.fieldOfView, settings.fieldOfView)) cam.fieldOfView = settings.fieldOfView;

            var lockTarget = lockOn != null ? lockOn.Current : null;
            if (lockTarget != null)
            {
                // Mouse/stick are used for switching targets while locked; the camera turns on its own.
                Vector3 toTarget = lockTarget.AimPoint - (target.position + pivotOffset);
                if (toTarget.sqrMagnitude > 0.01f)
                {
                    Quaternion look = Quaternion.LookRotation(toTarget);
                    float targetPitch = Mathf.Clamp(NormalizeAngle(look.eulerAngles.x) + lockOnPitchOffset, minPitch, maxPitch);
                    float t = 1f - Mathf.Exp(-lockOnTurnSharpness * dt);
                    yaw = Mathf.LerpAngle(yaw, look.eulerAngles.y, t);
                    pitch = Mathf.Lerp(pitch, targetPitch, t);
                }
            }
            else
            {
                Vector2 look = mouse + stick;
                yaw += look.x;
                pitch += invertY != settings.invertY ? look.y : -look.y;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }
            yaw = Mathf.Repeat(yaw, 360f);

            float scroll = GameInput.Zoom.ReadValue<float>();
            if (Mathf.Abs(scroll) > 0.01f)
                distance = Mathf.Clamp(distance - Mathf.Sign(scroll) * zoomStep, minZoom, maxZoom); // sign only: scroll units differ per platform

            followPosition = Vector3.SmoothDamp(followPosition, target.position + pivotOffset, ref followVelocity, followSmoothTime, Mathf.Infinity, dt);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 back = rotation * Vector3.back;

            float wanted = distance;
            int hitCount = Physics.SphereCastNonAlloc(followPosition, collisionRadius, back, castHits, distance, collisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                var hit = castHits[i];
                if (hit.distance <= 0f) continue;
                if (hit.collider.transform.IsChildOf(target.root)) continue;
                if (hit.collider.GetComponentInParent<LockOnTarget>() != null) continue; // don't zoom in on enemies
                wanted = Mathf.Min(wanted, Mathf.Max(minDistance, hit.distance));
            }

            // Snap in quickly when blocked, ease back out when clear.
            currentDistance = wanted < currentDistance ? wanted : Mathf.Lerp(currentDistance, wanted, 1f - Mathf.Exp(-5f * dt));

            Vector3 shake = Vector3.zero;
            if (shakeTime > 0f)
            {
                shakeTime -= dt;
                float fade = shakeDuration > 0f ? Mathf.Clamp01(shakeTime / shakeDuration) : 0f;
                float s = shakeStrength * fade * shakeMultiplier * SettingsManager.Current.cameraShake * 0.4f; // metres of sway at strength 1 = 0.4
                float n = Time.unscaledTime * 40f;
                shake = rotation * new Vector3((Mathf.PerlinNoise(n, 0f) - 0.5f) * 2f * s, (Mathf.PerlinNoise(0f, n) - 0.5f) * 2f * s, 0f);
            }

            transform.SetPositionAndRotation(followPosition + back * currentDistance + shake, rotation);
        }

        /// <summary>Points the camera in a direction at once (e.g. behind the player after loading a save).</summary>
        public void SnapTo(float newYaw, float newPitch)
        {
            yaw = Mathf.Repeat(newYaw, 360f);
            pitch = Mathf.Clamp(newPitch, minPitch, maxPitch);
        }

        /// <summary>Shakes the camera. Strength ~0.1 (light hit) to 1 (huge impact); a stronger shake replaces a weaker one.</summary>
        public void Shake(float strength, float duration)
        {
            float remaining = shakeDuration > 0f ? shakeStrength * Mathf.Clamp01(shakeTime / shakeDuration) : 0f;
            if (strength < remaining) return;
            shakeStrength = strength;
            shakeDuration = Mathf.Max(0.01f, duration);
            shakeTime = shakeDuration;
        }

        static float NormalizeAngle(float angle) => angle > 180f ? angle - 360f : angle;
    }
}
