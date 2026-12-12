using TMPro;
using UnityEngine;
using FantasyGame.Core;
using FantasyGame.Interaction;

namespace FantasyGame.UI
{
    /// <summary>
    /// Shows "Press E to ..." when the player is close enough to interact with something,
    /// and hides it again when they walk away.
    ///
    /// Setup: put this on your Canvas (or any always-active UI object). Drag your prompt panel into
    /// <see cref="prompt"/> and its text into <see cref="label"/>. Tick <see cref="followTarget"/>
    /// to float the prompt over the object instead of keeping it where you placed it.
    /// </summary>
    public class InteractPromptUI : MonoBehaviour
    {
        [Tooltip("The player's Interactor. If empty, found on the object tagged \"Player\".")]
        public Interactor interactor;

        [Header("Your UI")]
        [Tooltip("The prompt panel to show/hide.")]
        public GameObject prompt;
        [Tooltip("Text that gets the message.")]
        public TMP_Text label;

        [Header("Text")]
        [Tooltip("{0} = key, {1} = what happens (\"pick up Silver Key\", \"talk to Edda\").")]
        public string format = "Press {0} to {1}";
        [Tooltip("Key shown in the text. Empty = read it from the input bindings.")]
        public string keyName = "E";

        [Header("Position")]
        [Tooltip("Move the prompt so it floats over the object.")]
        public bool followTarget;
        [Tooltip("Height above the object's pivot, in metres.")]
        public Vector3 worldOffset = new Vector3(0f, 2f, 0f);

        IInteractable shown;
        Camera cam;

        void Start()
        {
            if (interactor == null)
            {
                var player = UIUtil.FindPlayer();
                if (player != null) interactor = player.GetComponent<Interactor>();
            }
            if (interactor == null) Debug.LogWarning("[InteractPromptUI] No Interactor found. Add one to the player.", this);
            UIUtil.SetVisible(prompt, this, false);
        }

        void LateUpdate()
        {
            var current = interactor != null && !UIState.IsBlocking ? interactor.Current : null;
            bool visible = current != null;

            if (visible && followTarget && prompt != null)
            {
                if (cam == null) cam = Camera.main;
                visible = UIUtil.PlaceOverWorldPoint(prompt.transform as RectTransform, current.transform.position + worldOffset, cam);
            }

            if (visible && label != null && current != shown)
            {
                string key = string.IsNullOrEmpty(keyName) ? UIUtil.KeyName(GameInput.Interact, "E") : keyName;
                label.text = string.Format(format, key, current.Prompt);
            }

            shown = visible ? current : null;
            UIUtil.SetVisible(prompt, this, visible);
        }
    }
}
