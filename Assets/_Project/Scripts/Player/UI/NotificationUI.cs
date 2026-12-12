using System.Collections.Generic;
using TMPro;
using UnityEngine;
using FantasyGame.Core;

namespace FantasyGame.UI
{
    /// <summary>
    /// Short pop-up messages such as "+ Silver Key". Each message is a copy of your prefab placed in the
    /// container (give it a Vertical Layout Group). The prefab can be a plain text or a panel with a text inside;
    /// if it has a CanvasGroup on its root, it fades out.
    /// </summary>
    public class NotificationUI : MonoBehaviour
    {
        public Transform container;
        [Tooltip("Message prefab: a TMP text, or a panel with one inside. May be a disabled child of the container.")]
        public GameObject messagePrefab;
        public float duration = 3f;
        public float fadeTime = 0.5f;
        public int maxMessages = 5;

        struct Entry
        {
            public GameObject root;
            public CanvasGroup group;
            public float born;
        }

        readonly List<Entry> entries = new List<Entry>();

        void OnEnable() => GameEvents.Notification += Show;
        void OnDisable() => GameEvents.Notification -= Show;

        void Start()
        {
            if (messagePrefab != null && container != null && messagePrefab.transform.parent == container)
                messagePrefab.SetActive(false); // template living in the container
        }

        public void Show(string message)
        {
            if (messagePrefab == null || container == null) return;

            var root = Instantiate(messagePrefab, container);
            root.SetActive(true);
            var text = root.GetComponentInChildren<TMP_Text>(true);
            if (text != null) text.text = message;

            entries.Add(new Entry { root = root, group = root.GetComponent<CanvasGroup>(), born = Time.unscaledTime });
            while (entries.Count > maxMessages)
            {
                if (entries[0].root != null) Destroy(entries[0].root);
                entries.RemoveAt(0);
            }
        }

        void Update()
        {
            float now = Time.unscaledTime;
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                var e = entries[i];
                float age = now - e.born;
                if (e.root == null || age >= duration)
                {
                    if (e.root != null) Destroy(e.root);
                    entries.RemoveAt(i);
                }
                else if (e.group != null && fadeTime > 0f)
                {
                    e.group.alpha = Mathf.Clamp01((duration - age) / fadeTime);
                }
            }
        }
    }
}
