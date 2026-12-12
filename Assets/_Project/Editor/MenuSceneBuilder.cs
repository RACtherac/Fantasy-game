using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using FantasyGame.Saving;
using FantasyGame.Settings;
using FantasyGame.UI;

namespace FantasyGame.EditorTools
{
    /// <summary>
    /// Builds the MainMenu and Settings scenes and a PauseMenu prefab with plain placeholder UI, all wired
    /// to the menu scripts, and adds the scenes to the build's Scene List. Runs once by itself the first time
    /// the project opens (if the scenes don't exist yet); run it again any time from
    /// Fantasy Game > Build Menu Scenes (this overwrites those three files).
    /// Restyle the result freely: the scripts only care about what is dragged into their fields.
    /// </summary>
    [InitializeOnLoad]
    public static class MenuSceneBuilder
    {
        const string SceneFolder = "Assets/_Project/Scenes";
        const string PrefabFolder = "Assets/_Project/Prefabs";
        const string MainMenuPath = SceneFolder + "/MainMenu.unity";
        const string SettingsPath = SceneFolder + "/Settings.unity";
        const string PausePrefabPath = PrefabFolder + "/PauseMenu.prefab";
        const string MenuPath = "Fantasy Game/Build Menu Scenes";

        static readonly Color Backdrop = new Color(0.08f, 0.09f, 0.12f, 1f);
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
        static readonly Color Box = new Color(0.13f, 0.14f, 0.18f, 0.96f);
        static readonly Color Heading = new Color(0.95f, 0.8f, 0.45f, 1f);

        static string AutoBuildKey => "FantasyGame.MenuScenesBuilt." + Application.dataPath;

        static MenuSceneBuilder()
        {
            EditorApplication.delayCall += AutoBuild;
        }

        // ---------- Entry points ----------

        static void AutoBuild()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorPrefs.GetBool(AutoBuildKey, false)) return;
            if (File.Exists(MainMenuPath) || File.Exists(SettingsPath))
            {
                EditorPrefs.SetBool(AutoBuildKey, true); // scenes already exist (e.g. pulled from git)
                return;
            }

            if (!TmpReady())
            {
                if (SessionState.GetBool("FantasyGame.TmpPrompted", false)) return; // ask once per editor session
                SessionState.SetBool("FantasyGame.TmpPrompted", true);
                Debug.Log("[Fantasy Game] Import TMP Essentials (the window that just opened) and the menu scenes will be built.");
                AssetDatabase.importPackageCompleted -= RetryAfterImport;
                AssetDatabase.importPackageCompleted += RetryAfterImport;
                EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
                return;
            }

            if (HasDirtyScene())
            {
                Debug.Log("[Fantasy Game] Save your open scene, then use Fantasy Game > Build Menu Scenes to make the MainMenu and Settings scenes.");
                return;
            }

