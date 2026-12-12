using System;
using System.Collections.Generic;
using UnityEngine;
using FantasyGame.Core;

namespace FantasyGame.Items
{
    /// <summary>One kind of item and how many the player carries. Items are identified by <see cref="id"/>.</summary>
    [Serializable]
    public class ItemStack
    {
        public string id;
        public string displayName;
        [TextArea(1, 3)] public string description;
        [Tooltip("Optional picture for inventory slots.")]
        public Sprite icon;
        public int count;
    }

    /// <summary>
    /// Goes on the player. Holds what has been picked up. Press I to view it (shown by InventoryUI).
    /// Items need no asset: each is just an id, a name and a description, set on the Pickup.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        public List<ItemStack> items = new List<ItemStack>();

        public event Action Changed;

        public int Count(string id)
        {
            var stack = Find(id);
            return stack != null ? stack.count : 0;
        }

        public bool Has(string id, int amount = 1) => Count(id) >= Mathf.Max(1, amount);

        public void Add(string id, string displayName, string description, int amount = 1, Sprite icon = null)
        {
            if (string.IsNullOrEmpty(id) || amount <= 0) return;
            ItemIcons.Register(id, icon);
            if (icon == null) icon = ItemIcons.Get(id);

            var stack = Find(id);
            if (stack == null)
            {
                items.Add(new ItemStack
                {
                    id = id,
                    displayName = string.IsNullOrEmpty(displayName) ? id : displayName,
                    description = description,
                    icon = icon,
                    count = amount,
                });
            }
            else
            {
                stack.count += amount;
                if (stack.icon == null) stack.icon = icon;
            }

            GameEvents.RaiseItemCollected(id, amount);
            Changed?.Invoke();
        }

        public bool Remove(string id, int amount = 1)
        {
            var stack = Find(id);
            if (stack == null || amount <= 0 || stack.count < amount) return false;
            stack.count -= amount;
            if (stack.count <= 0) items.Remove(stack);
            Changed?.Invoke();
            return true;
        }


        /// <summary>
        /// Replaces everything carried (used when loading a save). Icons come from <see cref="ItemIcons"/>.
        /// Raises Changed but not ItemCollected, so nothing counts as newly picked up.
        /// </summary>
        public void SetAll(IEnumerable<ItemStack> stacks)
        {
            items.Clear();
            foreach (var stack in stacks)
            {
                if (stack == null || string.IsNullOrEmpty(stack.id) || stack.count <= 0) continue;
                if (stack.icon == null) stack.icon = ItemIcons.Get(stack.id);
                items.Add(stack);
            }
            Changed?.Invoke();
        }
        ItemStack Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var stack in items)
                if (stack.id == id)
                    return stack;
            return null;
        }
    }
}
