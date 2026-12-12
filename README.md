# Fantasy Game

Third-person fantasy game in Unity **6000.6.9f1**. This repo holds scripts only. There are no scenes, models or UI assets yet. All UI is drawn from code with IMGUI (`OnGUI`), so nothing needs to be imported to see it.

## What's in it

| System | Scripts | What it does |
| --- | --- | --- |
| Camera | `CameraSystem/ThirdPersonCamera` | Orbits freely around the player with mouse or right stick. Scroll zooms. Walls push the camera in. While locked on, it swings round to keep the target in view. |
| Movement | `Player/PlayerController` | Camera-relative run, sprint, jump and gravity. Faces where you walk; strafes around the target while locked on. |
| Lock-on | `Combat/LockOnTargeter`, `Combat/LockOnTarget`, `Combat/Health` | Locks on to the enemy nearest the screen centre. Flick the mouse or stick left/right to switch target. Drops the lock when the target dies, gets too far away or stays out of sight. |
| Interaction | `Interaction/Interactor`, `Interaction/Pickup` | Press **E** near a pickup or a person. The on-screen prompt says what will happen. |
| Inventory | `Items/Inventory`, `UI/InventoryWindow` | Picked-up items stack by id. Press **I** to list them and read their descriptions. |
| Dialogue | `Dialogue/NpcDialogue`, `Dialogue/DialogueRunner`, `UI/DialogueWindow` | Conversation box with choices. A choice can require an item, take it, or give one. |
| HUD | `UI/GameHUD`, `UI/HudStyle` | Interact prompt, pick-up messages, lock-on marker with enemy health, player health. |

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
| Close window / leave talk | Esc | B / Circle |

## Setting up a test scene

1. Open the folder in Unity Hub (**Add project from disk**). If Unity asks to enable the new Input System backends, click **Yes**. Or set **Edit > Project Settings > Player > Active Input Handling** to *Input System Package* or *Both*.
2. Create a new scene. Add a **Plane** for the ground.
3. **Player:** create a **Capsule**, set its tag to `Player`, and remove its Capsule Collider. Then add:
   - `Character Controller` (Center Y = 1, Height = 2), with the capsule raised so its feet sit on the ground
   - `PlayerController`, `LockOnTargeter`, `Interactor`, `Inventory`, `Health`
4. **Camera:** add `ThirdPersonCamera` to the **Main Camera**. It finds the player by the `Player` tag.
5. **UI:** create an empty object called `UI` and add `GameHUD`. That also adds `InventoryWindow` and `DialogueWindow`.
6. **Enemies:** any object with a collider plus `LockOnTarget` and `Health`. Set **Display Name** on `LockOnTarget`.
7. **Pickups:** any object with a collider plus `Pickup`. Set **Item Id** (for example `silver_key`), **Display Name** and **Description**. Pickups with the same id stack.
8. **People:** any object with a collider plus `NpcDialogue`. It starts with a two-line sample conversation you can edit in the Inspector.

## Writing dialogue

`NpcDialogue.nodes` is a list. The conversation starts at node **0**.

- A node **without choices** shows *Continue* and then goes to `next`. Set `next` to -1 to end the conversation.
- A node **with choices** lists them. Each choice goes to its `nextNode`; -1 ends the conversation.
- **Requires Item Id** hides the choice unless the player carries that item. Tick **Take Required Item** to hand it over.
- **Give Item Id / Name / Description** puts an item in the player's inventory when the choice is picked.

Example: an NPC who wants a key.

| # | Text | Choices |
| --- | --- | --- |
| 0 | "Have you found my key?" | "Here it is." (requires `silver_key`, take it, next 1) · "Not yet." (next -1) |
| 1 | "Thank you! Take this." | "Thanks." (gives `healing_herb`, next -1) |

## Project layout

```
Assets/_Project/Scripts/
  Core/          GameInput (all key bindings, in code), UIState (cursor + input while windows are open), GameEvents
  CameraSystem/  ThirdPersonCamera
  Player/        PlayerController
  Combat/        Health, LockOnTarget, LockOnTargeter
  Interaction/   IInteractable, Interactor, Pickup
  Items/         Inventory
  Dialogue/      DialogueData, NpcDialogue, DialogueRunner
  UI/            HudStyle, GameHUD, InventoryWindow, DialogueWindow
```

Key bindings live in `Core/GameInput.cs`. Any object can be made interactable by implementing `IInteractable`.
