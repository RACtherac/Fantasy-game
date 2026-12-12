using UnityEngine;
using UnityEngine.InputSystem;

namespace FantasyGame.Core
{
    /// <summary>
    /// Every input the game uses, defined in code so the project needs no .inputactions asset.
    /// Keyboard/mouse and gamepad bindings live side by side.
    /// The "Gameplay" map is switched off while a window is open (see <see cref="UIState"/>);
    /// the "UI" map stays on so windows can still be opened, closed and navigated.
    /// </summary>
    public static class GameInput
    {
        static InputActionMap gameplay;
        static InputActionMap ui;

        // --- Gameplay ---
        public static InputAction Move { get; private set; }
        public static InputAction LookMouse { get; private set; }
        public static InputAction LookStick { get; private set; }
        public static InputAction Zoom { get; private set; }
        public static InputAction Jump { get; private set; }
        public static InputAction Sprint { get; private set; }
        public static InputAction LockOn { get; private set; }
        public static InputAction Interact { get; private set; }
        public static InputAction LightAttack { get; private set; }
        public static InputAction HeavyAttack { get; private set; }
        public static InputAction Dodge { get; private set; }
        public static InputAction QuickSave { get; private set; }
        public static InputAction QuickLoad { get; private set; }

        // --- Always available ---
        public static InputAction Inventory { get; private set; }
        public static InputAction QuestLog { get; private set; }
        public static InputAction Submit { get; private set; }
        public static InputAction Cancel { get; private set; }
        public static InputAction Pause { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Initialize()
        {
            gameplay?.Dispose();
            ui?.Dispose();

            gameplay = new InputActionMap("Gameplay");

            Move = gameplay.AddAction("Move", InputActionType.Value, expectedControlLayout: "Vector2");
            Move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            Move.AddBinding("<Gamepad>/leftStick");

            LookMouse = gameplay.AddAction("LookMouse", InputActionType.Value, "<Mouse>/delta", expectedControlLayout: "Vector2");
            LookStick = gameplay.AddAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick", expectedControlLayout: "Vector2");
            Zoom = gameplay.AddAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y", expectedControlLayout: "Axis");

            Jump     = AddButton(gameplay, "Jump",     "<Keyboard>/space",     "<Gamepad>/buttonSouth");
            Sprint   = AddButton(gameplay, "Sprint",   "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
            LockOn   = AddButton(gameplay, "LockOn",   "<Mouse>/middleButton", "<Keyboard>/tab", "<Gamepad>/rightStickPress");
            Interact = AddButton(gameplay, "Interact", "<Keyboard>/e",         "<Gamepad>/buttonWest");
            LightAttack = AddButton(gameplay, "LightAttack", "<Mouse>/leftButton",  "<Gamepad>/rightShoulder");
            HeavyAttack = AddButton(gameplay, "HeavyAttack", "<Mouse>/rightButton", "<Gamepad>/rightTrigger");
            Dodge       = AddButton(gameplay, "Dodge",       "<Keyboard>/leftAlt",  "<Keyboard>/c", "<Gamepad>/buttonEast");
            QuickSave   = AddButton(gameplay, "QuickSave",   "<Keyboard>/f5");
            QuickLoad   = AddButton(gameplay, "QuickLoad",   "<Keyboard>/f9");

            ui = new InputActionMap("UI");
            Inventory = AddButton(ui, "Inventory", "<Keyboard>/i", "<Gamepad>/select");
            QuestLog  = AddButton(ui, "QuestLog",  "<Keyboard>/j", "<Gamepad>/leftShoulder");
            Submit    = AddButton(ui, "Submit",    "<Keyboard>/space", "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Gamepad>/buttonSouth");
            Cancel    = AddButton(ui, "Cancel",    "<Keyboard>/escape", "<Gamepad>/buttonEast");
            Pause     = AddButton(ui, "Pause",     "<Keyboard>/escape", "<Gamepad>/start");

            gameplay.Enable();
            ui.Enable();
        }

        public static void SetGameplayEnabled(bool enabled)
        {
            if (gameplay == null) return;
            if (enabled) gameplay.Enable();
            else gameplay.Disable();
        }

        static InputAction AddButton(InputActionMap map, string name, params string[] bindings)
        {
            var action = map.AddAction(name, InputActionType.Button);
            foreach (var path in bindings) action.AddBinding(path);
            return action;
        }
    }
}
