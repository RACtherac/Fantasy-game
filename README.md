# Fantasy Game

Third-person fantasy game in Unity **6000.6.9f1**. This repo holds scripts only: no scenes, models or UI art. You build the UI yourself (Canvas, panels, TextMeshPro texts, buttons, prefabs) and drag the pieces into the UI scripts' Inspector slots.

## What's in it

| System | Scripts | What it does |
| --- | --- | --- |
| Camera | `CameraSystem/ThirdPersonCamera` | Orbits freely around the player with mouse or right stick. Scroll zooms. Walls push the camera in. While locked on, it swings round to keep the target in view. |
| Movement | `Player/PlayerController` | Camera-relative run, sprint, jump, gravity and a dodge roll that can't be hit during its first part. Faces where you walk; strafes around the target while locked on. |
| Lock-on | `Combat/LockOnTargeter`, `Combat/LockOnTarget`, `Combat/Health`, `UI/LockOnMarkerUI` | Locks on to the enemy nearest the screen centre. Flick the mouse or stick left/right to switch target. Drops the lock when the target dies, gets too far away or stays out of sight. The marker follows the target. |
| Stamina | `Player/Stamina`, `UI/StaminaBarUI` | Attacks and dodges cost stamina; sprinting drains it. It refills after a short pause. Run dry and sprinting stays off until it recovers a bit. The bar flashes when you try something without enough. |
| Combat | `Player/PlayerCombat`, `Combat/MeleeAttack`, `Combat/Health`, `Combat/EnemyAI`, `Combat/DamageFlash`, `Player/PlayerRespawn` | Three-hit light combo and a slow heavy attack that turn toward the locked or nearest enemy. Hits push and stagger; a short freeze-frame and camera shake sell the impact. Enemies wander, chase, wind up (with an optional warning glow) and swing back, get interrupted by your hits, give up if pulled too far from home, and fall over when killed (optionally dropping loot). Dead players come back at a respawn point. |
| Interaction | `Interaction/Interactor`, `Interaction/Pickup`, `UI/InteractPromptUI` | When the player is close to something, "Press E to pick up Silver Key" / "Press E to talk to Edda" appears. It disappears when they walk away. |
| Inventory | `Items/Inventory`, `UI/InventoryUI`, `UI/InventorySlotUI` | Picked-up items stack by id. Press **I** to open your inventory window; click a slot to see its name, description and icon. |
| Dialogue | `Dialogue/NpcDialogue`, `Dialogue/DialogueRunner`, `UI/DialogueUI`, `UI/DialogueChoiceUI` | Conversation window with choice buttons and typed-out text. A choice can require an item, take it, or give one. |
| Quests | `Quests/QuestLog`, `Quests/QuestArea`, `Quests/QuestSignal`, `UI/QuestLogUI`, `UI/QuestEntryUI`, `UI/QuestTrackerUI` | Quests with objectives (collect items, kill enemies, talk to someone, reach a place, use something), started and handed in through dialogue choices, with item rewards. Press **J** for the quest log; the tracked quest stays on screen. |
| Menus and settings | `UI/MainMenuUI`, `UI/SettingsMenuUI`, `UI/PauseMenuUI`, `Settings/SettingsManager`, `Settings/AudioVolume`, `Core/SceneLoader`, `Core/GamePause`, `Editor/MenuSceneBuilder` | A MainMenu scene (Play, Settings, Quit), a Settings scene, and a pause menu with the same settings panel. Settings (volume, camera sensitivity, invert Y, camera shake, field of view, fullscreen, resolution, quality, V-Sync) are saved and kept across scenes by a DontDestroyOnLoad SettingsManager. |
| Save and load | `Saving/SaveSystem`, `Saving/SaveData`, `Saving/WorldState`, `Saving/QuickSave`, `UI/SaveSlotsUI`, `UI/SaveSlotUI` | JSON save files with three slots plus a quick save. Saves the scene, player position and health, inventory, quest progress, and what changed in the world (pickups taken, enemies killed, levers used). Save/Load in the pause menu, Continue/Load in the main menu, F5/F9 for quick save/load. |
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
| Light attack (combo) | Left mouse | RB / R1 |
| Heavy attack | Right mouse | RT / R2 |
| Dodge | Left Alt or C | B / Circle |
| Lock on / release | Tab or middle mouse | Right stick press |
| Switch target (while locked) | Flick mouse left/right | Flick right stick |
| Inventory | I | Select / View |
| Quest log | J | LB / L1 |
| Pause | Esc | Start / Options |
| Quick save / quick load | F5 / F9 | |
| Dialogue choice | 1-9, click, or W/S + Space | D-pad + A |
| Skip typing / continue | Space or Enter | A / Cross |
| Close window / leave talk | Esc | B / Circle |