            EditorPrefs.SetBool(AutoBuildKey, true);
            Build(interactive: false);
        }

        static void RetryAfterImport(string packageName)
        {
            AssetDatabase.importPackageCompleted -= RetryAfterImport;
            EditorApplication.delayCall += AutoBuild;
        }

        [MenuItem(MenuPath)]
        static void BuildFromMenu()
        {
            if (!TmpReady())
            {
                if (EditorUtility.DisplayDialog("TextMeshPro needed",
                        "The menus use TextMeshPro text. Import TMP Essentials first, then run Build Menu Scenes again.",
                        "Import TMP Essentials", "Cancel"))
                    EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
                return;
            }
            if (File.Exists(MainMenuPath) || File.Exists(SettingsPath) || File.Exists(PausePrefabPath))
            {
                if (!EditorUtility.DisplayDialog("Rebuild menu scenes?",
                        $"This replaces:\n{MainMenuPath}\n{SettingsPath}\n{PausePrefabPath}\n\nAny changes you made to them will be lost.",
                        "Rebuild", "Cancel"))
                    return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build(interactive: true);
        }

        static void Build(bool interactive)
        {
            var previousSetup = EditorSceneManager.GetSceneManagerSetup()
                .Where(s => !string.IsNullOrEmpty(s.path) && File.Exists(s.path) && s.path != MainMenuPath && s.path != SettingsPath)
                .ToArray();

            EnsureFolder(SceneFolder);
            EnsureFolder(PrefabFolder);

            BuildPausePrefab();
            BuildMainMenuScene();
            BuildSettingsScene();
            AddScenesToBuild();

            if (previousSetup.Length > 0 && previousSetup.Any(s => s.isActive))
                EditorSceneManager.RestoreSceneManagerSetup(previousSetup);
            else
                EditorSceneManager.OpenScene(MainMenuPath);

            AssetDatabase.SaveAssets();
            Debug.Log($"[Fantasy Game] Built {MainMenuPath}, {SettingsPath} and {PausePrefabPath}.");
            if (interactive)
                EditorUtility.DisplayDialog("Menu scenes built",
                    "MainMenu and Settings are in Assets/_Project/Scenes and in the build's Scene List.\n\n" +
                    "Drag Assets/_Project/Prefabs/PauseMenu into your game scene for the pause menu.\n\n" +
                    "Play loads the scene named in MainMenuUI > Game Scene (\"Game\" unless you already had one in the Scene List).",
                    "OK");
        }

        // ---------- Scenes ----------

        static void BuildMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateEventSystem();
            new GameObject("SettingsManager", typeof(SettingsManager));

            var canvas = CreateCanvas("Main Menu Canvas", 0);
            Stretch(AddImage(NewUI("Background", canvas.transform), Backdrop).gameObject);

            var title = AddText(canvas.transform, "Title", "Fantasy Game", 110, TextAlignmentOptions.Center);
            title.color = Heading;
            var titleRect = title.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.anchoredPosition = new Vector2(0f, -170f);
            titleRect.sizeDelta = new Vector2(1400f, 160f);

            var buttons = NewUI("Menu Buttons", canvas.transform);
            var buttonsRect = (RectTransform)buttons.transform;
            buttonsRect.anchorMin = buttonsRect.anchorMax = new Vector2(0.5f, 0.45f);
            buttonsRect.sizeDelta = new Vector2(420f, 440f);
            var layout = buttons.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var menu = canvas.gameObject.AddComponent<MainMenuUI>();
            menu.continueButton = CreateButton(buttons.transform, "Continue");
            menu.playButton = CreateButton(buttons.transform, "New Game");
            menu.loadButton = CreateButton(buttons.transform, "Load Game");
            menu.settingsButton = CreateButton(buttons.transform, "Settings");
            menu.quitButton = CreateButton(buttons.transform, "Quit");
            menu.gameScene = GuessGameScene();
            menu.settingsScene = "Settings";

            var loadSlots = canvas.gameObject.AddComponent<SaveSlotsUI>();
            BuildSaveSlotsPanel(canvas.transform, loadSlots, buttons, Color.clear);
            menu.loadSlots = loadSlots;

            EditorSceneManager.SaveScene(scene, MainMenuPath);
        }

        static void BuildSettingsScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            CreateCamera();
            CreateEventSystem();

            var canvas = CreateCanvas("Settings Canvas", 0);
            Stretch(AddImage(NewUI("Background", canvas.transform), Backdrop).gameObject);

            var settings = canvas.gameObject.AddComponent<SettingsMenuUI>();
            BuildSettingsBox(canvas.transform, settings);
            settings.panel = null; // this whole scene is the settings screen
            settings.backScene = "";

            EditorSceneManager.SaveScene(scene, SettingsPath);
        }

        static void BuildPausePrefab()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); // scratch scene, not saved

            var canvas = CreateCanvas("PauseMenu", 100);
            var root = canvas.gameObject;
            var pause = root.AddComponent<PauseMenuUI>();
            var settings = root.AddComponent<SettingsMenuUI>();

            // Pause panel
            var pausePanel = Stretch(AddImage(NewUI("Pause Panel", root.transform), Dim).gameObject);
            var box = AddImage(NewUI("Pause Box", pausePanel.transform), Box);
            var boxRect = box.rectTransform;
            boxRect.anchorMin = boxRect.anchorMax = new Vector2(0.5f, 0.5f);
            boxRect.sizeDelta = new Vector2(520f, 720f);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(50, 50, 40, 40);
            layout.spacing = 18f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = AddText(box.transform, "Title", "Paused", 64, TextAlignmentOptions.Center);
            title.color = Heading;
            Prefer(title.gameObject, -1f, 90f);
            pause.resumeButton = CreateButton(box.transform, "Resume");
            pause.saveButton = CreateButton(box.transform, "Save Game");
            pause.loadButton = CreateButton(box.transform, "Load Game");
            pause.settingsButton = CreateButton(box.transform, "Settings");
            pause.mainMenuButton = CreateButton(box.transform, "Main Menu");
            pause.quitButton = CreateButton(box.transform, "Quit");
            pause.pausePanel = pausePanel;
            pause.mainMenuScene = "MainMenu";

            // Settings panel (same layout as the Settings scene)
            var settingsPanel = Stretch(AddImage(NewUI("Settings Panel", root.transform), Dim).gameObject);
            BuildSettingsBox(settingsPanel.transform, settings);
            settings.panel = settingsPanel;
            settings.showOnBack = pausePanel;
            pause.settingsMenu = settings;

            var saveSlots = root.AddComponent<SaveSlotsUI>();
            BuildSaveSlotsPanel(root.transform, saveSlots, pausePanel, Dim);
            pause.saveSlots = saveSlots;
            root.AddComponent<QuickSave>(); // F5 / F9

            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, PausePrefabPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>The settings box: title, Audio / Controls / Display rows, and Reset + Back buttons.</summary>
        static void BuildSettingsBox(Transform parent, SettingsMenuUI ui)
        {
            var box = AddImage(NewUI("Settings Box", parent), Box);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1000f, 1000f);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(50, 50, 30, 30);
            layout.spacing = 6f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = AddText(box.transform, "Title", "Settings", 60, TextAlignmentOptions.Center);
            title.color = Heading;
            Prefer(title.gameObject, -1f, 80f);

            Section(box.transform, "Audio");
            ui.masterVolume = SliderRow(box.transform, "Master Volume", out ui.masterVolumeValue);
            ui.musicVolume = SliderRow(box.transform, "Music Volume", out ui.musicVolumeValue);
            ui.sfxVolume = SliderRow(box.transform, "Effects Volume", out ui.sfxVolumeValue);

            Section(box.transform, "Controls");
            ui.lookSensitivity = SliderRow(box.transform, "Camera Sensitivity", out ui.lookSensitivityValue);
            ui.invertY = ToggleRow(box.transform, "Invert Camera Y");
            ui.cameraShake = SliderRow(box.transform, "Camera Shake", out ui.cameraShakeValue);
            ui.fieldOfView = SliderRow(box.transform, "Field of View", out ui.fieldOfViewValue);

            Section(box.transform, "Display");
            ui.fullscreen = ToggleRow(box.transform, "Fullscreen");
            ui.resolution = DropdownRow(box.transform, "Resolution");
            ui.quality = DropdownRow(box.transform, "Quality");
            ui.vSync = ToggleRow(box.transform, "V-Sync");

            var buttons = NewUI("Buttons", box.transform);
            Prefer(buttons, -1f, 90f);
            var row = buttons.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 30f;
            row.padding = new RectOffset(0, 0, 20, 0);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            ui.resetButton = CreateButton(buttons.transform, "Reset to Defaults", 320f);
            ui.backButton = CreateButton(buttons.transform, "Back", 320f);

            ui.firstSelected = ui.masterVolume;
        }


        /// <summary>The save / load panel: title, three slots, a quick-save slot (load only) and Back.</summary>
        static void BuildSaveSlotsPanel(Transform parent, SaveSlotsUI ui, GameObject showOnBack, Color backdrop)
        {
            var panel = Stretch(AddImage(NewUI("Save Slots Panel", parent), backdrop).gameObject);
            var box = AddImage(NewUI("Save Slots Box", panel.transform), Box);
            var rect = box.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(1000f, 760f);
            var layout = box.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(50, 50, 30, 30);
            layout.spacing = 14f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var title = AddText(box.transform, "Title", "Save Game", 60, TextAlignmentOptions.Center);
            title.color = Heading;
            Prefer(title.gameObject, -1f, 80f);
            ui.titleText = title;

            for (int i = 0; i < 3; i++) ui.slots.Add(SlotRow(box.transform, $"Slot {i + 1}"));
            ui.quickSaveSlot = SlotRow(box.transform, "Quick Save");

            var buttons = NewUI("Buttons", box.transform);
            Prefer(buttons, -1f, 84f);
            var row = buttons.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(0, 0, 20, 0);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            ui.backButton = CreateButton(buttons.transform, "Back", 320f);

            ui.panel = panel;
            ui.showOnBack = showOnBack;
            panel.SetActive(false);
        }

        static SaveSlotUI SlotRow(Transform parent, string label)
        {
            var row = NewUI(label + " Row", parent);
            Prefer(row, -1f, 90f);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 16f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var slot = row.AddComponent<SaveSlotUI>();
            slot.button = CreateButton(row.transform, label, 700f);
            Prefer(slot.button.gameObject, 700f, 90f);

            var titleText = slot.button.GetComponentInChildren<TMP_Text>(true);
            titleText.alignment = TextAlignmentOptions.TopLeft;
            Inset(titleText.rectTransform, 20f, 10f);
            slot.titleText = titleText;

            var detail = AddText(slot.button.transform, "Detail", "Empty", 24, TextAlignmentOptions.BottomLeft);
            detail.color = new Color(0.3f, 0.3f, 0.34f, 1f);
            Inset(detail.rectTransform, 20f, 10f);
            slot.detailText = detail;

            slot.deleteButton = CreateButton(row.transform, "Delete", 180f);
            Prefer(slot.deleteButton.gameObject, 180f, 90f);
            return slot;
        }

        static void Inset(RectTransform rect, float x, float y)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(x, y);
            rect.offsetMax = new Vector2(-x, -y);
        }
        // ---------- Rows ----------

        static void Section(Transform parent, string label)
        {
            var text = AddText(parent, label + " Heading", label, 34, TextAlignmentOptions.BottomLeft);
            text.color = Heading;
            Prefer(text.gameObject, -1f, 56f);
        }

        static GameObject Row(Transform parent, string label)
        {
            var row = NewUI(label + " Row", parent);
            Prefer(row, -1f, 52f);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 20f;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var text = AddText(row.transform, "Label", label, 28, TextAlignmentOptions.Left);
            text.rectTransform.sizeDelta = new Vector2(320f, 52f);
            Prefer(text.gameObject, 320f, 52f);
            return row;
        }

        static Slider SliderRow(Transform parent, string label, out TMP_Text value)
        {
            var row = Row(parent, label);
            var go = DefaultControls.CreateSlider(UiResources);
            go.name = label + " Slider";
            go.transform.SetParent(row.transform, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(440f, 24f);
            Prefer(go, 440f, 24f);

            value = AddText(row.transform, "Value", "100%", 28, TextAlignmentOptions.Right);
            value.rectTransform.sizeDelta = new Vector2(110f, 52f);
            Prefer(value.gameObject, 110f, 52f);
            return go.GetComponent<Slider>();
        }

        static Toggle ToggleRow(Transform parent, string label)
        {
            var row = Row(parent, label);
            var go = DefaultControls.CreateToggle(UiResources);
            go.name = label + " Toggle";
            go.transform.SetParent(row.transform, false);
            var legacyLabel = go.transform.Find("Label"); // DefaultControls adds a legacy Text label; the row has its own
            if (legacyLabel != null) Object.DestroyImmediate(legacyLabel.gameObject);
            ((RectTransform)go.transform).sizeDelta = new Vector2(440f, 32f);
            Prefer(go, 440f, 32f);
            var background = go.transform.Find("Background") as RectTransform;
            if (background != null)
            {
                background.anchorMin = background.anchorMax = new Vector2(0f, 0.5f);
                background.pivot = new Vector2(0f, 0.5f);
                background.anchoredPosition = Vector2.zero;
                background.sizeDelta = new Vector2(32f, 32f);
            }
            return go.GetComponent<Toggle>();
        }

        static TMP_Dropdown DropdownRow(Transform parent, string label)
        {
            var row = Row(parent, label);
            var go = TMP_DefaultControls.CreateDropdown(TmpResources);
            go.name = label + " Dropdown";
            go.transform.SetParent(row.transform, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(440f, 40f);
            Prefer(go, 440f, 40f);
            foreach (var text in go.GetComponentsInChildren<TMP_Text>(true))
            {
                text.font = DefaultFont;
                text.fontSize = 24;
            }
            return go.GetComponent<TMP_Dropdown>();
        }

        // ---------- Building blocks ----------

        static Button CreateButton(Transform parent, string label, float width = 420f)
        {
            var go = TMP_DefaultControls.CreateButton(TmpResources);
            go.name = label + " Button";
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, 64f);
            Prefer(go, width, 64f);
            var text = go.GetComponentInChildren<TMP_Text>(true);
            if (text != null)
            {
                text.text = label;
                text.font = DefaultFont;
                text.fontSize = 32;
                text.color = new Color(0.12f, 0.12f, 0.14f, 1f);
            }
            return go.GetComponent<Button>();
        }

        static Canvas CreateCanvas(string name, int sortingOrder)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.layer = LayerMask.NameToLayer("UI");
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        static void CreateCamera()
        {
            var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            go.tag = "MainCamera";
            var cam = go.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Backdrop;
        }

        static void CreateEventSystem() =>
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

        static GameObject NewUI(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);
            return go;
        }

        static Image AddImage(GameObject go, Color color)
        {
            var image = go.AddComponent<Image>();
            image.color = color;
            return image;
        }

        static GameObject Stretch(GameObject go)
        {
            var rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go;
        }

        static TMP_Text AddText(Transform parent, string name, string value, float size, TextAlignmentOptions alignment)
        {
            var go = NewUI(name, parent);
            var text = go.AddComponent<TextMeshProUGUI>();
            text.font = DefaultFont;
            text.text = value;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        static void Prefer(GameObject go, float width, float height)
        {
            var element = go.GetComponent<LayoutElement>();
            if (element == null) element = go.AddComponent<LayoutElement>();
            if (width >= 0f) element.preferredWidth = width;
            if (height >= 0f) element.preferredHeight = height;
        }

        // ---------- Project ----------

        static void AddScenesToBuild()
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == MainMenuPath || s.path == SettingsPath);
            scenes.Insert(0, new EditorBuildSettingsScene(MainMenuPath, true)); // first = the scene the game starts in
            scenes.Insert(1, new EditorBuildSettingsScene(SettingsPath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        /// <summary>The first other scene already in the Scene List, else "Game".</summary>
        static string GuessGameScene()
        {
            foreach (var scene in EditorBuildSettings.scenes)
            {
                if (scene.path == MainMenuPath || scene.path == SettingsPath || string.IsNullOrEmpty(scene.path)) continue;
                return Path.GetFileNameWithoutExtension(scene.path);
            }
            return "Game";
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static bool HasDirtyScene()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty) return true;
            }
            return false;
        }

        static bool TmpReady()
        {
            var settings = Resources.Load<TMP_Settings>("TMP Settings");
            return settings != null && TMP_Settings.defaultFontAsset != null;
        }

        static TMP_FontAsset DefaultFont => TMP_Settings.defaultFontAsset;

        static DefaultControls.Resources UiResources => new DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };

        static TMP_DefaultControls.Resources TmpResources => new TMP_DefaultControls.Resources
        {
            standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
            background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
            inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
            knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
            checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
            dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
            mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd"),
        };
    }
}
