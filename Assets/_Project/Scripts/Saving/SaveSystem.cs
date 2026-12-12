using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using FantasyGame.CameraSystem;
using FantasyGame.Combat;
using FantasyGame.Core;
using FantasyGame.Dialogue;
using FantasyGame.Items;
using FantasyGame.Player;
using FantasyGame.Quests;

namespace FantasyGame.Saving
{
    /// <summary>
    /// Saves and loads the game as JSON files, one per slot, in
    /// <c>Application.persistentDataPath/Saves</c> (on Windows: %USERPROFILE%\AppData\LocalLow\&lt;company&gt;\&lt;product&gt;\Saves).
    ///
    /// A save holds: the scene, the player's position, facing and health, the inventory, quest progress,
    /// and world changes (pickups taken, enemies killed for good, one-time levers/areas used).
    /// Loading opens the saved scene and puts all of that back.
    ///
    /// Slots are just names: "slot1", "slot2"... for the save menu, <see cref="QuickSlot"/> for F5/F9.
    /// Your own scripts can add data through <see cref="Capturing"/> and read it back in <see cref="Restored"/>.
    /// </summary>
    public static class SaveSystem
    {
        public const int FormatVersion = 1;
        public const string QuickSlot = "quicksave";

        /// <summary>Folder the save files are in.</summary>
        public static string Folder => Path.Combine(Application.persistentDataPath, "Saves");

        /// <summary>Raised while saving, before writing: add your own values with SaveData.SetCustom.</summary>
        public static event Action<SaveData> Capturing;
        /// <summary>Raised after a save has been put back into the loaded scene: read your values with GetCustom.</summary>
        public static event Action<SaveData> Restored;
        /// <summary>Raised after a successful save, with the slot name.</summary>
        public static event Action<string> Saved;

        /// <summary>Seconds played this play-through (carried over from the loaded save).</summary>
        public static float PlayTime => playTimeBefore + (Time.unscaledTime - sessionStart);

