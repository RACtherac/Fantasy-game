using System;
using UnityEngine;
using UnityEngine.Audio;

namespace FantasyGame.Settings
{
    /// <summary>All the player's settings. Saved as one JSON string in PlayerPrefs.</summary>
    [Serializable]
    public class GameSettings
    {
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 0.8f;
        [Range(0f, 1f)] public float sfxVolume = 1f;

        [Tooltip("Multiplies the camera's mouse and stick speed.")]
        [Range(0.1f, 3f)] public float lookSensitivity = 1f;
        public bool invertY;
        [Range(0f, 1f)] public float cameraShake = 1f;
        [Range(50f, 100f)] public float fieldOfView = 60f;

        public bool fullscreen = true;
        [Tooltip("Width x height. 0 = the screen's own resolution.")]
        public int resolutionWidth;
        public int resolutionHeight;
        [Tooltip("-1 = the project's default quality level.")]
        public int qualityLevel = -1;
        public bool vSync = true;

        public GameSettings Clone() => (GameSettings)MemberwiseClone();
    }

    /// <summary>
    /// Keeps the settings alive across scenes (DontDestroyOnLoad), loads/saves them, and applies them
    /// to audio, screen and quality. Other scripts read <see cref="Current"/> (the camera reads sensitivity,
    /// invert Y, shake and field of view from it).
    ///
    /// There is always exactly one: if the first scene has no SettingsManager, one is made automatically when the
    /// game starts. Put one in your first scene (Main Menu) only if you want to set an Audio Mixer or defaults;
    /// it then survives every scene change. Copies in later scenes hand over their mixer and remove themselves.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class SettingsManager : MonoBehaviour
    {
        const string PrefsKey = "FantasyGame.Settings";

        public static SettingsManager Instance { get; private set; }

        /// <summary>The live settings (never null; defaults before anything is loaded).</summary>
        public static GameSettings Current => Instance != null ? Instance.settings : fallback;

        /// <summary>Raised after any setting changes.</summary>
        public static event Action Changed;

        [Tooltip("Values used the first time the game runs and by \"Reset to defaults\".")]
        public GameSettings defaults = new GameSettings();

        [Header("Audio Mixer (optional)")]
        [Tooltip("Without a mixer, Master sets the overall volume and the AudioVolume component handles music/effects.")]
        public AudioMixer mixer;
        [Tooltip("Exposed mixer parameter names (in decibels). Leave empty to skip one.")]
        public string masterParameter = "MasterVolume";
        public string musicParameter = "MusicVolume";
        public string sfxParameter = "SFXVolume";

        GameSettings settings;
        bool dirty;
        static readonly GameSettings fallback = new GameSettings();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            Changed = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] // after the first scene, so one placed there wins
        static void CreateIfMissing()
        {
            if (Instance != null) return;
            var go = new GameObject("SettingsManager");
            go.AddComponent<SettingsManager>(); // Awake makes it the instance
        }

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                // The one made at startup (or by an earlier scene) wins; give it our mixer if it has none.
                if (Instance.mixer == null && mixer != null)
                {
                    Instance.mixer = mixer;
                    Instance.masterParameter = masterParameter;
                    Instance.musicParameter = musicParameter;
                    Instance.sfxParameter = sfxParameter;
                    Instance.ApplyAudio();
                }
                Destroy(gameObject);
                return;
            }

            Instance = this;
            if (transform.parent != null) transform.SetParent(null); // DontDestroyOnLoad only works on root objects
            DontDestroyOnLoad(gameObject);
            Load();
            ApplyAll();
        }

        void Start() => ApplyAudio(); // mixers can ignore SetFloat during Awake

        void OnDestroy()
        {
            if (Instance == this)
            {
                Save();
                Instance = null;
            }
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void OnApplicationQuit() => Save();

        // ---------- Load / save ----------

        void Load()
        {
            settings = defaults.Clone();
            if (PlayerPrefs.HasKey(PrefsKey))
            {
                try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(PrefsKey), settings); }
                catch (Exception e) { Debug.LogWarning($"[Settings] Couldn't read saved settings, using defaults. {e.Message}"); }
            }
        }

        /// <summary>Writes the settings to disk if they changed. Menus call this when they close.</summary>
        public void Save()
        {
            if (!dirty || settings == null) return;
            PlayerPrefs.SetString(PrefsKey, JsonUtility.ToJson(settings));
            PlayerPrefs.Save();
            dirty = false;
        }

        public void ResetToDefaults()
        {
            settings = defaults.Clone();
            dirty = true;
            ApplyAll();
            Changed?.Invoke();
        }

        // ---------- Changing settings (used by SettingsMenuUI) ----------

        public void SetMasterVolume(float value) => Change(() => settings.masterVolume = Mathf.Clamp01(value), audio: true);
        public void SetMusicVolume(float value) => Change(() => settings.musicVolume = Mathf.Clamp01(value), audio: true);
        public void SetSfxVolume(float value) => Change(() => settings.sfxVolume = Mathf.Clamp01(value), audio: true);
        public void SetLookSensitivity(float value) => Change(() => settings.lookSensitivity = Mathf.Max(0.01f, value));
        public void SetInvertY(bool value) => Change(() => settings.invertY = value);
        public void SetCameraShake(float value) => Change(() => settings.cameraShake = Mathf.Clamp01(value));
        public void SetFieldOfView(float value) => Change(() => settings.fieldOfView = Mathf.Clamp(value, 30f, 120f));
        public void SetFullscreen(bool value) => Change(() => settings.fullscreen = value, display: true);
        public void SetVSync(bool value) => Change(() => settings.vSync = value, display: true);

        public void SetResolution(int width, int height) => Change(() =>
        {
            settings.resolutionWidth = width;
            settings.resolutionHeight = height;
        }, display: true);

        public void SetQualityLevel(int level) => Change(() => settings.qualityLevel = level, quality: true);

        void Change(Action change, bool audio = false, bool display = false, bool quality = false)
        {
            change();
            dirty = true;
            if (quality) ApplyQuality(); // quality can reset vSync, so it goes first
            if (audio) ApplyAudio();
            if (display || quality) ApplyDisplay();
            Changed?.Invoke();
        }

        // ---------- Applying ----------

        void ApplyAll()
        {
            ApplyQuality();
            ApplyAudio();
            ApplyDisplay();
        }

        void ApplyAudio()
        {
            if (mixer != null)
            {
                SetMixer(masterParameter, settings.masterVolume);
                SetMixer(musicParameter, settings.musicVolume);
                SetMixer(sfxParameter, settings.sfxVolume);
                AudioListener.volume = 1f;
            }
            else
            {
                AudioListener.volume = settings.masterVolume;
            }
        }

        void SetMixer(string parameter, float volume)
        {
            if (string.IsNullOrEmpty(parameter)) return;
            float db = volume > 0.0001f ? Mathf.Log10(volume) * 20f : -80f;
            if (!mixer.SetFloat(parameter, db))
                Debug.LogWarning($"[Settings] The mixer has no exposed parameter \"{parameter}\". Expose it, or clear the name.", this);
        }

        void ApplyQuality()
        {
            if (settings.qualityLevel >= 0 && settings.qualityLevel < QualitySettings.names.Length
                && settings.qualityLevel != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(settings.qualityLevel, true);
        }

        void ApplyDisplay()
        {
            QualitySettings.vSyncCount = settings.vSync ? 1 : 0;

            var mode = settings.fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            int width = settings.resolutionWidth, height = settings.resolutionHeight;
            if (width <= 0 || height <= 0)
            {
                width = settings.fullscreen ? Screen.currentResolution.width : Screen.width;
                height = settings.fullscreen ? Screen.currentResolution.height : Screen.height;
            }
            if (Screen.width != width || Screen.height != height || Screen.fullScreenMode != mode)
                Screen.SetResolution(width, height, mode);
        }
    }
}
