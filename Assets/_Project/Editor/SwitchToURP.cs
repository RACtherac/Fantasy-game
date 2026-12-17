using System;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace FantasyGame.EditorTools
{
    /// <summary>
    /// Fantasy Game > Switch to URP: moves the project off the deprecated Built-in Render Pipeline.
    ///
    /// Step 1 (here): installs the Universal RP package if it's missing. Unity then recompiles.
    /// Step 2 (URP/URPSetup.cs, only compiled once URP is installed): creates the URP settings,
    /// makes them the active pipeline and converts the materials. It runs by itself after step 1.
    /// </summary>
    public static class SwitchToURP
    {
        public const string PackageName = "com.unity.render-pipelines.universal";
        /// <summary>Set while a switch is in progress, so step 2 runs after the recompile.</summary>
        public const string PendingKey = "FantasyGame.SwitchToURP.Pending";

        const string SetupType = "FantasyGame.EditorTools.URPSetup, FantasyGame.Editor.URP";

        static AddRequest request;

        [MenuItem("Fantasy Game/Switch to URP", priority = 100)]
        static void Run()
        {
            if (!EditorUtility.DisplayDialog("Switch to URP",
                    "This switches the project from the Built-in Render Pipeline to URP:\n\n" +
                    "• installs the Universal RP package (if needed)\n" +
                    "• creates URP settings in Assets/_Project/Settings/Rendering and makes them active\n" +
                    "• converts the project's materials and the default material on objects in scenes and prefabs\n\n" +
                    "Open scenes are saved first. Commit your work before you start so you can undo it with git.",
                    "Switch", "Cancel"))
                return;

            if (IsInstalled())
            {
                RunSetup();
                return;
            }

            SessionState.SetBool(PendingKey, true);
            request = Client.Add(PackageName); // no version: Unity picks the one that matches this editor
            EditorApplication.update += WaitForInstall;
            Debug.Log("[Switch to URP] Installing Universal RP. Unity will recompile, then the setup finishes by itself.");
        }

        static void WaitForInstall()
        {
            if (request == null || !request.IsCompleted)
            {
                EditorUtility.DisplayProgressBar("Switch to URP", "Installing Universal RP package...", 0.5f);
                return;
            }

            EditorApplication.update -= WaitForInstall;
            EditorUtility.ClearProgressBar();

            if (request.Status == StatusCode.Success)
            {
                Debug.Log($"[Switch to URP] Installed {request.Result.name} {request.Result.version}. Waiting for the recompile...");
            }
            else
            {
                SessionState.EraseBool(PendingKey);
                Debug.LogError($"[Switch to URP] Couldn't install Universal RP: {request.Error?.message}. " +
                               "Install it from Window > Package Manager, then run Fantasy Game > Switch to URP again.");
            }
            request = null;
        }

        static bool IsInstalled() =>
            UnityEditor.PackageManager.PackageInfo.FindForPackageName(PackageName) != null;

        static void RunSetup()
        {
            var type = Type.GetType(SetupType);
            var method = type?.GetMethod("Run", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (method == null)
            {
                // URP is installed but the setup assembly hasn't compiled yet: let it run after the recompile.
                SessionState.SetBool(PendingKey, true);
                Debug.Log("[Switch to URP] Waiting for scripts to recompile, then the setup runs.");
                return;
            }
            method.Invoke(null, null);
        }
    }
}
