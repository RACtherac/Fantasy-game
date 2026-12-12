using System;
using System.Collections.Generic;
using UnityEngine;
using FantasyGame.Quests;

namespace FantasyGame.Saving
{
    /// <summary>Everything written to a save file. Turned into JSON with Unity's JsonUtility.</summary>
    [Serializable]
    public class SaveData
    {
        [Tooltip("Bumped when the format changes, so old saves can be upgraded.")]
        public int version = SaveSystem.FormatVersion;
        /// <summary>When it was saved, as an ISO 8601 date (local time).</summary>
        public string savedAt;
        /// <summary>Seconds played, summed over sessions.</summary>
        public float playTime;
        public string scene;

        public PlayerSave player = new PlayerSave();
        public List<ItemSave> items = new List<ItemSave>();
        public List<QuestSave> quests = new List<QuestSave>();
        public string trackedQuest;

        /// <summary>Saveable objects that are gone: picked-up pickups, enemies that stay dead.</summary>
        public List<string> removedObjects = new List<string>();
        /// <summary>One-time things that happened: used QuestSignals, entered QuestAreas.</summary>
        public List<string> flags = new List<string>();

        /// <summary>Room for your own scripts: see <see cref="SaveSystem.Capturing"/> and <see cref="SaveSystem.Restored"/>.</summary>
        public List<CustomEntry> custom = new List<CustomEntry>();

        public DateTime SavedAtTime =>
            DateTime.TryParse(savedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out var t) ? t : DateTime.MinValue;

        public void SetCustom(string key, string value)
        {
            foreach (var entry in custom)
                if (entry.key == key)
                {
                    entry.value = value;
                    return;
                }
            custom.Add(new CustomEntry { key = key, value = value });
        }

        public string GetCustom(string key, string fallback = null)
        {
            foreach (var entry in custom)
                if (entry.key == key)
                    return entry.value;
            return fallback;
        }
    }

    [Serializable]
    public class PlayerSave
    {
        public bool saved;
        public Vector3 position;
        public float yaw;
        public float health;
    }

    [Serializable]
    public class ItemSave
    {
        public string id;
        public string displayName;
        public string description;
        public int count;
    }

    [Serializable]
    public class QuestSave
    {
        public string id;
        public QuestState state;
        public int[] counts;
    }

    [Serializable]
    public class CustomEntry
    {
        public string key;
        public string value;
    }
}
