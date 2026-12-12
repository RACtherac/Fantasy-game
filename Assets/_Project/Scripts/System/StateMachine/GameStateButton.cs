using UnityEngine;
using UnityEngine.UI;

namespace FantasyGame.States
{
    /// <summary>
    /// Drag this onto a UI Button and pick a state: clicking the button swaps the game to it.
    ///
    ///   Main Menu → loads the MainMenu scene
    ///   Playing   → loads the game scene (or unpauses if paused)
    ///   Paused    → freezes the game
    ///   Settings  → loads the Settings scene
    ///
    /// Leave the button's OnClick list empty; this hooks itself up. Or, if you'd rather, wire OnClick
    /// yourself to <see cref="SwapState"/>, <see cref="TogglePause"/> or <see cref="Back"/>.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class GameStateButton : MonoBehaviour
    {
        public enum ClickAction { SwapToState, TogglePause, Back }

        [Tooltip("What a click does.")]
        public ClickAction action = ClickAction.SwapToState;
        [Tooltip("State to swap to (for Swap To State).")]
        public GameState targetState = GameState.Playing;
        [Tooltip("Optional: load this scene instead of the state's default (e.g. a second level). Must be in the Scene List.")]
        public string sceneOverride = "";

        Button button;

        void Awake()
        {
            button = GetComponent<Button>();
            button.onClick.AddListener(OnClick);
        }

        void OnDestroy()
        {
            if (button != null) button.onClick.RemoveListener(OnClick);
        }

        void OnClick()
        {
            switch (action)
            {
                case ClickAction.SwapToState: SwapState(); break;
                case ClickAction.TogglePause: TogglePause(); break;
                case ClickAction.Back: Back(); break;
            }
        }

        public void SwapState() => GameStateMachine.SwapTo(targetState, sceneOverride);
        public void TogglePause() => GameStateMachine.TogglePause();
        public void Back() => GameStateMachine.Back();
    }
}
