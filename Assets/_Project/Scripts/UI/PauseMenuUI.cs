using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FantasyGame.Core;
using FantasyGame.Saving;

namespace FantasyGame.UI
{
    /// <summary>
    /// Esc (or Start on a gamepad) pauses the game and shows the pause panel: Resume, Save, Load, Settings, Main Menu, Quit.
    /// Settings opens a SettingsMenuUI panel (the same script as the Settings scene); its Back returns here.
    ///
    /// Setup: put this on a Canvas in your game scene and drag in the pause panel and its buttons
    /// (leave their OnClick lists empty). For settings, add a SettingsMenuUI to the same Canvas, give it
    /// your settings panel as Panel and the pause panel as Show On Back, and drag it into Settings Menu here.
    /// The PauseMenu prefab made by Fantasy Game > Build Menu Scenes is already set up this way.
    /// </summary>
    [DefaultExecutionOrder(-100)] // before other windows read Esc, so one press never closes a window AND pauses
    public class PauseMenuUI : MonoBehaviour
    {
        [Tooltip("The panel with the pause buttons.")]
        public GameObject pausePanel;
        public Button resumeButton;
        public Button saveButton;
        public Button loadButton;
        public Button settingsButton;
        public Button mainMenuButton;
        public Button quitButton;

        [Tooltip("Optional settings panel (SettingsMenuUI with its Panel set).")]
        public SettingsMenuUI settingsMenu;
        [Tooltip("Optional save/load slots panel (SaveSlotsUI with its Panel set) for the Save and Load buttons.")]
        public SaveSlotsUI saveSlots;
        [Tooltip("Scene the Main Menu button loads.")]
        public string mainMenuScene = "MainMenu";

        public bool IsPaused { get; private set; }

        readonly object uiKey = new object();

        void OnEnable() => GamePause.RegisterPauseMenu();

        void OnDisable()
        {
            GamePause.UnregisterPauseMenu();
            if (IsPaused) Resume();
        }

        void Start()
        {
            UIUtil.EnsureEventSystem();
            if (resumeButton != null) resumeButton.onClick.AddListener(Resume);
            if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
            if (saveButton != null) saveButton.onClick.AddListener(() => { if (saveSlots != null) saveSlots.OpenSave(); else SaveSystem.Save(SaveSystem.QuickSlot); });
            if (loadButton != null) loadButton.onClick.AddListener(() => { if (saveSlots != null) saveSlots.OpenLoad(); else SaveSystem.Load(SaveSystem.QuickSlot); });
            if (saveSlots != null) saveSlots.Closed += SelectFirst;
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(() => SceneLoader.Load(mainMenuScene));
            if (quitButton != null) quitButton.onClick.AddListener(SceneLoader.Quit);
            if (settingsMenu != null) settingsMenu.Closed += SelectFirst;
            UIUtil.SetVisible(pausePanel, this, false);
        }

        void OnDestroy()
        {
            if (settingsMenu != null) settingsMenu.Closed -= SelectFirst;
            if (saveSlots != null) saveSlots.Closed -= SelectFirst;
        }

        void Update()
        {
            bool pausePressed = GameInput.Pause.WasPressedThisFrame();

            if (!IsPaused)
            {
                // Don't pause over an open window: Esc closes that window instead.
                if (pausePressed && !UIState.IsBlocking) Pause();
                return;
            }

            // Paused. While settings are open they handle Esc / B themselves (Back returns here).
            if (saveSlots != null && saveSlots.IsOpen) return;
            if (settingsMenu != null && settingsMenu.IsOpen) return;
            if (pausePressed || GameInput.Cancel.WasPressedThisFrame()) Resume();
        }

        public void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            GamePause.Pause();
            UIState.Push(uiKey);
            UIUtil.SetVisible(pausePanel, this, true);
            SelectFirst();
        }

        public void Resume()
        {
            if (!IsPaused) return;
            if (settingsMenu != null && settingsMenu.IsOpen) settingsMenu.Back();
            if (saveSlots != null && saveSlots.IsOpen) saveSlots.Back();
            IsPaused = false;
            UIUtil.SetVisible(pausePanel, this, false);
            UIState.Pop(uiKey);
            GamePause.Resume();
        }

        public void OpenSettings()
        {
            if (settingsMenu != null) settingsMenu.Open(); // hides the pause panel via its Show On Back
        }

        void SelectFirst()
        {
            if (resumeButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resumeButton.gameObject);
        }
    }
}
