using System.Collections.Generic;
using UnityEngine;

namespace FantasyGame.Items
{
    /// <summary>
    /// Remembers which icon belongs to which item id, so a loaded save can show icons again
    /// (pictures can't be written into a JSON file). Pickups, dialogue, quest rewards and
    /// ItemIconLibrary fill it in automatically.
    /// </summary>
    public static class ItemIcons
    {
        static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

        public static void Register(string itemId, Sprite icon)
        {
            if (string.IsNullOrEmpty(itemId) || icon == null) return;
            icons[itemId] = icon;
        }

        public static Sprite Get(string itemId) =>
            !string.IsNullOrEmpty(itemId) && icons.TryGetValue(itemId, out var icon) ? icon : null;
    }
}
