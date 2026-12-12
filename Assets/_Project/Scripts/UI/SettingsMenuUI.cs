using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using FantasyGame.Core;
using FantasyGame.Settings;

namespace FantasyGame.UI
{
    /// <summary>
    /// A settings screen. The same script works in two ways:
    ///
    /// 1. As its own scene (the Settings scene): leave <see cref="panel"/> empty. Back loads
    ///    <see cref="backScene"/>, or the scene you came from.
    /// 2. As a panel inside another scene (pause menu, main menu): drag the settings panel into
    ///    <see cref="panel"/>. Back hides it and shows <see cref="showOnBack"/> (e.g. the pause panel) again.
    ///
    /// Every control is optional: drag in only the sliders, toggles and dropdowns your layout has.
    /// Slider ranges and dropdown options are set from code. Changes apply at once and are saved when
    /// the screen closes. Values live in the SettingsManager, which survives scene changes.
    /// Put this on an object that stays active (the Canvas), not on the panel it shows and hides.
    /// </summary>
    public class SettingsMenuUI : MonoBehaviour
    {
        [Header("Show / hide (leave Panel empty when this is the Settings scene)")]
        [Tooltip("The settings panel. Empty = this whole scene is the settings screen.")]
        public GameObject panel;
        [Tooltip("Shown again when Back hides the panel (the pause or main menu panel).")]
        public GameObject showOnBack;
        [Tooltip("Settings scene only: scene Back loads. Empty = the scene you came from (or MainMenu).")]
        public string backScene = "";
        [Tooltip("Esc / B goes back.")]
        public bool escapeGoesBack = true;
        [Tooltip("Selected when the screen opens, so a gamepad can navigate (e.g. the first slider).")]
        public Selectable firstSelected;

        [Header("Audio")]
        public Slider masterVolume;
        public TMP_Text masterVolumeValue;
        public Slider musicVolume;
        public TMP_Text musicVolumeValue;
        public Slider sfxVolume;
        public TMP_Text sfxVolumeValue;

        [Header("Controls")]
        public Slider lookSensitivity;
        public TMP_Text lookSensitivityValue;
        public Toggle invertY;
        public Slider cameraShake;
        public TMP_Text cameraShakeValue;
        public Slider fieldOfView;
        public TMP_Text fieldOfViewValue;

        [Header("Display")]
        public Toggle fullscreen;
        public TMP_Dropdown resolution;
        public TMP_Dropdown quality;
        public Toggle vSync;

        [Header("Buttons")]
        public Button resetButton;
        public Button backButton;

        /// <summary>Raised when Back is used (after the panel is hidden).</summary>
        public event Action Closed;

        public bool IsOpen { get; private set; }
        bool IsStandaloneScene => panel == null;

        readonly List<Vector2Int> resolutions = new List<Vector2Int>();
        readonly object uiKey = new object();
        bool hooked;

        void Start()
        {
            UIUtil.EnsureEventSystem();
            Hook();
            if (IsStandaloneScene) Open(); // the Settings scene: open straight away (in Start, after the scene-load cursor reset)
            else if (!IsOpen) UIUtil.SetVisible(panel, this, false);
        }

        void OnDisable()
        {
            if (IsOpen && UIState.IsOpen(uiKey)) UIState.Pop(uiKey);
            SettingsManager.Instance?.Save();
        }

        void OnEnable()
        {
            if (IsOpen) UIState.Push(uiKey);
            SettingsManager.Changed += Refresh;
        }

        void OnDestroy() => SettingsManager.Changed -= Refresh;

        void Update()
        {
            if (!IsOpen) return;
            if (escapeGoesBack && GameInput.Cancel.WasPressedThisFrame()) Back();
        }

        // ---------- Open / close ----------

