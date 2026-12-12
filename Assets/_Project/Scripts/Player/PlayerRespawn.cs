using System.Collections;
using UnityEngine;
using FantasyGame.Combat;
using FantasyGame.Core;

namespace FantasyGame.Player
{
    /// <summary>
    /// When the player dies, waits a moment and brings them back at a respawn point with full health.
    /// Put it on the player. Without a respawn point, the player returns to where they started.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PlayerController))]
    public class PlayerRespawn : MonoBehaviour
    {
        [Tooltip("Where to come back. Empty = the player's starting position.")]
        public Transform respawnPoint;
        public float delay = 3f;
        public string deathMessage = "You died";

        Health health;
        PlayerController controller;
        LockOnTargeter lockOn;
        Vector3 startPosition;
        Quaternion startRotation;

        void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<PlayerController>();
            lockOn = GetComponent<LockOnTargeter>();
            startPosition = transform.position;
            startRotation = transform.rotation;
            health.Died += OnDied;
        }

        void OnDied()
        {
            if (lockOn != null) lockOn.Release();
            if (!string.IsNullOrEmpty(deathMessage)) GameEvents.Notify(deathMessage);
            StartCoroutine(Respawn());
        }

        IEnumerator Respawn()
        {
            yield return new WaitForSeconds(delay);
            Vector3 position = respawnPoint != null ? respawnPoint.position : startPosition;
            Quaternion rotation = respawnPoint != null ? respawnPoint.rotation : startRotation;
            controller.Teleport(position, rotation);
            health.Revive();
            var animator = GetComponentInChildren<Animator>();
            if (animator != null && animator.runtimeAnimatorController != null) animator.Rebind(); // back to the default pose
        }
    }
}
