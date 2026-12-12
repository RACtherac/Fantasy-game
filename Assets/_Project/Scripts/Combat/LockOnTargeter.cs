using UnityEngine;
using FantasyGame.Core;

namespace FantasyGame.Combat
{
    /// <summary>
    /// Player-side lock-on. Press Lock On to grab the enemy nearest the middle of the screen, press again to let go.
    /// While locked, flick the mouse (or right stick) left/right to switch to the next enemy on that side.
    /// The lock drops when the target dies, gets too far away, or stays out of sight for a moment.
    /// </summary>
    public class LockOnTargeter : MonoBehaviour
    {
        [Header("Acquire")]
        public float acquireDistance = 20f;
        [Tooltip("How far from the screen centre (0 = centre, 1 = edge) a target may be to be picked.")]
        [Range(0.1f, 1.5f)] public float acquireScreenRadius = 0.9f;

        [Header("Keep")]
        public float breakDistance = 28f;
        [Tooltip("Seconds the target may be hidden behind walls before the lock drops.")]
        public float lostSightGrace = 1.5f;
        public float eyeHeight = 1.6f;
        public LayerMask sightBlockers = ~0;

        [Header("Switch")]
        [Tooltip("Mouse movement (pixels) in one flick needed to switch target.")]
        public float mouseSwitchThreshold = 60f;
        [Range(0.3f, 1f)] public float stickSwitchThreshold = 0.8f;
        public float switchCooldown = 0.3f;

        public LockOnTarget Current { get; private set; }

        float lostSightTime;
        float mouseAccum;
        float lastSwitchTime = -10f;
        bool stickReset = true;

        void Update()
        {
            if (Current != null && ShouldBreak()) Release();

            if (GameInput.LockOn.WasPressedThisFrame())
            {
                if (Current != null) Release();
                else Current = Acquire();
            }

            if (Current != null) HandleSwitching();
        }

        public void Release()
        {
            Current = null;
            lostSightTime = 0f;
            mouseAccum = 0f;
        }

        bool ShouldBreak()
        {
            if (!Current.IsValid) return true;
            if ((Current.transform.position - transform.position).sqrMagnitude > breakDistance * breakDistance) return true;

            if (HasLineOfSight(Current)) lostSightTime = 0f;
            else lostSightTime += Time.deltaTime;
            return lostSightTime > lostSightGrace;
        }

        void HandleSwitching()
        {
            // Mouse: accumulate horizontal movement; a quick flick past the threshold switches.
            float mouseX = GameInput.LookMouse.ReadValue<Vector2>().x;
            mouseAccum = Mathf.MoveTowards(mouseAccum, 0f, mouseSwitchThreshold * 4f * Time.deltaTime); // decay slow drift
            mouseAccum += mouseX;

            // Stick: push past the threshold, then must return near centre before the next switch.
            float stickX = GameInput.LookStick.ReadValue<Vector2>().x;
            if (Mathf.Abs(stickX) < 0.3f) stickReset = true;

            int direction = 0;
            if (Mathf.Abs(mouseAccum) >= mouseSwitchThreshold) direction = (int)Mathf.Sign(mouseAccum);
            else if (stickReset && Mathf.Abs(stickX) >= stickSwitchThreshold) direction = (int)Mathf.Sign(stickX);

            if (direction == 0 || Time.time - lastSwitchTime < switchCooldown) return;

            mouseAccum = 0f;
            stickReset = false;
            lastSwitchTime = Time.time;

            var next = FindNeighbour(direction);
            if (next != null)
            {
                Current = next;
                lostSightTime = 0f;
            }
        }

        LockOnTarget Acquire()
        {
            var cam = Camera.main;
            LockOnTarget best = null;
            float bestScore = float.MaxValue;

            foreach (var target in LockOnTarget.All)
            {
                if (!IsCandidate(target)) continue;

                float score;
                if (cam != null)
                {
                    Vector3 vp = cam.WorldToViewportPoint(target.AimPoint);
                    if (vp.z <= 0f) continue; // behind the camera
                    Vector2 fromCentre = new Vector2(vp.x - 0.5f, vp.y - 0.5f) * 2f;
                    float offCentre = fromCentre.magnitude;
                    if (offCentre > acquireScreenRadius) continue;
                    score = offCentre * 10f + vp.z * 0.15f; // mostly "closest to crosshair", a bit "closest to me"
                }
                else
                {
                    score = Vector3.Distance(transform.position, target.transform.position);
                }

                if (score < bestScore)
                {
                    bestScore = score;
                    best = target;
                }
            }

            lostSightTime = 0f;
            mouseAccum = 0f;
            return best;
        }

        /// <summary>Nearest valid target to the left (-1) or right (+1) of the current one, on screen.</summary>
        LockOnTarget FindNeighbour(int direction)
        {
            var cam = Camera.main;
            if (cam == null || Current == null) return null;

            Vector3 currentVp = cam.WorldToViewportPoint(Current.AimPoint);
            LockOnTarget best = null;
            float bestScore = float.MaxValue;

            foreach (var target in LockOnTarget.All)
            {
                if (target == Current || !IsCandidate(target)) continue;

                Vector3 vp = cam.WorldToViewportPoint(target.AimPoint);
                if (vp.z <= 0f) continue;

                float dx = (vp.x - currentVp.x) * direction;
                if (dx <= 0.01f) continue; // wrong side

                float score = dx + Mathf.Abs(vp.y - currentVp.y) * 0.5f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = target;
                }
            }
            return best;
        }

        bool IsCandidate(LockOnTarget target)
        {
            if (target == null || !target.IsValid) return false;
            if (target.transform.IsChildOf(transform)) return false;
            if ((target.transform.position - transform.position).sqrMagnitude > acquireDistance * acquireDistance) return false;
            return HasLineOfSight(target);
        }

        static readonly RaycastHit[] sightHits = new RaycastHit[16];

        bool HasLineOfSight(LockOnTarget target)
        {
            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 to = target.AimPoint - eye;
            float distance = to.magnitude;
            if (distance < 0.01f) return true;

            int count = Physics.RaycastNonAlloc(eye, to / distance, sightHits, distance, sightBlockers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = sightHits[i].collider.transform;
                if (hit.IsChildOf(transform) || hit.IsChildOf(target.transform)) continue;
                return false;
            }
            return true;
        }
    }
}
