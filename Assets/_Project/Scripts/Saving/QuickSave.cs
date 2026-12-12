using UnityEngine;
using FantasyGame.Core;

namespace FantasyGame.Saving
{
    /// <summary>
    /// F5 saves to the quick-save slot, F9 loads it. Works during play only (not while a window,
    /// conversation or the pause menu is open). Put it on any object in your game scene;
    /// the PauseMenu prefab already has one.
    /// </summary>
    public class QuickSave : MonoBehaviour
    {
        void Update()
        {
            if (GameInput.QuickSave.WasPressedThisFrame()) SaveSystem.Save(SaveSystem.QuickSlot);
            else if (GameInput.QuickLoad.WasPressedThisFrame()) SaveSystem.Load(SaveSystem.QuickSlot);
        }
    }
}
