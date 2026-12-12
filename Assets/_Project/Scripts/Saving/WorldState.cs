using System.Collections.Generic;
using UnityEngine;

namespace FantasyGame.Saving
{
    /// <summary>
    /// What has changed in the world this play-through: pickups taken, enemies killed for good,
    /// levers pulled. Kept across scene changes and written into save files.
    /// Objects check it when they load, so a taken pickup doesn't come back.
    /// </summary>
    public static class WorldState
    {
        static readonly HashSet<string> removed = new HashSet<string>();
        static readonly HashSet<string> flags = new HashSet<string>();

        public static bool IsRemoved(string id) => !string.IsNullOrEmpty(id) && removed.Contains(id);
        public static void MarkRemoved(string id)
        {
            if (!string.IsNullOrEmpty(id)) removed.Add(id);
        }

        public static bool HasFlag(string id) => !string.IsNullOrEmpty(id) && flags.Contains(id);
        public static void SetFlag(string id)
        {
            if (!string.IsNullOrEmpty(id)) flags.Add(id);
        }

        /// <summary>Forget everything (new game).</summary>
        public static void Clear()
        {
            removed.Clear();
            flags.Clear();
        }

        internal static void WriteTo(SaveData data)
        {
            data.removedObjects = new List<string>(removed);
            data.flags = new List<string>(flags);
        }

        internal static void ReadFrom(SaveData data)
        {
            Clear();
            if (data.removedObjects != null) removed.UnionWith(data.removedObjects);
            if (data.flags != null) flags.UnionWith(data.flags);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clear();
    }

    /// <summary>
    /// Makes ids for saveable objects. By default an id is the scene, the object's name and where it
    /// started, e.g. "Forest/Herb@12.0,0.5,-3.0", so no setup is needed. Two objects with the same name
    /// in the same spot would clash; give one a Save Id by hand in that case.
    /// </summary>
    public static class SaveId
    {
        public static string For(Component component, string manualId)
        {
            if (!string.IsNullOrEmpty(manualId)) return manualId;
            var p = component.transform.position;
            return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}/{1}@{2:0.0},{3:0.0},{4:0.0}",
                component.gameObject.scene.name, component.gameObject.name, p.x, p.y, p.z);
        }
    }
}
