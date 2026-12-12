using System;
using UnityEngine;

namespace FantasyGame.Core
{
    /// <summary>Global game events. Systems raise them; the HUD (and later quests) listen.</summary>
    public static class GameEvents
    {
        /// <summary>An item was picked up or given: id, amount.</summary>
        public static event Action<string, int> ItemCollected;
        /// <summary>The player started talking to an NPC: npc id.</summary>
        public static event Action<string> TalkedTo;
        /// <summary>Short message for the HUD (toast).</summary>
        public static event Action<string> Notification;

        public static void RaiseItemCollected(string itemId, int amount) => ItemCollected?.Invoke(itemId, amount);
        public static void RaiseTalkedTo(string npcId) => TalkedTo?.Invoke(npcId);
        public static void Notify(string message) => Notification?.Invoke(message);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetListeners()
        {
            ItemCollected = null;
            TalkedTo = null;
            Notification = null;
        }
    }
}