## Render pipeline (URP)

Unity 6 marks the Built-in Render Pipeline as deprecated. To move the project to URP, use **Fantasy Game > Switch to URP** once:

1. Commit your work first, so git can undo the switch.
2. Click **Switch**. It installs the Universal RP package, and Unity recompiles.
3. The setup then finishes by itself. It creates `Assets/_Project/Settings/Rendering/URP.asset` (plus its renderer and a `Default.mat`) and makes it the active pipeline. It also converts Standard materials in `Assets/_Project` to URP Lit, and replaces Unity's built-in default material (pink in URP) on objects in the project's scenes and prefabs.
4. Commit the changes, including `Packages/manifest.json`.

Running it again is safe: it reuses the settings it made. New materials should use the **Universal Render Pipeline/Lit** shader.

## Setting up a test scene

1. Open the folder in Unity Hub (**Add project from disk**). If Unity asks to enable the new Input System backends, click **Yes**. Or set **Edit > Project Settings > Player > Active Input Handling** to *Input System Package* or *Both*. The first time you add a TextMeshPro text, click **Import TMP Essentials**.
2. Create a new scene. Add a **Plane** for the ground.
3. **Player:** create a **Capsule**, set its tag to `Player`, and remove its Capsule Collider. Then add:
   - `Character Controller` (Center Y = 1, Height = 2), with the capsule raised so its feet sit on the ground
   - `PlayerController`, `PlayerCombat`, `PlayerRespawn`, `LockOnTargeter`, `Interactor`, `Inventory`, `Health`, `Stamina`, `QuestLog`
   - optional `DamageFlash` so the player blinks red when hit
4. **Camera:** add `ThirdPersonCamera` to the **Main Camera**. It finds the player by the `Player` tag.
5. **Cursor:** add `CursorController` to any object.
6. **Enemies:** create a **Capsule**, remove its Capsule Collider and add `EnemyAI` (it adds Character Controller, Health and LockOnTarget). Set the Character Controller Center Y = 1, set **Display Name** on LockOnTarget, and add `DamageFlash` for a red blink on hits. Tune attacks, ranges, speeds and loot on `EnemyAI`; select the enemy to see its detection (yellow), attack (red) and leash (blue) ranges. For a training dummy that never fights back, use just `Health` + `LockOnTarget` + a collider.
7. **Pickups:** any object with a collider plus `Pickup`. Set **Item Id** (for example `silver_key`), **Display Name**, **Description** and optionally an **Icon** sprite. Pickups with the same id stack.
8. **People:** any object with a collider plus `NpcDialogue`. It starts with a two-line sample conversation you can edit in the Inspector.
9. **Quest places and things (optional):** for "go to the tower", add a Box Collider with **Is Trigger** ticked and `QuestArea` (set **Area Id**). For "pull the lever", add a collider and `QuestSignal` (set **Signal Id**, tick **Use With Interact**, Prompt `pull the lever`). Give enemies an **Enemy Id** on `EnemyAI` (for example `wolf`) for kill quests.

## Menus, settings and pause

**The scenes are made inside Unity.** Unity can't be run on the machine these scripts were written on, so the scene files are built by an editor script the first time you open the project:

- `Assets/_Project/Scenes/MainMenu.unity`: Play, Settings, Quit.
- `Assets/_Project/Scenes/Settings.unity`: the settings screen. Back returns to the scene you came from.
- `Assets/_Project/Prefabs/PauseMenu.prefab`: drag it into your game scene. Esc (Start on a gamepad) pauses; its Settings button opens the same settings panel.

