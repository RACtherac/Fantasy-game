using System.Collections.Generic;
using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Saving;

namespace FantasyGame.Combat
{
    /// <summary>
    /// A melee enemy: wanders near its spawn, chases the player when it sees them, attacks in range,
    /// gets staggered and knocked back by hits, gives up if led too far from home, and dies.
    ///
    /// Setup: add this to an object with a collider-shaped body. It adds a CharacterController, Health and
    /// LockOnTarget for you. No NavMesh needed (it walks straight at the player).
    /// Animator parameters used when present: Speed (float), Attack trigger names, "Hit", "Die".
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(Health), typeof(LockOnTarget))]
    public class EnemyAI : MonoBehaviour
    {
        public enum State { Idle, Wander, Chase, Attack, Stagger, Return, Dead }

        [Tooltip("Kind of enemy, for quests (\"Kill 3 wolf\"). Several enemies can share one id.")]
        public string enemyId = "enemy";

        [Header("Saving")]
        [Tooltip("Once killed, it stays dead after saving and loading (and when you come back to the scene).")]
        public bool staysDead = true;
        [Tooltip("Leave empty: an id is made from the scene, name and start position.")]
        public string saveId;

        [Header("Senses")]
        public float detectionRange = 12f;
        [Tooltip("Stops chasing when the player gets this far away.")]
        public float loseRange = 20f;
        [Tooltip("Gives up and walks home when led this far from where it started.")]
        public float leashRange = 30f;
        public bool needsLineOfSight = true;
        public float eyeHeight = 1.5f;
        public LayerMask sightBlockers = ~0;

        [Header("Movement")]
        public float walkSpeed = 1.8f;
        public float chaseSpeed = 4f;
        public float turnSpeed = 540f;
        public float gravity = -22f;
        [Tooltip("Wanders within this distance of its spawn point. 0 = stands still.")]
        public float wanderRadius = 4f;
        public Vector2 wanderPause = new Vector2(2f, 5f);

        [Header("Attacks")]
        [Tooltip("Starts attacking when the player is this close.")]
        public float attackRange = 2f;
        [Tooltip("Picked at random each time.")]
        public AttackData[] attacks =
        {
            new AttackData { name = "Swipe", damage = 12f, windup = 0.55f, active = 0.15f, recovery = 0.6f, range = 2.2f, arc = 100f, lunge = 0.5f, knockback = 0.8f, stagger = 0.4f, animTrigger = "Attack" },
        };
        [Tooltip("Seconds between attacks (random in this range).")]
        public Vector2 attackCooldown = new Vector2(0.8f, 1.8f);
        [Tooltip("Keeps turning toward the player during this share of the wind-up (0..1), then commits.")]
        [Range(0f, 1f)] public float trackDuringWindup = 0.7f;
        public float hitHeight = 1f;
        public LayerMask hitMask = ~0;
        [Tooltip("Optional: shown during the wind-up as a warning (e.g. a red glow).")]
        public GameObject windupIndicator;

        [Header("Getting hit")]
        public bool canBeStaggered = true;
        [Tooltip("Can't be interrupted once the swing itself starts.")]
        public bool armorDuringSwing = true;
        [Range(0f, 1f)] public float knockbackResistance;

        [Header("Death")]
        [Tooltip("Seconds before the body is removed. 0 = never.")]
        public float corpseLifetime = 6f;
        [Tooltip("Optional: dropped on death (e.g. a Pickup prefab).")]
        public GameObject lootPrefab;
        [Range(0f, 1f)] public float lootChance = 1f;

        public State CurrentState { get; private set; }
        public AttackData CurrentAttack { get; private set; }

        CharacterController cc;
        Health health;
        AnimatorParams anim;
        Transform player;
        Health playerHealth;

        Vector3 home;
        Vector3 wanderTarget;
        float stateTime;
        float waitUntil;
        float staggerDuration;
        float nextAttackTime;
        float verticalVelocity;
        Vector3 planarVelocity;

        // Attack phases
        int attackPhase; // 0 windup, 1 active, 2 recovery
        readonly HashSet<Health> hitThisSwing = new HashSet<Health>();

        // Knockback / lunge
        Vector3 pushDirection;
        float pushDistance, pushDuration, pushTime, pushDone;

        // Fall-over when there's no death animation
        bool tipOver;
        Quaternion tipFrom, tipTo;
        string id;

        void Awake()
        {
            id = SaveId.For(this, saveId);
            if (staysDead && WorldState.IsRemoved(id)) // killed in this play-through already
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            cc = GetComponent<CharacterController>();
            health = GetComponent<Health>();
            anim = new AnimatorParams(GetComponentInChildren<Animator>());
            if (health.team == Team.Neutral) health.team = Team.Enemy;
            health.Damaged += OnDamaged;
            health.Died += OnDied;
            if (windupIndicator != null) windupIndicator.SetActive(false);
        }

        void Start()
        {
            home = transform.position;
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null)
            {
                player = p.transform;
                playerHealth = p.GetComponent<Health>();
            }
            Enter(wanderRadius > 0f ? State.Wander : State.Idle);
            waitUntil = Time.time + Random.Range(wanderPause.x, wanderPause.y);
            wanderTarget = home;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            stateTime += dt;

            if (CurrentState == State.Dead)
            {
                UpdateDead(dt);
                return;
            }

            Vector3 desired = Vector3.zero;
            switch (CurrentState)
            {
                case State.Idle:
                case State.Wander: desired = UpdateWander(); break;
                case State.Chase: desired = UpdateChase(dt); break;
                case State.Attack: UpdateAttack(dt); break;
                case State.Stagger: if (stateTime >= staggerDuration) Enter(State.Chase); break;
                case State.Return: desired = UpdateReturn(); break;
            }

            // Move
            planarVelocity = Vector3.MoveTowards(planarVelocity, desired, 25f * dt);
            Vector3 motion = planarVelocity * dt + StepPush(dt);
            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            verticalVelocity += gravity * dt;
            motion.y = verticalVelocity * dt;
            if (cc.enabled) cc.Move(motion);

            anim.SetFloat("Speed", planarVelocity.magnitude);
        }

        // ---------- States ----------

        void Enter(State state)
        {
            if (CurrentState == State.Attack && state != State.Attack) EndAttack();
            CurrentState = state;
            stateTime = 0f;
        }

        Vector3 UpdateWander()
        {
            if (CanSeePlayer(detectionRange))
            {
                Enter(State.Chase);
                return Vector3.zero;
            }
            if (wanderRadius <= 0f) return Vector3.zero;

            Vector3 to = Flat(wanderTarget - transform.position);
            if (to.magnitude < 0.4f)
            {
                if (Time.time < waitUntil) return Vector3.zero;
                Vector2 r = Random.insideUnitCircle * wanderRadius;
                wanderTarget = home + new Vector3(r.x, 0f, r.y);
                waitUntil = Time.time + Random.Range(wanderPause.x, wanderPause.y);
                return Vector3.zero;
            }
            Face(to, Time.deltaTime);
            return to.normalized * walkSpeed;
        }

        Vector3 UpdateChase(float dt)
        {
            if (!PlayerAlive() || DistanceToPlayer() > loseRange || Flat(transform.position - home).magnitude > leashRange)
            {
                Enter(State.Return);
                return Vector3.zero;
            }

            Vector3 to = Flat(player.position - transform.position);
            Face(to, dt);

            if (to.magnitude <= attackRange)
            {
                if (Time.time >= nextAttackTime && attacks != null && attacks.Length > 0) StartAttack();
                return Vector3.zero; // close enough: wait for the cooldown
            }
            return to.normalized * chaseSpeed;
        }

        Vector3 UpdateReturn()
        {
            if (PlayerAlive() && CanSeePlayer(detectionRange) && Flat(player.position - home).magnitude < leashRange * 0.8f)
            {
                Enter(State.Chase);
                return Vector3.zero;
            }

            Vector3 to = Flat(home - transform.position);
            if (to.magnitude < 0.5f)
            {
                health.Heal(health.maxHealth); // reset like most action games
                wanderTarget = home;
                Enter(wanderRadius > 0f ? State.Wander : State.Idle);
                return Vector3.zero;
            }
            Face(to, Time.deltaTime);
            return to.normalized * chaseSpeed;
        }

        // ---------- Attacking ----------

        void StartAttack()
        {
            CurrentAttack = attacks[Random.Range(0, attacks.Length)];
            Enter(State.Attack);
            attackPhase = 0;
            hitThisSwing.Clear();
            anim.SetTrigger(CurrentAttack.animTrigger);
            if (windupIndicator != null) windupIndicator.SetActive(true);
        }

        void UpdateAttack(float dt)
        {
            var a = CurrentAttack;
            switch (attackPhase)
            {
                case 0: // wind-up: track the player for a while, then commit
                    if (player != null && stateTime < a.windup * trackDuringWindup)
                        Face(Flat(player.position - transform.position), dt);
                    if (stateTime >= a.windup)
                    {
                        attackPhase = 1;
                        stateTime = 0f;
                        if (windupIndicator != null) windupIndicator.SetActive(false);
                        if (a.lunge > 0f) Push(transform.forward, a.lunge, Mathf.Max(0.05f, a.active));
                    }
                    break;

                case 1: // swing
                    MeleeAttack.Resolve(transform, health.team, a, hitHeight, hitMask, hitThisSwing);
                    if (stateTime >= a.active)
                    {
                        attackPhase = 2;
                        stateTime = 0f;
                    }
                    break;

                case 2: // recovery
                    if (stateTime >= a.recovery)
                    {
                        EndAttack();
                        Enter(State.Chase);
                    }
                    break;
            }
        }

        void EndAttack()
        {
            if (windupIndicator != null) windupIndicator.SetActive(false);
            CurrentAttack = null;
            nextAttackTime = Time.time + Random.Range(attackCooldown.x, attackCooldown.y);
        }

        // ---------- Getting hit ----------

        void OnDamaged(DamageInfo info)
        {
            if (CurrentState == State.Dead) return;

            // Hit from out of nowhere: turn and fight.
            if (CurrentState == State.Idle || CurrentState == State.Wander || CurrentState == State.Return)
                Enter(State.Chase);

            bool armored = armorDuringSwing && CurrentState == State.Attack && attackPhase == 1;
            if (armored) return;

            float push = info.knockback * (1f - knockbackResistance);
            if (push > 0f) Push(info.direction, push, 0.2f);

            if (canBeStaggered && info.stagger > 0f && !health.IsDead)
            {
                Enter(State.Stagger);
                staggerDuration = info.stagger;
                anim.SetTrigger("Hit");
            }
        }

        void OnDied()
        {
            Enter(State.Dead);
            GameEvents.RaiseEnemyKilled(enemyId);
            if (staysDead) WorldState.MarkRemoved(id);
            planarVelocity = Vector3.zero;
            if (windupIndicator != null) windupIndicator.SetActive(false);

            if (anim.Has("Die")) anim.SetTrigger("Die");
            else
            {
                tipOver = true; // no death animation: fall over
                tipFrom = transform.rotation;
                tipTo = Quaternion.LookRotation(Vector3.up, -transform.forward); // onto its back
            }

            if (lootPrefab != null && Random.value <= lootChance)
                Instantiate(lootPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);

            if (corpseLifetime > 0f) Destroy(gameObject, corpseLifetime);
        }

        void UpdateDead(float dt)
        {
            if (tipOver && stateTime <= 0.5f)
                transform.rotation = Quaternion.Slerp(tipFrom, tipTo, Mathf.SmoothStep(0f, 1f, stateTime / 0.5f));

            Vector3 motion = StepPush(dt);
            if (cc.enabled && motion.sqrMagnitude > 0f) cc.Move(motion);
            if (stateTime > 0.5f && cc.enabled) cc.enabled = false; // stop blocking the player
        }

        // ---------- Helpers ----------

        void Push(Vector3 direction, float distance, float duration)
        {
            direction = Flat(direction);
            if (direction.sqrMagnitude < 0.0001f) return;
            pushDirection = direction.normalized;
            pushDistance = distance;
            pushDuration = Mathf.Max(0.01f, duration);
            pushTime = 0f;
            pushDone = 0f;
        }

        Vector3 StepPush(float dt)
        {
            if (pushDistance <= 0f) return Vector3.zero;
            pushTime += dt;
            float t = Mathf.Clamp01(pushTime / pushDuration);
            float progress = 1f - (1f - t) * (1f - t);
            float step = (progress - pushDone) * pushDistance;
            pushDone = progress;
            if (t >= 1f) pushDistance = 0f;
            return pushDirection * step;
        }

        void Face(Vector3 direction, float dt)
        {
            direction = Flat(direction);
            if (direction.sqrMagnitude < 0.0001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * dt);
        }

        bool PlayerAlive() => player != null && (playerHealth == null || !playerHealth.IsDead);

        float DistanceToPlayer() => player != null ? Flat(player.position - transform.position).magnitude : float.MaxValue;

        static readonly RaycastHit[] sightHits = new RaycastHit[16];

        bool CanSeePlayer(float range)
        {
            if (!PlayerAlive() || DistanceToPlayer() > range) return false;
            if (!needsLineOfSight) return true;

            Vector3 eye = transform.position + Vector3.up * eyeHeight;
            Vector3 to = player.position + Vector3.up * 1.2f - eye;
            float distance = to.magnitude;
            int count = Physics.RaycastNonAlloc(eye, to / distance, sightHits, distance, sightBlockers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = sightHits[i].collider.transform;
                if (hit.IsChildOf(transform) || hit.IsChildOf(player)) continue;
                return false;
            }
            return true;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        void OnDrawGizmosSelected()
        {
            Vector3 center = Application.isPlaying ? home : transform.position;
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.6f);
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, attackRange);
            Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.5f);
            Gizmos.DrawWireSphere(center, leashRange);
        }
    }
}
