using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using FantasyGame.Core;
using FantasyGame.Saving;
using FantasyGame.UI;

namespace FantasyGame.States
{
    /// <summary>The states the game can be in.</summary>
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Settings,
    }

    /// <summary>
    /// One place that knows what state the game is in and swaps between them.
    ///
    /// - MainMenu / Settings: loads that scene.
    /// - Playing: loads the game scene if you're not in it yet; if you're paused, unpauses instead.
    /// - Paused: freezes the game (time and audio stop). If the scene has a PauseMenuUI, its panel opens too.
    ///
    /// Call <see cref="SwapTo"/> from code, or put a <see cref="GameStateButton"/> on a UI Button.
    /// It also keeps itself in sync when Esc pauses through the PauseMenuUI or a scene is loaded some other way.
    /// </summary>
    public static class GameStateMachine
    {
        // Scene names. Change them here (or from code at startup) if your scenes are named differently.
        // Every scene must be in File > Build Profiles > Scene List.
        public static string MainMenuScene = "MainMenu";
        public static string GameScene = "Game";
        public static string SettingsScene = "Settings";

        public static GameState Current { get; private set; } = GameState.MainMenu;
        public static GameState Previous { get; private set; } = GameState.MainMenu;

        /// <summary>(from, to) each time the state changes.</summary>
        public static event Action<GameState, GameState> StateChanged;

        /// <summary>Swaps to <paramref name="state"/>. <paramref name="sceneOverride"/> loads that scene instead of the default one.</summary>
        public static void SwapTo(GameState state, string sceneOverride = null)
        {
            switch (state)
            {
                case GameState.MainMenu:
                    LoadSceneFor(state, Pick(sceneOverride, MainMenuScene));
                    break;

                case GameState.Settings:
                    LoadSceneFor(state, Pick(sceneOverride, SettingsScene));
                    break;

                case GameState.Playing:
                    string game = Pick(sceneOverride, GameScene);
                    if (Current == GameState.Paused && string.IsNullOrEmpty(sceneOverride))
                        Unpause();
                    else if (Current == GameState.Playing && string.IsNullOrEmpty(sceneOverride))
                        return; // already playing
                    else
                    {
                        // From the main menu this is a new game, same as MainMenuUI's Play button.
                        if (Current == GameState.MainMenu) SaveSystem.NewGame();
                        LoadSceneFor(state, game);
                    }
                    break;

                case GameState.Paused:
                    if (Current != GameState.Playing)
                    {
                        Debug.LogWarning($"[GameStateMachine] Can only pause while Playing (now {Current}).");
                        return;
                    }
                    Pause();
                    break;
            }
        }

        /// <summary>Paused ⇄ Playing.</summary>
        public static void TogglePause()
        {
            if (Current == GameState.Paused) SwapTo(GameState.Playing);
            else if (Current == GameState.Playing) SwapTo(GameState.Paused);
        }

        /// <summary>Goes back to the previous state (e.g. Settings → wherever you came from).</summary>
        public static void Back()
        {
            if (Current == GameState.Settings && !string.IsNullOrEmpty(SceneLoader.PreviousScene))
                LoadSceneFor(StateForScene(SceneLoader.PreviousScene), SceneLoader.PreviousScene);
            else
                SwapTo(Previous);
        }

        static void Pause()
        {
            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenuUI>();
            if (menu != null) menu.Pause(); // shows the panel and calls GamePause.Pause
            else GamePause.Pause();
            Set(GameState.Paused); // in case GamePause was already paused and didn't fire
        }

        static void Unpause()
        {
            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenuUI>();
            if (menu != null && menu.IsPaused) menu.Resume();
            else GamePause.Resume();
            Set(GameState.Playing);
        }

        static void LoadSceneFor(GameState state, string scene)
        {
            if (!SceneLoader.CanLoad(scene))
            {
                Debug.LogError($"[GameStateMachine] Can't swap to {state}: scene \"{scene}\" isn't in File > Build Profiles > Scene List.");
                return;
            }
            SceneLoader.Load(scene); // also unpauses
            // Current is set in OnSceneLoaded, once the scene is actually there.
        }

        static void Set(GameState state)
        {
            if (state == Current) return;
            Previous = Current;
            Current = state;
            StateChanged?.Invoke(Previous, Current);
        }

        static string Pick(string over, string fallback) => string.IsNullOrEmpty(over) ? fallback : over;

        static GameState StateForScene(string sceneName)
        {
            if (sceneName == MainMenuScene) return GameState.MainMenu;
            if (sceneName == SettingsScene) return GameState.Settings;
            return GameState.Playing;
        }

        // Keep in sync with things that don't go through the state machine (Esc in PauseMenuUI, SaveSystem.Load...).
        static void OnPausedChanged(bool paused)
        {
            if (paused && Current == GameState.Playing) Set(GameState.Paused);
            else if (!paused && Current == GameState.Paused) Set(GameState.Playing);
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) Set(StateForScene(scene.name));
        }

        // AfterAssembliesLoaded runs after GamePause clears its events (SubsystemRegistration), so this subscription sticks.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void Initialize()
        {
            StateChanged = null;
            Previous = GameState.MainMenu;
            Current = StateForScene(SceneManager.GetActiveScene().name);
            GamePause.PausedChanged -= OnPausedChanged;
            GamePause.PausedChanged += OnPausedChanged;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }
    }
}
