using UnityEngine;
using UnityEngine.SceneManagement;

namespace FantasyGame.Core
{
    /// <summary>Loads scenes by name and remembers where you came from (so Settings can go "back").</summary>
    public static class SceneLoader
    {
        /// <summary>Name of the scene that was open before the current one, or empty.</summary>
        public static string PreviousScene { get; private set; } = "";

        public static bool CanLoad(string sceneName) =>
            !string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName);

        public static void Load(string sceneName)
        {
            if (!CanLoad(sceneName))
            {
                Debug.LogError($"[SceneLoader] Can't load scene \"{sceneName}\". Add it under File > Build Profiles (Scene List) and check the spelling.");
                return;
            }
            PreviousScene = SceneManager.GetActiveScene().name;
            GamePause.Resume();
            SceneManager.LoadScene(sceneName);
        }

        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Initialize() => PreviousScene = "";
    }
}
