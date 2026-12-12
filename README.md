# Fantasy Game

Third-person fantasy game in Unity **6000.6.9f1**. This repo holds scripts only: no scenes, models or UI art. You build the UI yourself (Canvas, panels, TextMeshPro texts, buttons, prefabs) and drag the pieces into the UI scripts' Inspector slots.

## What's in it

| System | Scripts | What it does |
| --- | --- | --- |
| Camera | `CameraSystem/ThirdPersonCamera` | Orbits freely around the player with mouse or right stick. Scroll zooms. Walls push the camera in. While locked on, it swings round to keep the target in view. |
| Movement | `Player/PlayerController` | Camera-relative run, sprint, jump and gravity. Faces where you walk; strafes around the target while locked on. |
| Lock-on | `Combat/LockOnTargeter`, `Combat/LockOnTarget`, `Combat/Health`, `UI/LockOnMarkerUI` | Locks on to the enemy nearest the screen centre. Flick the mouse or stick left/right to switch target. Drops the lock when the target dies, gets too far away or stays out of sight. The marker follows the target. |
| Interaction | `Interaction/Interactor`, `Interaction/Pickup`, `UI/InteractPromptUI` | When the player is close to something, "Press E to pick up Silver Key" / "Press E to talk to Edda" appears. It disappears when they walk away. |
| Inventory | `Items/Inventory`, `UI/InventoryUI`, `UI/InventorySlotUI` | Picked-up items stack by id. Press **I** to open your inventory window; click a slot to see its name, description and icon. |
| Dialogue | `Dialogue/NpcDialogue`, `Dialogue/DialogueRunner`, `UI/DialogueUI`, `UI/DialogueChoiceUI` | Conversation window with choice buttons and typed-out text. A choice can require an item, take it, or give one. |
| Other UI | `UI/HealthBarUI`, `UI/NotificationUI`, `Core/CursorController` | Player health bar, "+ Silver Key" pop-ups, cursor lock. |

## Controls

| Action | Keyboard / mouse | Gamepad |
| --- | --- | --- |
| Move | WASD | Left stick |
| Look / spin camera | Mouse | Right stick |
| Zoom | Scroll wheel | |
| Sprint | Left Shift | Left stick press |
| Jump | Space | A / Cross |
| Interact / talk / pick up | E | X / Square |
| Lock on / release | Tab or middle mouse | Right stick press |
| Switch target (while locked) | Flick mouse left/right | Flick right stick |
| Inventory | I | Select / View |
| Dialogue choice | 1-9, click, or W/S + Space | D-pad + A |
| Skip typing / continue | Space or Enter | A / Cross |
| Close window / leave talk | Esc | B / Circle |

## Setting up a test scene

1. Open the folder in Unity Hub (**Add project from disk**). If Unity asks to enable the new Input System backends, click **Yes**. Or set **Edit > Project Settings > Player > Active Input Handling** to *Input System Package* or *Both*. The first time you add a TextMeshPro text, click **Import TMP Essentials**.
2. Create a new scene. Add a **Plane** for the ground.
3. **Player:** create a **Capsule**, set its tag to `Player`, and remove its Capsule Collider. Then add:
   - `Character Controller` (Center Y = 1, Height = 2), with the capsule raised so its feet sit on the ground
   - `PlayerController`, `LockOnTargeter`, `Interactor`, `Inventory`, `Health`
4. **Camera:** add `ThirdPersonCamera` to the **Main Camera**. It finds the player by the `Player` tag.
5. **Cursor:** add `CursorController` to any object.
6. **Enemies:** any object with a collider plus `LockOnTarget` and `Health`. Set **Display Name** on `LockOnTarget`.
7. **Pickups:** any object with a collider plus `Pickup`. Set **Item Id** (for example `silver_key`), **Display Name**, **Description** and optionally an **Icon** sprite. Pickups with the same id stack.
8. **People:** any object with a collider plus `NpcDialogue`. It starts with a two-line sample conversation you can edit in the Inspector.