Both scenes are added to the Scene List (File > Build Profiles), with MainMenu first. If TextMeshPro's essentials aren't imported yet, the import window opens first; click **Import TMP Essentials** and the scenes are built after that. If you had an unsaved scene open, save it and use **Fantasy Game > Build Menu Scenes**. That menu item also rebuilds the three files at any time (it overwrites them). Commit the scenes and prefab to git once they exist.

The menus are plain placeholders: restyle or replace any of it. The scripts only use what is dragged into their fields.

- **Play** loads the scene named in `MainMenuUI` > **Game Scene** (default `Game`). Save your game scene as `Game`, or type its name there, and add it to the Scene List.
- **Settings in a scene and in a panel use the same script.** `SettingsMenuUI` with **Panel** empty is a whole settings scene (Back loads the previous scene). With **Panel** set, it shows/hides that panel and **Show On Back** (the pause or menu panel) comes back when you leave. To have settings open inside the main menu instead of loading the Settings scene, drag a `SettingsMenuUI` into `MainMenuUI` > **Settings Panel**.
- **Settings survive scene changes.** `SettingsManager` is DontDestroyOnLoad. One is in the MainMenu scene; if you start Play mode in another scene, one is created automatically. Settings are saved to PlayerPrefs when a settings screen closes and when the game quits.
- **Volume:** Master always works. For Music and Effects either add `AudioVolume` to each AudioSource (pick Music or Sound Effects), or set an Audio Mixer on the SettingsManager in MainMenu with exposed parameters `MasterVolume`, `MusicVolume`, `SFXVolume`.
- **Camera:** sensitivity, invert Y, shake and field of view are read by `ThirdPersonCamera` automatically.
- **While paused** time stops, audio pauses, and the inventory, quest log and gameplay keys are off. Esc / B leaves the settings panel first, then unpauses.

| Script | Drag in |
| --- | --- |
| `MainMenuUI` | **Play / Settings / Quit Button**. Optional **Settings Panel** and **First Selected**. |
| `SettingsMenuUI` | Any of: three volume sliders, Camera Sensitivity, Camera Shake and Field of View sliders (each with an optional value text), Invert Y / Fullscreen / V-Sync toggles, Resolution and Quality TMP dropdowns, Reset and Back buttons. Slider ranges and dropdown options are filled in by the script. **Panel** / **Show On Back** as above. |
| `PauseMenuUI` | **Pause Panel**, **Resume / Settings / Main Menu / Quit Button**, and the **Settings Menu** (a `SettingsMenuUI` whose Panel is your settings panel and Show On Back is the pause panel). Keep both panels as children of the Canvas this sits on. |

## Saving and loading

Saves are JSON files, one per slot, in `Application.persistentDataPath/Saves` (on Windows: `%USERPROFILE%\AppData\LocalLow\<Company>\<Product>\Saves`). Open one in a text editor to see exactly what was saved.

**What is saved:** the scene, the player's position, facing and health, the inventory, every started quest's progress and the tracked quest, and what changed in the world: pickups taken, enemies killed (they stay dead), one-time `QuestSignal`s and `QuestArea`s used. Loading opens the saved scene and puts it all back. Stamina starts full.

**How to save and load:**

- **Pause menu:** Save Game / Load Game open the slots panel. Saving onto a filled slot asks once ("Overwrite? Click again"); so does Delete.
- **Main menu:** Continue loads the newest save; Load Game opens the slots panel; New Game starts fresh. Continue and Load are hidden until a save exists.
- **F5 / F9:** quick save / quick load (`QuickSave` component; the PauseMenu prefab has one).
- **From your own scripts:** `SaveSystem.Save("slot1")`, `SaveSystem.Load("slot1")`, `SaveSystem.Exists(...)`, `SaveSystem.Delete(...)`, `SaveSystem.NewGame()`.

You can't save while dead or in a conversation (the reason pops up).

**Already built the menu scenes?** Run **Fantasy Game > Build Menu Scenes** again to get the new Continue / Load / Save buttons and slot panels (it replaces the MainMenu and Settings scenes and the PauseMenu prefab).

**Things to know:**

