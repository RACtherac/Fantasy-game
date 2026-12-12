using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FantasyGame.Core;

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
        public Button playButton;
        public Button settingsButton;
        public Button quitButton;

        [Header("Optional")]
        [Tooltip("Open this settings panel in the menu instead of loading the Settings scene.")]
        public SettingsMenuUI settingsPanel;
        [Tooltip("Selected at start so a gamepad / arrow keys can navigate. Empty = the Play button.")]
        public Selectable firstSelected;

        readonly object uiKey = new object();

        void Start()
        {
            UIUtil.EnsureEventSystem();
            // A menu needs a free cursor and no gameplay input. Done in Start, after the scene-load reset.
            UIState.Push(uiKey);

            if (playButton != null) playButton.onClick.AddListener(Play);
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
        }

        public void Play() => SceneLoader.Load(gameScene);

        public void OpenSettings()
        {
            if (settingsPanel != null) settingsPanel.Open();
            else SceneLoader.Load(settingsScene);
        }

        void SelectFirst()
        {
            var first = firstSelected != null ? firstSelected : playButton;
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }
    }
}
