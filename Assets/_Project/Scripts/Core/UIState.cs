using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FantasyGame.Core
{
    /// <summary>
    /// Tracks open windows (inventory, dialogue...). While anything is open, gameplay input is off
    /// and the cursor is free; when everything closes, gameplay input returns and the cursor is locked.
    /// </summary>
    public static class UIState
    {
        static readonly HashSet<object> blockers = new HashSet<object>();

        public static bool IsBlocking => blockers.Count > 0;

        public static bool IsOpen(object owner) => blockers.Contains(owner);

        public static void Push(object owner)
        {
            if (blockers.Add(owner)) Apply();
        }

        public static void Pop(object owner)
        {
            if (blockers.Remove(owner)) Apply();
        }

        public static void Apply()
        {
            bool blocking = IsBlocking;
            GameInput.SetGameplayEnabled(!blocking);
            Cursor.lockState = blocking ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = blocking;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Initialize()
        {
            blockers.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode != LoadSceneMode.Single) return;
            blockers.Clear();
            Apply();
        }
    }
}
