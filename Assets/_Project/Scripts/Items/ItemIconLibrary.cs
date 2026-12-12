using System;
using System.Collections.Generic;
using UnityEngine;

namespace FantasyGame.Items
{
    /// <summary>
    /// Optional list of item ids and their icons. Icons of pickups, dialogue gifts and quest rewards in the
    /// open scene are known anyway; add this (e.g. to the player) for items that come from other scenes,
    /// so they still have icons after loading a save.
    /// </summary>
    public class ItemIconLibrary : MonoBehaviour
    {
        [Serializable]
        public class Entry
        {
            public string itemId;
            public Sprite icon;
        }

        public List<Entry> icons = new List<Entry>();

        void Awake()
        {
            foreach (var entry in icons) ItemIcons.Register(entry.itemId, entry.icon);
        }
    }
}