- **No setup for saveable objects.** Pickups and enemies get an id from their scene, name and starting position. Two objects with the same name in exactly the same spot would share one; give one a **Save Id** by hand. Untick **Stays Dead** on an enemy that should come back after loading.
- **Icons** can't go in a JSON file, so they're looked up by item id when loading. Items from pickups, dialogue gifts and quest rewards in the loaded scene are known automatically. For items from other scenes, add an `ItemIconLibrary` (to the player, say) and list their ids and icons.
- **Your own data:** subscribe to `SaveSystem.Capturing` and call `data.SetCustom("key", value)`; read it back in `SaveSystem.Restored` with `data.GetCustom("key")`. Turn numbers into strings (or use `JsonUtility.ToJson` for whole objects).
- Saved quests are matched by quest id. Renaming a quest's id makes old saves forget it; adding objectives to a quest is fine.
- Settings (volume, sensitivity...) are not part of a save; they belong to the player's machine and are stored separately.

| Script | Drag in |
| --- | --- |
| `SaveSlotsUI` | **Panel** (the slots panel) and **Show On Back** (the panel to return to). **Slots**: one row per slot, top to bottom (slot1, slot2...). Optional **Quick Save Slot** row (shown when loading), **Title Text** and **Back Button**. |
| `SaveSlotUI` (on each slot row) | **Button**, and optionally **Title Text**, **Detail Text** (shows "Forest - 12 Dec 14:03 - 1h 02m played" or "Empty") and **Delete Button**. |
| `MainMenuUI` / `PauseMenuUI` | New fields: **Continue Button**, **Load Button** and **Load Slots** (main menu); **Save Button**, **Load Button** and **Save Slots** (pause menu). |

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
| `StaminaBarUI` | **Fill**: an Image with Image Type = Filled. Optional **Value Text**. Colours for normal, exhausted and the "not enough" flash. Tick **Hide When Full** to fade the bar away while stamina is full. |
| `QuestLogUI` | **Window**: the quest log panel. **Entry Container** (Vertical Layout Group) and **Entry Prefab** (prefab with `QuestEntryUI`). Optional **Empty Message** and **Details**: title, description, state, objectives and rewards texts, and a **Rewards Panel** hidden when there are no rewards. |
| `QuestEntryUI` (on the entry prefab) | **Button**, **Title Text**, and optionally **State Text**, **Tracked Marker**, **Selected Highlight** and a **Canvas Group** to fade finished quests. |
| `QuestTrackerUI` | **Panel** (hidden when nothing is tracked), **Title Text**, **Objectives Text**. Done objectives are struck through; change **Done Format** / **Todo Format** to style them. |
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

## Writing quests

All quests are written in the **Quests** list on the player's `QuestLog` (it starts with a sample, "Herbs for the Healer"). Each quest has an **Id**, a **Title**, a **Description**, a list of **Objectives** and optional **Rewards** (items).

| Objective type | Target | Counts when |
| --- | --- | --- |
| Collect | item id | the player carries that many (dropping them undoes it). Tick **Take Items On Turn In** to hand them over. |
| Kill | enemy id from `EnemyAI` (empty = any enemy) | an enemy with that id dies |
| TalkTo | npc id from `NpcDialogue` | the player talks to that NPC |
| Reach | area id from `QuestArea` | the player walks into that trigger |
| Signal | signal id from `QuestSignal` | it is used with E, or its `Send()` is called |

- **In Order**: objectives unlock one at a time, top to bottom. Off: all at once.
- **Needs Turn In**: when everything is done the quest waits for you to go back and hand it in (the tracker shows **Turn In Text**). Off: it completes by itself the moment the last objective is done.

Quests are started and handed in from dialogue choices:

- **Start Quest Id** starts the quest. The choice hides itself once the quest has started.
- **Complete Quest Id** hands the quest in and gives the rewards. The choice only shows while the quest is ready to hand in.
- **Show If Quest Id / State** shows a choice only while a quest is in a given state (Not Started, Active, Ready To Turn In, Completed).
- **Start Rules** on `NpcDialogue` make the NPC open at a different node depending on a quest, so they don't repeat their offer.

