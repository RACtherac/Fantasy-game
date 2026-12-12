using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FantasyGame.Core
{
    /// <summary>
    /// Pauses the game: freezes time and audio. Used by PauseMenuUI; your own scripts can check <see cref="IsPaused"/>.
    /// Loading a scene always unpauses.
    /// </summary>
    public static class GamePause
    {
        public static bool IsPaused { get; private set; }
        /// <summary>True while a PauseMenuUI is in the scene (Esc then pauses instead of just freeing the cursor).</summary>
        public static bool HasPauseMenu => pauseMenus > 0;

        public static event Action<bool> PausedChanged;

        static int pauseMenus;

        public static void Pause()
        {
            if (IsPaused) return;
            IsPaused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            PausedChanged?.Invoke(true);
        }

        public static void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            PausedChanged?.Invoke(false);
        }

        public static void RegisterPauseMenu() => pauseMenus++;
        public static void UnregisterPauseMenu() => pauseMenus = Mathf.Max(0, pauseMenus - 1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Initialize()
        {
            IsPaused = false;
            pauseMenus = 0;
            PausedChanged = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            IsPaused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }
    }
}
