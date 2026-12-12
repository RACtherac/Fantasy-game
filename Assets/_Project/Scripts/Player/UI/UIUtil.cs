using UnityEngine;
using UnityEngine.InputSystem;

namespace FantasyGame.UI
{
    /// <summary>Small helpers shared by the UI scripts.</summary>
    public static class UIUtil
    {
        /// <summary>
        /// Shows or hides a UI object. If <paramref name="target"/> is the object the calling script sits on,
        /// it is faded with a CanvasGroup instead of deactivated, so the script keeps running.
        /// </summary>
        public static void SetVisible(GameObject target, Component caller, bool visible)
        {
            if (target == null) return;
            if (target == caller.gameObject)
            {
                var group = target.GetComponent<CanvasGroup>();
                if (group == null) group = target.AddComponent<CanvasGroup>();
                group.alpha = visible ? 1f : 0f;
                group.interactable = visible;
                group.blocksRaycasts = visible;
            }
            else if (target.activeSelf != visible)
            {
                target.SetActive(visible);
            }
        }

        /// <summary>
        /// Moves a UI element so it sits over a point in the 3D world. Works with Screen Space Overlay
        /// and Screen Space Camera canvases. Returns false when the point is behind the camera.
        /// </summary>
        public static bool PlaceOverWorldPoint(RectTransform element, Vector3 worldPoint, Camera worldCamera)
        {
            if (element == null || worldCamera == null) return false;

            Vector3 screen = worldCamera.WorldToScreenPoint(worldPoint);
            if (screen.z < 0f) return false;

            var parent = element.parent as RectTransform;
            var canvas = element.GetComponentInParent<Canvas>();
            if (parent == null || canvas == null)
            {
                element.position = screen;
                return true;
            }

            canvas = canvas.rootCanvas;
            Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCamera, out Vector2 local))
                element.localPosition = new Vector3(local.x, local.y, 0f);
            return true;
        }

        /// <summary>The player object (tagged "Player"), or null.</summary>
        public static GameObject FindPlayer() => GameObject.FindGameObjectWithTag("Player");

        /// <summary>The display text of an action's first keyboard/mouse binding, e.g. "E".</summary>
        public static string KeyName(UnityEngine.InputSystem.InputAction action, string fallback)
        {
            if (action == null) return fallback;
            string text = action.GetBindingDisplayString(0);
            return string.IsNullOrEmpty(text) ? fallback : text;
        }

        /// <summary>-1 / +1 when W/S, A/D, the arrows or the d-pad was pressed this frame (moving through a list), else 0.</summary>
        public static int NavigationStep()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) return -1;
                if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) return 1;
            }
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
            {
                if (pad.dpad.up.wasPressedThisFrame || pad.dpad.left.wasPressedThisFrame) return -1;
                if (pad.dpad.down.wasPressedThisFrame || pad.dpad.right.wasPressedThisFrame) return 1;
            }
            return 0;
        }

        /// <summary>
        /// Makes sure the scene has an EventSystem (needed for clicking buttons and gamepad navigation),
        /// creating one with the Input System's UI module if it is missing.
        /// </summary>
        public static void EnsureEventSystem()
        {
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() != null) return;
            var go = new GameObject("EventSystem",
                typeof(UnityEngine.EventSystems.EventSystem),
                typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
            Debug.Log("[UI] No EventSystem in the scene; created one.", go);
        }
    }
}
