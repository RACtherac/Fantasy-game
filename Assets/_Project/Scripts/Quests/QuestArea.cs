using UnityEngine;
using FantasyGame.Core;

namespace FantasyGame.Quests
{
    /// <summary>
    /// An invisible zone for "Reach" objectives. Put it on an object with a collider ticked as Is Trigger;
    /// when the player walks in, objectives whose target is <see cref="areaId"/> are counted.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class QuestArea : MonoBehaviour
    {
        public string areaId = "area";
        [Tooltip("Optional message shown when the player enters, e.g. \"Old Watchtower\".")]
        public string enterMessage;
        [Tooltip("Only react the first time.")]
        public bool once;

        bool triggered;

        void Reset()
        {
            var col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        void OnTriggerEnter(Collider other)
        {
            if (triggered && once) return;
            if (!other.CompareTag("Player")) return;
            triggered = true;
            if (!string.IsNullOrEmpty(enterMessage)) GameEvents.Notify(enterMessage);
            GameEvents.RaiseAreaReached(areaId);
        }
    }
}
