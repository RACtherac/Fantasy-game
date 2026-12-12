using UnityEngine;
using FantasyGame.Combat;
using FantasyGame.Core;

namespace FantasyGame.Interaction
{
    /// <summary>
    /// Goes on the player. Finds the best interactable within reach (preferring things in front)
    /// and uses it when Interact (E) is pressed. The HUD shows its prompt.
    /// Interactables need a collider (a trigger collider is fine).
    /// </summary>
    public class Interactor : MonoBehaviour
    {
        public float radius = 2.2f;
        public LayerMask mask = ~0;

        public IInteractable Current { get; private set; }

        readonly Collider[] buffer = new Collider[32];
        Health health;

        void Awake()
        {
            health = GetComponent<Health>();
        }

        void Update()
        {
            bool canAct = !UIState.IsBlocking && (health == null || !health.IsDead);
            Current = canAct ? FindBest() : null;
            if (Current != null && GameInput.Interact.WasPressedThisFrame())
                Current.Interact(gameObject);
        }

        IInteractable FindBest()
        {
            Vector3 origin = transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(origin, radius, buffer, mask, QueryTriggerInteraction.Collide);

            IInteractable best = null;
            float bestScore = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = buffer[i].GetComponentInParent<IInteractable>();
                if (candidate == null || !candidate.CanInteract(gameObject)) continue;
                if (candidate.transform.IsChildOf(transform)) continue;

                Vector3 to = candidate.transform.position - transform.position;
                to.y = 0f;
                float angle = to.sqrMagnitude > 0.0001f ? Vector3.Angle(transform.forward, to) : 0f;
                float score = to.magnitude + angle * 0.02f; // prefer things in front
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }
            return best;
        }
    }
}
