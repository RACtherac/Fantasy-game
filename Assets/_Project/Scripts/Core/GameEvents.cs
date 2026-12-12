using System;
using UnityEngine;

namespace FantasyGame.Core
{
    /// <summary>Global game events. Systems raise them; the HUD and the quest log listen.</summary>
    public static class GameEvents
    {
        /// <summary>An item was picked up or given: id, amount.</summary>
        public static event Action<string, int> ItemCollected;
        /// <summary>The player started talking to an NPC: npc id.</summary>
        public static event Action<string> TalkedTo;
        /// <summary>An enemy died: its enemy id.</summary>
        public static event Action<string> EnemyKilled;
        /// <summary>The player walked into a QuestArea: area id.</summary>
        public static event Action<string> AreaReached;
        /// <summary>Anything else a quest can wait for (a lever pulled, a door opened...): signal id.</summary>
        public static event Action<string> Signal;
        /// <summary>Short message for the HUD (toast).</summary>
        public static event Action<string> Notification;

        public static void RaiseItemCollected(string itemId, int amount) => ItemCollected?.Invoke(itemId, amount);
        public static void RaiseTalkedTo(string npcId) => TalkedTo?.Invoke(npcId);
        public static void RaiseEnemyKilled(string enemyId) => EnemyKilled?.Invoke(enemyId);
        public static void RaiseAreaReached(string areaId) => AreaReached?.Invoke(areaId);
        public static void RaiseSignal(string signalId) => Signal?.Invoke(signalId);
        public static void Notify(string message) => Notification?.Invoke(message);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetListeners()
        {
            ItemCollected = null;
            TalkedTo = null;
            EnemyKilled = null;
            AreaReached = null;
            Signal = null;
            Notification = null;
        }
    }
}
