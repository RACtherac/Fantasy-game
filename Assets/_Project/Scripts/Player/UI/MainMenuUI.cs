using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FantasyGame.Core;
using FantasyGame.Saving;

namespace FantasyGame.UI
{
    /// <summary>
    /// The main menu: Play, Settings and Quit. Put it on the menu Canvas and drag in your buttons
    /// (leave their OnClick lists empty; this script hooks them up).
    ///
    /// Settings either loads the Settings scene, or, if <see cref="settingsPanel"/> is set, opens a
    /// settings panel right here in the menu (the same SettingsMenuUI script the pause menu uses).
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Scenes (must be in File > Build Profiles > Scene List)")]
        [Tooltip("Scene Play loads.")]
        public string gameScene = "Game";
        [Tooltip("Scene the Settings button loads (when no Settings Panel is set).")]
        public string settingsScene = "Settings";

        [Header("Buttons")]
        [Tooltip("Loads the most recent save. Hidden when there are no saves.")]
        public Button continueButton;
        [Tooltip("Starts a new game.")]
        public Button playButton;
        [Tooltip("Opens the Load Slots panel.")]
        public Button loadButton;
        public Button settingsButton;
        public Button quitButton;

        [Header("Optional")]
        [Tooltip("Open this settings panel in the menu instead of loading the Settings scene.")]
        public SettingsMenuUI settingsPanel;
        [Tooltip("Save slots panel for the Load button (SaveSlotsUI). Without it, Load is hidden.")]
        public SaveSlotsUI loadSlots;
        [Tooltip("Selected at start so a gamepad / arrow keys can navigate. Empty = the Play button.")]
        public Selectable firstSelected;

        readonly object uiKey = new object();

        void Start()
        {
            UIUtil.EnsureEventSystem();
            // A menu needs a free cursor and no gameplay input. Done in Start, after the scene-load reset.
            UIState.Push(uiKey);

            if (playButton != null) playButton.onClick.AddListener(Play);
            if (continueButton != null)
            {
                continueButton.onClick.AddListener(Continue);
                continueButton.gameObject.SetActive(SaveSystem.HasAnySave());
            }
            if (loadButton != null)
            {
                loadButton.onClick.AddListener(() => loadSlots.OpenLoad());
                loadButton.gameObject.SetActive(loadSlots != null && SaveSystem.HasAnySave());
            }
            if (loadSlots != null) loadSlots.Closed += SelectFirst;
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (quitButton != null)
            {
                quitButton.onClick.AddListener(SceneLoader.Quit);
#if UNITY_WEBGL
                quitButton.gameObject.SetActive(false); // browsers can't quit
#endif
            }
            if (settingsPanel != null) settingsPanel.Closed += SelectFirst;

            SelectFirst();
        }

        void OnDestroy()
        {
            UIState.Pop(uiKey);
            if (settingsPanel != null) settingsPanel.Closed -= SelectFirst;
            if (loadSlots != null) loadSlots.Closed -= SelectFirst;
        }

        /// <summary>New game: forgets world changes from any earlier play-through, then loads the game scene.</summary>
        public void Play()
        {
            SaveSystem.NewGame();
            SceneLoader.Load(gameScene);
        }

        public void Continue()
        {
            string slot = SaveSystem.MostRecentSlot();
            if (slot != null) SaveSystem.Load(slot);
        }

        public void OpenSettings()
        {
            if (settingsPanel != null) settingsPanel.Open();
            else SceneLoader.Load(settingsScene);
        }

        void SelectFirst()
        {
            Selectable first = firstSelected;
            if (first == null) first = continueButton != null && continueButton.gameObject.activeSelf ? continueButton : playButton;
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }
}
