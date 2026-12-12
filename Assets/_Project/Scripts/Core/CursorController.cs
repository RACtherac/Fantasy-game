using UnityEngine;
using UnityEngine.InputSystem;

namespace FantasyGame.Core
{
    /// <summary>
    /// Locks the mouse cursor during play. With no window or pause menu, Esc frees it (handy in the editor);
    /// clicking the game locks it again. Windows (inventory, dialogue) free it on their own.
    /// Put it on any object in the scene.
    /// </summary>
    [DefaultExecutionOrder(-50)] // before the UI, so an Esc that closes a window doesn't also free the cursor
    public class CursorController : MonoBehaviour
    {
        void Start() => UIState.Apply();

        void Update()
        {
            if (UIState.IsBlocking) return;

            if (!GamePause.HasPauseMenu && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) // with a pause menu, Esc pauses instead
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                UIState.Apply();
            }
        }
    }
}
