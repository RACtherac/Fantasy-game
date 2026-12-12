using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Items;
using FantasyGame.Saving;

namespace FantasyGame.Interaction
{
    /// <summary>
    /// An item lying in the world. Walk up, press E, and it goes into the player's Inventory.
    /// Needs a collider. Pickups with the same Item Id stack together.
    /// </summary>
    public class Pickup : MonoBehaviour, IInteractable
    {
        [Tooltip("Unique key, e.g. \"silver_key\". Pickups with the same id stack. Dialogue checks items by this id.")]
        public string itemId = "item";
        public string displayName = "Item";
        [TextArea(2, 4)] public string description;
        [Tooltip("Optional picture shown in the inventory.")]
        public Sprite icon;
        [Min(1)] public int amount = 1;

        [Header("Saving")]
        [Tooltip("Leave empty: an id is made from the scene, name and position. Set one only if two pickups share a name and spot.")]
        public string saveId;

        [Header("Look")]
        public float spinSpeed = 60f;
        public float bobHeight = 0.1f;
        public float bobSpeed = 2f;

        Vector3 startPosition;
        string id;

        void Awake()
        {
            ItemIcons.Register(itemId, icon);
            id = SaveId.For(this, saveId);
            if (WorldState.IsRemoved(id)) // already picked up (loaded save, or came back to this scene)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
            }
        }

        public string Prompt => amount > 1 ? $"pick up {displayName} ({amount})" : $"pick up {displayName}";

        public bool CanInteract(GameObject interactor) => interactor.GetComponent<Inventory>() != null;

        public void Interact(GameObject interactor)
        {
            var inventory = interactor.GetComponent<Inventory>();
            if (inventory == null) return;

            WorldState.MarkRemoved(id);
            inventory.Add(itemId, displayName, description, amount, icon);
            GameEvents.Notify(amount > 1 ? $"+{amount} {displayName}" : $"+ {displayName}");
            Destroy(gameObject);
        }

        void Start()
        {
            startPosition = transform.position;
        }

        void Update()
        {
            if (spinSpeed != 0f) transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
            if (bobHeight > 0f)
                transform.position = startPosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
        }
    }
}