        static SaveData pending;
        static float playTimeBefore;
        static float sessionStart;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Initialize()
        {
            pending = null;
            playTimeBefore = 0f;
            sessionStart = 0f;
            Capturing = null;
            Restored = null;
            Saved = null;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // ---------- Slots ----------

        public static string PathFor(string slot) => Path.Combine(Folder, slot + ".json");

        public static bool Exists(string slot) => !string.IsNullOrEmpty(slot) && File.Exists(PathFor(slot));

        /// <summary>Reads a save without loading it (for showing slot details). Null if empty or broken.</summary>
        public static SaveData Peek(string slot)
        {
            if (!Exists(slot)) return null;
            try
            {
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFor(slot)));
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Save] Couldn't read {PathFor(slot)}: {e.Message}");
                return null;
            }
        }

        /// <summary>The slot that was saved most recently, or null if there are no saves.</summary>
        public static string MostRecentSlot()
        {
            if (!Directory.Exists(Folder)) return null;
            return Directory.GetFiles(Folder, "*.json")
                .OrderByDescending(f => File.GetLastWriteTimeUtc(f))
                .Select(f => Path.GetFileNameWithoutExtension(f))
                .FirstOrDefault();
        }

        public static bool HasAnySave() => MostRecentSlot() != null;

        public static void Delete(string slot)
        {
            if (Exists(slot)) File.Delete(PathFor(slot));
        }

        // ---------- New game ----------

        /// <summary>Starts a fresh play-through: forgets world changes and play time. Call before loading the first level.</summary>
        public static void NewGame()
        {
            pending = null;
            WorldState.Clear();
            playTimeBefore = 0f;
            sessionStart = Time.unscaledTime;
        }

        // ---------- Saving ----------

        /// <summary>False (with a reason to show the player) when the game can't be saved right now.</summary>
        public static bool CanSave(out string reason)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null) { reason = "Nothing to save here."; return false; }
            var health = player.GetComponent<Health>();
            if (health != null && health.IsDead) { reason = "Can't save while dead."; return false; }
            if (DialogueRunner.IsActive) { reason = "Can't save during a conversation."; return false; }
            reason = null;
            return true;
        }

        /// <summary>Saves the current game into a slot. Shows "Game saved" or the reason it failed.</summary>
        public static bool Save(string slot)
        {
            if (!CanSave(out string reason))
            {
                GameEvents.Notify(reason);
                return false;
            }

            try
            {
                var data = Capture();
                Directory.CreateDirectory(Folder);
                string path = PathFor(slot);
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true)); // write fully first, so a crash can't leave half a file
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);

                GameEvents.Notify("Game saved");
                Saved?.Invoke(slot);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Saving to \"{slot}\" failed: {e}");
                GameEvents.Notify("Save failed");
                return false;
            }
        }

        static SaveData Capture()
        {
            var data = new SaveData
            {
                savedAt = DateTime.Now.ToString("o"),
                playTime = PlayTime,
                scene = SceneManager.GetActiveScene().name,
            };

            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                data.player.saved = true;
                data.player.position = player.transform.position;
                data.player.yaw = player.transform.eulerAngles.y;
                var health = player.GetComponent<Health>();
                data.player.health = health != null ? health.Current : 0f;

                var inventory = player.GetComponent<Inventory>();
                if (inventory != null)
                    foreach (var stack in inventory.items)
                        data.items.Add(new ItemSave { id = stack.id, displayName = stack.displayName, description = stack.description, count = stack.count });
            }

            var quests = QuestLog.Instance;
            if (quests != null)
            {
                foreach (var (id, state, counts) in quests.CaptureState())
                    data.quests.Add(new QuestSave { id = id, state = state, counts = counts });
                data.trackedQuest = quests.Tracked != null ? quests.Tracked.Definition.id : null;
            }

            WorldState.WriteTo(data);
            Capturing?.Invoke(data);
            return data;
        }

        // ---------- Loading ----------

        /// <summary>Loads a slot: opens its scene and restores the game there. False if the slot is empty or unreadable.</summary>
        public static bool Load(string slot)
        {
            var data = Peek(slot);
            if (data == null)
            {
                GameEvents.Notify("No save to load");
                return false;
            }
            if (!SceneLoader.CanLoad(data.scene))
            {
                Debug.LogError($"[Save] The save is in scene \"{data.scene}\", which isn't in the build's Scene List.");
                GameEvents.Notify("Load failed");
                return false;
            }

            WorldState.ReadFrom(data); // before the scene loads, so taken pickups never appear
            playTimeBefore = data.playTime;
            sessionStart = Time.unscaledTime;
            pending = data;
            SceneLoader.Load(data.scene); // always reloads, even the same scene, for a clean start
            return true;
        }

        // Runs after the scene's Awake/OnEnable, before Start.
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (pending == null || mode != LoadSceneMode.Single) return;
            var data = pending;
            pending = null;
            if (scene.name != data.scene) return;

            try
            {
                Apply(data);
                Restored?.Invoke(data);
                GameEvents.Notify("Game loaded");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Save] Restoring the save failed: {e}");
            }
        }

        static void Apply(SaveData data)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null && data.player.saved)
            {
                var rotation = Quaternion.Euler(0f, data.player.yaw, 0f);
                var controller = player.GetComponent<PlayerController>();
                if (controller != null) controller.Teleport(data.player.position, rotation);
                else player.transform.SetPositionAndRotation(data.player.position, rotation);

                var health = player.GetComponent<Health>();
                if (health != null) health.SetCurrent(data.player.health);

                var inventory = player.GetComponent<Inventory>();
                if (inventory != null)
                    inventory.SetAll(data.items.Select(i => new ItemStack
                    {
                        id = i.id, displayName = i.displayName, description = i.description, count = i.count,
                    }).ToList());

                var cameraRig = UnityEngine.Object.FindFirstObjectByType<ThirdPersonCamera>();
                if (cameraRig != null) cameraRig.SnapTo(data.player.yaw, 15f);
            }

            var quests = QuestLog.Instance;
            if (quests != null)
                quests.RestoreState(data.quests.Select(q => (q.id, q.state, q.counts)), data.trackedQuest);
        }
    }
}
