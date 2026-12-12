using System;
using System.Collections.Generic;
using UnityEngine;

namespace FantasyGame.Dialogue
{
    /// <summary>One answer the player can pick.</summary>
    [Serializable]
    public class DialogueChoice
    {
        public string text = "...";
        [Tooltip("Node to go to (its number in the list). -1 ends the conversation.")]
        public int nextNode = -1;

        [Header("Needs an item (optional)")]
        [Tooltip("Only shown if the player carries this item id. Leave empty for always.")]
        public string requiresItemId;
        [Min(1)] public int requiresAmount = 1;
        [Tooltip("Take the required item(s) away when this choice is picked (e.g. handing over a key).")]
        public bool takeRequiredItem;

        [Header("Gives an item (optional)")]
        [Tooltip("Item id given to the player when this choice is picked. Leave empty for none.")]
        public string giveItemId;
        public string giveItemName;
        [TextArea(1, 3)] public string giveItemDescription;
        public Sprite giveItemIcon;
        [Min(1)] public int giveAmount = 1;
    }

    /// <summary>One line of the conversation. With choices, the player picks; without, Continue goes to <see cref="next"/>.</summary>
    [Serializable]
    public class DialogueNode
    {
        [Tooltip("Who speaks. Empty = the NPC's name.")]
        public string speaker;
        [TextArea(2, 6)] public string text;
        [Tooltip("Used when the node has no choices. -1 ends the conversation.")]
        public int next = -1;
        public List<DialogueChoice> choices = new List<DialogueChoice>();
    }
}
