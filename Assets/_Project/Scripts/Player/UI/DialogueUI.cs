using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using FantasyGame.Core;
using FantasyGame.Dialogue;

namespace FantasyGame.UI
{
    /// <summary>
    /// Shows conversations started with NpcDialogue. Text can type out letter by letter.
    /// Choices: click, press 1-9, or move with W/S / arrows / d-pad and confirm with Space/Enter.
    /// Lines without choices: Space/Enter or the Continue button. Esc leaves.
    ///
    /// Setup: put this on your Canvas (or any always-active UI object), then drag in the dialogue panel,
    /// the speaker and body texts, a Continue button, the container the choices go in
    /// (give it a Vertical Layout Group), and a choice prefab that has <see cref="DialogueChoiceUI"/> on it.
    /// The choice prefab may be a disabled child of the container; it is used as a template.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        [Header("Window")]
        [Tooltip("The dialogue panel to show/hide.")]
        public GameObject window;
        public TMP_Text speakerText;
        public TMP_Text bodyText;

        [Header("Continue")]
        [Tooltip("Shown on lines without choices. Its OnClick is hooked up automatically.")]
        public Button continueButton;

        [Header("Choices")]
        public Transform choiceContainer;
        public DialogueChoiceUI choicePrefab;

        [Header("Optional")]
        [Tooltip("A \"Leave\" button. Its OnClick is hooked up automatically.")]
        public Button leaveButton;
        [Tooltip("Letters per second. 0 = show the whole line at once.")]
        public float typingSpeed = 45f;

        readonly List<DialogueChoiceUI> choiceViews = new List<DialogueChoiceUI>();
        DialogueNode shownNode;
        int shownIndex = -1;
        int highlighted;
        float typed;
        int totalCharacters;
        bool waitFrame;

        bool IsTyping => typingSpeed > 0f && bodyText != null && typed < totalCharacters;

        void Start()
        {
            if (continueButton != null) continueButton.onClick.AddListener(OnContinueClicked);
            if (leaveButton != null) leaveButton.onClick.AddListener(OnLeaveClicked);
            if (choicePrefab != null && choicePrefab.transform.parent == choiceContainer)
                choicePrefab.gameObject.SetActive(false); // template living in the container
            UIUtil.SetVisible(window, this, false);
        }

        void Update()
        {
            if (!DialogueRunner.IsActive)
            {
                if (shownNode != null) Hide();
                return;
            }

            // The NPC was destroyed mid-conversation.
            if (DialogueRunner.Npc == null)
            {
                DialogueRunner.End();
                return;
            }

            var node = DialogueRunner.CurrentNode;
            if (node != shownNode || DialogueRunner.NodeIndex != shownIndex)
            {
                Show(node);
                return; // ignore input this frame so the key that got us here doesn't also answer
            }
            if (waitFrame)
            {
                waitFrame = false;
                return;
            }

            if (GameInput.Cancel.WasPressedThisFrame())
            {
                DialogueRunner.End();
                return;
            }

            if (IsTyping)
            {
                typed += typingSpeed * Time.unscaledDeltaTime;
                bodyText.maxVisibleCharacters = Mathf.FloorToInt(typed);
                if (GameInput.Submit.WasPressedThisFrame()) typed = totalCharacters; // skip typing
                if (!IsTyping) FinishTyping();
                return;
            }

            var choices = DialogueRunner.Choices;
            if (choices.Count == 0)
            {
                if (GameInput.Submit.WasPressedThisFrame()) DialogueRunner.Continue();
                return;
            }

            int number = PressedNumber();
            if (number >= 1 && number <= choices.Count)
            {
                DialogueRunner.Choose(number - 1);
                return;
            }

            int step = NavigationStep();
            if (step != 0) Highlight((highlighted + step + choices.Count) % choices.Count);

            if (GameInput.Submit.WasPressedThisFrame()) DialogueRunner.Choose(highlighted);
        }

        void Show(DialogueNode node)
        {
            shownNode = node;
            shownIndex = DialogueRunner.NodeIndex;
            UIUtil.SetVisible(window, this, true);

            if (speakerText != null) speakerText.text = DialogueRunner.CurrentSpeaker;
            if (bodyText != null)
            {
                bodyText.text = node != null ? node.text : "";
                bodyText.ForceMeshUpdate();
                totalCharacters = bodyText.textInfo.characterCount;
                typed = typingSpeed > 0f ? 0f : totalCharacters;
                bodyText.maxVisibleCharacters = typingSpeed > 0f ? 0 : 99999;
            }

            BuildChoices();
            if (!IsTyping) FinishTyping();
            else SetChoicesVisible(false);
        }

        void FinishTyping()
        {
            if (bodyText != null) bodyText.maxVisibleCharacters = 99999;
            typed = totalCharacters;
            SetChoicesVisible(true);
        }

        void BuildChoices()
        {
            foreach (var view in choiceViews)
                if (view != null) Destroy(view.gameObject);
            choiceViews.Clear();

            var choices = DialogueRunner.Choices;
            if (choices.Count > 0 && (choicePrefab == null || choiceContainer == null))
                Debug.LogWarning("[DialogueUI] Choice Prefab or Choice Container is not set.", this);

            if (choicePrefab != null && choiceContainer != null)
            {
                for (int i = 0; i < choices.Count; i++)
                {
                    var view = Instantiate(choicePrefab, choiceContainer);
                    view.gameObject.SetActive(true);
                    int index = i;
                    view.Set(i + 1, choices[i].text, () => OnChoiceClicked(index));
                    choiceViews.Add(view);
                }
            }
            Highlight(0);
        }

        void SetChoicesVisible(bool visible)
        {
            bool hasChoices = DialogueRunner.Choices.Count > 0;
            if (choiceContainer != null) choiceContainer.gameObject.SetActive(visible && hasChoices);
            if (continueButton != null) continueButton.gameObject.SetActive(visible && !hasChoices);
        }

        void Highlight(int index)
        {
            highlighted = index;
            for (int i = 0; i < choiceViews.Count; i++) choiceViews[i].SetHighlighted(i == index);
        }

        void Hide()
        {
            shownNode = null;
            shownIndex = -1;
            foreach (var view in choiceViews)
                if (view != null) Destroy(view.gameObject);
            choiceViews.Clear();
            UIUtil.SetVisible(window, this, false);
        }

        // Button clicks. Deselect afterwards so a later Space/Enter doesn't "click" the same button again.

        void OnChoiceClicked(int index)
        {
            if (IsTyping) return;
            ClearSelection();
            DialogueRunner.Choose(index);
            waitFrame = true;
        }

        void OnContinueClicked()
        {
            ClearSelection();
            if (IsTyping) FinishTyping();
            else DialogueRunner.Continue();
            waitFrame = true;
        }

        void OnLeaveClicked()
        {
            ClearSelection();
            DialogueRunner.End();
        }

        static void ClearSelection()
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        static int PressedNumber()
        {
            var kb = Keyboard.current;
            if (kb == null) return 0;
            for (int i = 1; i <= 9; i++)
            {
                if (kb[Key.Digit1 + (i - 1)].wasPressedThisFrame || kb[Key.Numpad1 + (i - 1)].wasPressedThisFrame)
                    return i;
            }
            return 0;
        }

        static int NavigationStep()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) return -1;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) return 1;
            }
            var pad = Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame) return -1;
                if (pad.dpad.down.wasPressedThisFrame) return 1;
            }
            return 0;
        }
    }
}