## Hooking up the UI

Create a **Canvas** (**GameObject > UI > Canvas**; Unity adds an EventSystem with it). Put the UI scripts **on the Canvas itself** (or another object that is always active), not on the panels they show and hide. Every script finds the player by the `Player` tag, so the player slots can stay empty.

| Script | Drag in |
| --- | --- |
| `InteractPromptUI` | **Prompt**: your prompt panel. **Label**: its TMP text. Tick **Follow Target** to float the prompt over the object; otherwise it stays where you placed it. **Format** is the text, `{0}` = key, `{1}` = action. |
| `InventoryUI` | **Window**: the inventory panel. **Slot Container**: an object with a Vertical or Grid Layout Group. **Slot Prefab**: a prefab with `InventorySlotUI`. **Empty Message** and the **Details** fields (name, description, count, icon) are optional. |
| `InventorySlotUI` (on the slot prefab) | **Button**, **Name Text**, and optionally **Count Text**, **Icon** (Image) and **Selected Highlight**. |
| `DialogueUI` | **Window**: the dialogue panel. **Speaker Text**, **Body Text**, **Continue Button**, **Choice Container** (Vertical Layout Group), **Choice Prefab** (prefab with `DialogueChoiceUI`). Optional **Leave Button**. **Typing Speed** 0 = no typing effect. |
| `DialogueChoiceUI` (on the choice prefab) | **Button**, **Label**, optional **Highlight** (shown when picked with keys or gamepad). |
| `LockOnMarkerUI` | **Marker**: a RectTransform such as a reticle Image. Optional **Name Text** and **Health Fill** (an Image with Image Type = Filled); make them children of the marker so they move with it. |
| `HealthBarUI` | **Fill**: an Image with Image Type = Filled. Optional **Value Text**. |
| `NotificationUI` | **Container** (Vertical Layout Group) and **Message Prefab** (a TMP text, or a panel with one inside; add a CanvasGroup to fade it out). |

Slot, choice and message prefabs can be real prefab assets or disabled children of their container; either works as a template. Buttons are hooked up from code, so leave their OnClick lists empty. The inventory's **Toggle()** can be put on a close button's OnClick.

## Writing dialogue

`NpcDialogue.nodes` is a list. The conversation starts at node **0**.

- A node **without choices** shows *Continue* and then goes to `next`. Set `next` to -1 to end the conversation.
- A node **with choices** lists them. Each choice goes to its `nextNode`; -1 ends the conversation.
- **Requires Item Id** hides the choice unless the player carries that item. Tick **Take Required Item** to hand it over.
- **Give Item Id / Name / Description / Icon** puts an item in the player's inventory when the choice is picked.

Example: an NPC who wants a key.

| # | Text | Choices |
| --- | --- | --- |
| 0 | "Have you found my key?" | "Here it is." (requires `silver_key`, take it, next 1) · "Not yet." (next -1) |
| 1 | "Thank you! Take this." | "Thanks." (gives `healing_herb`, next -1) |

## Project layout

```
Assets/_Project/Scripts/
  Core/          GameInput (all key bindings, in code), UIState (cursor + input while windows are open), GameEvents, CursorController
  CameraSystem/  ThirdPersonCamera
  Player/        PlayerController
  Combat/        Health, LockOnTarget, LockOnTargeter
  Interaction/   IInteractable, Interactor, Pickup
  Items/         Inventory
  Dialogue/      DialogueData, NpcDialogue, DialogueRunner
  UI/            InteractPromptUI, InventoryUI, InventorySlotUI, DialogueUI, DialogueChoiceUI,
                 LockOnMarkerUI, HealthBarUI, NotificationUI, UIUtil
```

Key bindings live in `Core/GameInput.cs`. Any object can be made interactable by implementing `IInteractable`; its `Prompt` is the lower-case action ("open the gate") that follows "Press E to".
