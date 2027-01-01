# Architecture

How the game is put together: the loop, who owns which state, and the settings.

## Game loop

The logic of the game runs in steps of 1/60 s (`FixedStepClock`), whatever the framerate: `Game.Simulate` is one step. A frame runs the steps that fit in the time since the last one, which can be several or none. Below 10 FPS the game slows down instead of catching up.

- **Logic** (movement, mobs, combat, items, liquids, growth, time of the day) goes in `Simulate`, and uses the time of the step it is given.
- **What is only seen or heard** (windows, rain, backgrounds, lighting, ambience) goes in `updateRunningState`, once per frame.
- **Moving things are drawn between their last two steps** (`Entity.DrawPosition`), and so is the camera, so the picture is as smooth as the framerate allows. This shows them up to 1/60 s late. Use `Entity.Teleport` instead of `SetPosition` for anything that must not be seen moving there.
- **Input** is read each frame, and `StepInput` keeps what was pressed until a step uses it, so a short press is never lost, nor counted twice.

## Where things are kept

- **`Map`** has everything that belongs to a world: its size, chunks, weather, chests (`map.containers`), stations (`map.stations`) and dropped items (`map.pickups`). `Game.ResetWorld` makes a new one, so nothing of the last world is left.
- **`Player`** has what the player carries, including the stack at the cursor (`Player.CursorItem`).
- **`Global`** has constants, the reference data read from the JSON files, the size of the window and the debug switches. Nothing that belongs to a world goes there.
- **`Game`** is not used by the world or anything in it. They raise events (`Map.Notified`, `Map.BlockHit`, `BombManager.Exploded`, `MobManager.Defeated`, `Entity.Damaged`, `PickupManager.PickedUp`, `CraftingManager.NoRoom`), and `Game` shows or plays them. Only the user interface is given the `Game`.

The rules of what the player does are not in `Game` either, which only reads the mouse and the keyboard, runs the steps, draws, and opens the windows. That way they can be tested without it:

- **`PlayerActions`**: using the item in the hand (blocks, tools, potions, books, bombs), and what is placed in the world (chests, doors).
- **`ProjectileManager`**: shooting, and what was shot. `TrailManager` only shows the particles on its path.
- **`BombManager`**: the bombs that were thrown, and what they do when they explode. `ExplosionManager` only shows it.
- **`CompanionManager`**: the [companions](mobs.md#companions) of the player, apart from the other mobs.
- **`CommandManager`**: the typed commands.
- **`MapCursor`**: the tile under the mouse, which `Game` works out each frame and hands to them.

`SaveDataManager.CurrentWorld`, the file that is played, is still shared by everything.

## Settings

The settings menu opens from the main menu and from the pause menu. Changes apply right away and are kept in `SaveData/settings.json`, apart from the world (`GameSettings`).

- **Difficulty**: peaceful, easy, normal or hard (see [Difficulty](mobs.md#difficulty)).
- **VSync**: frames wait for the display, up to its refresh rate.
- **Full screen**: a borderless window over the whole display, at its own resolution. `SdlWindow` tells which display the window is on.
- **Framerate cap**: off, 30, 60, 120, 144 or 240 FPS. It only changes how smooth the game looks, see [Game loop](#game-loop).

To add another one, put it in `GameSettings`, give it a row in `SettingsMenu` and apply it in `Game.ApplySettings`.

## Menu sounds

Every button and check of the main menu, the pause menu and their pages clicks when it is pressed. Create them with `CommonComponents.CreateMenuButton` and `CreateMenuCheck`, which raise `CommonComponents.MenuClicked`, and `Game` plays the sound. The buttons of the windows in the world are silent.