Example: the healer, with the sample `herbs` quest (3 x `herb` pickups placed in the world).

| # | Text | Choices |
| --- | --- | --- |
| 0 | "The wounded need herbs. Can you find three?" | "I'll find them." (start quest `herbs`, next 1) · "Not now." (next -1) |
| 1 | "Bless you. They grow by the river." | (none, next -1) |
| 2 | "Any luck with the herbs?" | "Here they are." (complete quest `herbs`, next 3) · "Still looking." (next -1) |
| 3 | "These will save lives. Thank you." | (none, next -1) |
| 4 | "The wounded are healing well, thanks to you." | (none, next -1) |

Start Rules: `herbs` **Active** → node 2, `herbs` **Ready To Turn In** → node 2, `herbs` **Completed** → node 4.

## Project layout

```
Assets/_Project/Scripts/
  Core/          GameInput (all key bindings, in code), UIState (cursor + input while windows are open), GameEvents, CursorController,
                 AnimatorParams, GamePause, SceneLoader
  Settings/      SettingsManager (+ GameSettings), AudioVolume
  Saving/        SaveSystem, SaveData, WorldState (+ SaveId), QuickSave
  CameraSystem/  ThirdPersonCamera
  Player/        PlayerController, PlayerCombat, PlayerRespawn, Stamina
  Combat/        Health (+ DamageInfo, Team), MeleeAttack (+ AttackData), EnemyAI, DamageFlash, LockOnTarget, LockOnTargeter
  Interaction/   IInteractable, Interactor, Pickup
  Items/         Inventory, ItemIcons, ItemIconLibrary
  Dialogue/      DialogueData, NpcDialogue, DialogueRunner
  Quests/        QuestData (+ QuestDefinition, QuestObjective, QuestProgress), QuestLog, QuestArea, QuestSignal
  UI/            InteractPromptUI, InventoryUI, InventorySlotUI, DialogueUI, DialogueChoiceUI,
                 LockOnMarkerUI, HealthBarUI, StaminaBarUI, NotificationUI,
                 QuestLogUI, QuestEntryUI, QuestTrackerUI, QuestText, MainMenuUI, SettingsMenuUI, PauseMenuUI,
                 SaveSlotsUI, SaveSlotUI, UIUtil
Assets/_Project/Editor/
  MenuSceneBuilder (makes the MainMenu + Settings scenes and the PauseMenu prefab)
Assets/_Project/Scenes/   MainMenu, Settings (made by MenuSceneBuilder)
Assets/_Project/Prefabs/  PauseMenu (made by MenuSceneBuilder)
```

Key bindings live in `Core/GameInput.cs`. Any object can be made interactable by implementing `IInteractable`; its `Prompt` is the lower-case action ("open the gate") that follows "Press E to".

## Tuning combat

Every attack is an **AttackData** you edit in the Inspector (`PlayerCombat` > Light Combo / Heavy Attack, `EnemyAI` > Attacks):

| Field | Meaning |
| --- | --- |
| Damage | Hit points taken off. |
| Stamina Cost | Stamina spent to start the attack (player only). Light hits cost 12/12/18, the heavy 30. Dodge cost and sprint drain are on `PlayerController`; max stamina, refill speed and pause are on `Stamina`. |
| Windup / Active / Recovery | Seconds before the hit, while it can land, and after. The next combo hit or a dodge can cut into Recovery. |
| Range / Arc | How far in front, and how wide (degrees), the swing reaches. |
| Lunge | Metres the attacker steps in. |
| Knockback / Stagger | How far the target is pushed and how long it is interrupted. |
| Anim Trigger | Animator trigger to fire. Skipped if your Animator doesn't have it, so everything works without animations. |

Animator parameters the scripts use when they exist: `Speed` (float), `Grounded` (bool), triggers `Jump`, `Dodge`, `Attack1`, `Attack2`, `Attack3`, `HeavyAttack`, `Hit`, `Die` (player) and `Attack`, `Hit`, `Die` (enemies). Without a `Die` animation, enemies simply tip over.

Characters on the same **Team** (on `Health`) can't hurt each other. The player is set to Player and enemies to Enemy automatically; leave a training dummy on Neutral.