        /// <summary>Shows the settings. Hook a "Settings" button's OnClick here, or call it from code.</summary>
        public void Open()
        {
            Hook();
            IsOpen = true;
            if (!IsStandaloneScene)
            {
                UIUtil.SetVisible(panel, this, true);
                if (showOnBack != null && showOnBack != panel) showOnBack.SetActive(false);
            }
            UIState.Push(uiKey);
            Refresh();
            if (firstSelected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        /// <summary>Leaves the settings: hides the panel, or in the Settings scene loads the previous scene.</summary>
        public void Back()
        {
            if (!IsOpen) return;
            SettingsManager.Instance?.Save();

            if (IsStandaloneScene)
            {
                string target = !string.IsNullOrEmpty(backScene) ? backScene
                    : SceneLoader.CanLoad(SceneLoader.PreviousScene) ? SceneLoader.PreviousScene
                    : "MainMenu";
                SceneLoader.Load(target);
                return;
            }

            IsOpen = false;
            UIUtil.SetVisible(panel, this, false);
            UIState.Pop(uiKey);
            if (showOnBack != null) showOnBack.SetActive(true);
            Closed?.Invoke();
        }

        public void ResetToDefaults() => SettingsManager.Instance?.ResetToDefaults();

        // ---------- Controls ----------

        void Hook()
        {
            if (hooked) return;
            hooked = true;

            SetupSlider(masterVolume, 0f, 1f, false, v => Manager?.SetMasterVolume(v));
            SetupSlider(musicVolume, 0f, 1f, false, v => Manager?.SetMusicVolume(v));
            SetupSlider(sfxVolume, 0f, 1f, false, v => Manager?.SetSfxVolume(v));
            SetupSlider(lookSensitivity, 0.1f, 3f, false, v => Manager?.SetLookSensitivity(v));
            SetupSlider(cameraShake, 0f, 1f, false, v => Manager?.SetCameraShake(v));
            SetupSlider(fieldOfView, 50f, 100f, true, v => Manager?.SetFieldOfView(v));

            if (invertY != null) invertY.onValueChanged.AddListener(v => Manager?.SetInvertY(v));
            if (fullscreen != null) fullscreen.onValueChanged.AddListener(v => Manager?.SetFullscreen(v));
            if (vSync != null) vSync.onValueChanged.AddListener(v => Manager?.SetVSync(v));

            if (resolution != null)
            {
                resolutions.Clear();
                var options = new List<string>();
                foreach (var r in Screen.resolutions)
                {
                    var size = new Vector2Int(r.width, r.height);
                    if (resolutions.Contains(size)) continue; // the same size at several refresh rates
                    resolutions.Add(size);
                    options.Add($"{r.width} x {r.height}");
                }
                if (resolutions.Count == 0) // e.g. in the editor on some platforms
                {
                    resolutions.Add(new Vector2Int(Screen.width, Screen.height));
                    options.Add($"{Screen.width} x {Screen.height}");
                }
                resolution.ClearOptions();
                resolution.AddOptions(options);
                resolution.onValueChanged.AddListener(i =>
                {
                    if (i >= 0 && i < resolutions.Count) Manager?.SetResolution(resolutions[i].x, resolutions[i].y);
                });
            }

            if (quality != null)
            {
                quality.ClearOptions();
                quality.AddOptions(new List<string>(QualitySettings.names));
                quality.onValueChanged.AddListener(i => Manager?.SetQualityLevel(i));
            }

            if (resetButton != null) resetButton.onClick.AddListener(ResetToDefaults);
            if (backButton != null) backButton.onClick.AddListener(Back);
        }

        static SettingsManager Manager => SettingsManager.Instance;

        static void SetupSlider(Slider slider, float min, float max, bool wholeNumbers, Action<float> onChange)
        {
            if (slider == null) return;
            slider.minValue = min;
            slider.maxValue = max;
            slider.wholeNumbers = wholeNumbers;
            slider.onValueChanged.AddListener(v => onChange(v));
        }

        /// <summary>Puts the current settings into every control (without triggering their events).</summary>
        void Refresh()
        {
            if (!hooked) return;
            var s = SettingsManager.Current;

            Show(masterVolume, masterVolumeValue, s.masterVolume, Percent(s.masterVolume));
            Show(musicVolume, musicVolumeValue, s.musicVolume, Percent(s.musicVolume));
            Show(sfxVolume, sfxVolumeValue, s.sfxVolume, Percent(s.sfxVolume));
            Show(lookSensitivity, lookSensitivityValue, s.lookSensitivity, s.lookSensitivity.ToString("0.0") + "x");
            Show(cameraShake, cameraShakeValue, s.cameraShake, Percent(s.cameraShake));
            Show(fieldOfView, fieldOfViewValue, s.fieldOfView, Mathf.RoundToInt(s.fieldOfView).ToString());

            if (invertY != null) invertY.SetIsOnWithoutNotify(s.invertY);
            if (fullscreen != null) fullscreen.SetIsOnWithoutNotify(s.fullscreen);
            if (vSync != null) vSync.SetIsOnWithoutNotify(s.vSync);

            if (resolution != null && resolutions.Count > 0)
            {
                int w = s.resolutionWidth > 0 ? s.resolutionWidth : Screen.width;
                int h = s.resolutionHeight > 0 ? s.resolutionHeight : Screen.height;
                int index = resolutions.IndexOf(new Vector2Int(w, h));
                if (index < 0) index = resolutions.Count - 1; // largest
                resolution.SetValueWithoutNotify(index);
                resolution.RefreshShownValue();
            }

            if (quality != null)
            {
                quality.SetValueWithoutNotify(QualitySettings.GetQualityLevel());
                quality.RefreshShownValue();
            }
        }

        static void Show(Slider slider, TMP_Text label, float value, string text)
        {
            if (slider != null) slider.SetValueWithoutNotify(value);
            if (label != null) label.text = text;
        }

        static string Percent(float value) => Mathf.RoundToInt(value * 100f) + "%";
    }
}
