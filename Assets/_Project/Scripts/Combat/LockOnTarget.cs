using System.Collections.Generic;
using UnityEngine;

namespace FantasyGame.Combat
{
    /// <summary>
    /// Put this on an enemy to make it lockable. Add a <see cref="Health"/> too, so the lock drops when it dies.
    /// </summary>
    public class LockOnTarget : MonoBehaviour
    {
        public static readonly List<LockOnTarget> All = new List<LockOnTarget>();

        public string displayName = "Enemy";
        [Tooltip("Where the camera and marker aim, relative to this object's pivot (usually the chest).")]
        public Vector3 aimOffset = new Vector3(0f, 1.2f, 0f);

        Health health;

        public Vector3 AimPoint => transform.position + aimOffset;
        public Health Health => health;
        public bool IsValid => this != null && isActiveAndEnabled && (health == null || !health.IsDead);

        void Awake() => health = GetComponent<Health>();
        void OnEnable() => All.Add(this);
        void OnDisable() => All.Remove(this);
    }
}
