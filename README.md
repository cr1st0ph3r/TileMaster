# TileMaster

A 2D tile-based platformer game built with MonoGame and C#/.NET. This project serves as a prototype experimenting with various game development concepts including procedural map generation, physics simulation, entity management, and crafting systems.

## Features

### Core Gameplay
- **Procedural World Generation**: Randomly generated tile-based worlds with varied terrain
- **Physics System**: Player movement with gravity, collision detection, and slope handling
- **Camera System**: Smooth camera following with chunk-based world loading
- **Lighting System**: Dynamic lighting with light sources like torches and lanterns

### Game Systems
- **Tile System**: Various tile types (Dirt, Grass, Stone, etc.) with different properties
- **Entity System**: Mobs with AI movement patterns and behaviors
- **Inventory Management**: Player and container-based inventory systems
- **Crafting System**: Recipe-based crafting with various items and tools
- **Item System**: Placeable items, tools, and resources with metadata

### Technical Features
- **Chunk-based World Loading**: Efficient world rendering with chunk management
- **Component-based UI**: Myra-based UI system with windows for inventory, crafting, and debugging
- **JSON-based Data**: Configurable tiles, items, recipes, and mobs via JSON files
- **Unit Testing**: Test coverage for core game mechanics and systems

## Getting Started

### Prerequisites
- **.NET 10.0** or later
- **Windows 7** or later (Windows-only application)
- **Visual Studio 2022** or compatible IDE

### Installation

1. **Clone the repository:**
   ```bash
   git clone <repository-url>
   cd "Tile Game/Tiles/TileMaster 2"
   ```

2. **Restore NuGet packages:**
   ```bash
   dotnet restore TileMaster.sln
   ```

3. **Build the solution:**
   ```bash
   dotnet build TileMaster.sln
   ```

4. **Run the game:**
   ```bash
   dotnet run --project TileMaster\TileMaster.csproj
   ```

### Alternative: Visual Studio
1. Open `TileMaster.sln` in Visual Studio 2022
2. Restore NuGet packages (Build → Restore Solution)
3. Build and run the solution (F5)

## Project Structure

```
TileMaster 2/
├── TileMaster/              # Main game project
│   ├── Data/              # JSON configuration files
│   │   ├── Items.json     # Item definitions
│   │   ├── ItemSets.json  # Bonuses for wearing items together
│   │   ├── Recipes.json   # Crafting recipes
│   │   ├── Tiles.json     # Tile types and properties
│   │   └── Mobs.json      # Entity definitions
│   ├── Content/           # Game assets and textures
│   ├── UI/               # User interface components
│   ├── Entity/           # Game entities and AI
│   ├── Manager/          # Game systems managers
│   ├── Map/              # Map logic, trees and decorations
│   └── WorldGeneration/  # World generation passes and rules
├── TileMaster.Util/       # Utility library
├── TileMaster.Test/       # Unit tests
└── TileMaster.sln        # Solution file
```

## Controls

The game features standard platformer controls:
- **Movement**: Arrow keys or WASD
- **Jump**: Spacebar. The longer it is held, the higher the jump
- **Drop through a platform**: S + Spacebar
- **Select an action bar item**: 1 to 9 and 0 keys (0 is the tenth slot), or the mouse wheel
- **Inventory and equipment**: E key
- **Close all windows**: Esc key. With none open it pauses the game, from where you can save and exit to the main menu. In a menu it goes one step back
- **Move a stack to or from a chest**: Shift + left click on it, in the chest, the inventory or the action bar, while the chest is open
- **Items in slots**: Left click selects or moves the item, right click uses it: reads a book, drinks a potion or puts on armor, in the inventory, the action bar or a chest. In the window of a station, right click moves a part of the stack
- **Crafting**: C key, for recipes that need no station
- **Background mode**: B key, or the button next to the action bar
- **World map**: M key. Shows the explored parts of the world
- **Debug Menu**: F1 key
- **Mouse**: Look around and interact with tiles/items. While the cursor carries an item taken from a slot, clicking the world uses that one instead of the selected one

## Configuration

Game data is configured through JSON files in the `Data/` directory:
- **Tiles.json**: Define tile properties, textures, and behaviors
- **Items.json**: Configure items, their properties, and UI icons
- **ItemSets.json**: Define the bonuses for wearing certain items together (see [Equipment](#equipment))
- **Recipes.json**: Set up crafting recipes and requirements (see [Recipes](#recipes))
- **Mobs.json**: Define entity types and their characteristics

## Settings

The settings menu opens from the main menu and from the pause menu. Changes apply right away and are kept in `SaveData/settings.json`, apart from the world (`GameSettings`).

- **Difficulty**: peaceful, easy, normal or hard (see [Difficulty](#difficulty)).
- **VSync**: frames wait for the display, up to its refresh rate.
- **Full screen**: a borderless window over the whole display, at its own resolution.
- **Framerate cap**: off, 30, 60, 120, 144 or 240 FPS. It only changes how smooth the game looks, see [Game loop](#game-loop).

To add another one, put it in `GameSettings`, give it a row in `SettingsMenu` and apply it in `Game.ApplySettings`.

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
- **`Game`** is not used by the world or anything in it. They raise events (`Map.Notified`, `Map.BlockHit`, `Entity.Damaged`, `PickupManager.PickedUp`, `CraftingManager.NoRoom`), and `Game` shows or plays them. Only the user interface is given the `Game`.

The rules of what the player does are not in `Game` either, which only reads the mouse and the keyboard, runs the steps, draws, and opens the windows. That way they can be tested without it:

- **`PlayerActions`**: using the item in the hand (blocks, tools, potions, books), and what is placed in the world (chests, doors).
- **`ProjectileManager`**: shooting, and what was shot.
- **`CommandManager`**: the typed commands.
- **`MapCursor`**: the tile under the mouse, which `Game` works out each frame and hands to them.

`SaveDataManager.CurrentWorld`, the file that is played, is still shared by everything.

## Worlds

START in the main menu leads to loading a saved world or creating a new one. Each world is a file in `SaveData`, `World 2.tlm` and so on; `map.tlm`, from before there could be several, is shown as World 1.

New worlds have one of the sizes in `WorldSize`, each with twice the area of the one before:

| Size | Chunks | Tiles |
| --- | --- | --- |
| Small | 48 x 24 | 1536 x 768 |
| Medium | 72 x 32 | 2304 x 1024 |
| Big | 96 x 48 | 3072 x 1536 |

The surface is at the same height in all of them, so what larger worlds add is width and depth. Creating a big one takes about half a minute and 2 GB of memory; playing in it takes no more than in a small one.

### Saving

The world is saved every 2 minutes of play (`Game.AutosaveTime`), and when leaving it. Each save has the chunks, the chests, the stations and the player as they were at the same moment (`WorldSnapshot`), so a crash can undo the last minutes but not duplicate or lose items. The snapshot is taken between two frames and written on another thread.

Chunks that changed and went out of range are kept in memory until the next save (`MapManager._unsavedChunks`); walking around never writes to the file. A save is written to a copy of the file, `World 2.tlm.tmp`, which replaces it once it is complete. An item carried by the cursor is saved as if it had been dropped.

`WorldData.Version` is the version of the format. A world saved by a newer version than `SaveDataManager.CurrentVersion` is not opened.

## World Generation

A world is built by the passes listed in `WorldGeneration/WorldGenerator.cs`, in order: terrain, rock layer, desert, dirt and rock patches, tundra forest, the void, clay and mud patches, fungal chambers, caverns, tunnels, fissures, burrows, surface entrances, cave smoothing and carving, surface lakes, lava lakes, cave lakes, the lava lakes of the void, the beds of the ones under the open sky, fungal caves, ores, grass, moss pockets, the sandstone that holds the sand over caves and the openings in the walls of large caverns. The same seed always gives the same blocks, caves and lakes.

- **New block or ore**: add it to `TileType` and `Data/Tiles.json`, then add a rule to `WorldGenRules` saying which blocks it replaces, in which layers, how often and how large. A color in `ImageHelper.MapColors` makes it show in the debug image `GeneratedMap.png`, and one in `ExploredMap.BlockColors` in the map of the player.
- **New kind of feature**: implement `IWorldGenPass` and add it to `WorldGenerator.CreateDefaultPasses`. Passes that open caves draw with `WorldGenContext.Carve` and go before the smoothing pass.

## Structures

A few abandoned buildings stand on the surface of every new world, one for each 384 tiles of its width on average: 4 in a small world, 6 in a medium one and 8 in a big one, or fewer if there are not enough flat places. They are worn down, with blocks and walls missing, and can be mined for their materials or repaired. One of them is always the workshop, not far from the spawn if the ground allows it. It has a furnace, an anvil and a chest with a hammer, a slingshot with pebbles, torches, blocks for repairs and some copper ingots. The others are cabins, towers and halls, all empty. In the desert they are made of sandstone brick. Worlds made before they were added have none.

New players start with only a copper pickaxe and the [basic survival book](#books): nothing can be mined without one, and all the recipes for pickaxes need metal. The bronze and iron ones, made at the anvil, are the upgrades. The hammer and the slingshot can't be made, only found in the workshop.

- **New structure**: draw its plan in `Structure` and add it to `Structure.Common`. `StructureGenerator` chooses the places, wears the buildings down and fills the chest (`_loot`).

## World Map

The map (M key) starts black. Tiles are revealed when they are on screen with some light on them, so dark caves have to be lit first, and they keep the look they had when they were last seen (`ExploredMap`). It is saved with the world, in the entry `explored.bin` of its file. In worlds from before the map was added, nothing is explored yet.

## Weather

`WeatherCycle` holds the weather of the world: sunny, overcast or rainy. It changes on its own every few minutes, day and night, with clouds always before the rain, and is saved with the world. During the day an overcast sky lets 75% of the light through, and a rainy one 50%; nights are as dark as always. It only rains in the forest: in the tundra forest it snows instead, just as dark, and in the desert and [the void](#the-void) a rainy world is overcast. The void also takes away 80% of the light of any day, and leaves its nights just as dark (`VoidDaylight`, `VoidMoonlight`). In caves the last biome of the surface still counts.

Rain lets zombies appear on the surface during the day, because its light is within their `MaxLight` (see [Mobs](#mobs)). An overcast day is too bright for that, but those already there stay until the sky clears. The drops (`RainManager`) are only for show: they stop at blocks and water, and leave no water behind. So do the flakes of snow (`SnowManager`), which are slower and make no sound. The sound of the rain replaces the one of the forest, but is not heard in caves. The command `set weather <sunny|overcast|rainy>` changes the weather.

## Water

Water is not a block. Each tile holds an amount of it (`CollisionTile.Water`), so it can share a tile with slopes, plants or placed items. `WaterManager` lets it fall and level out, and only looks at tiles that are awake: water at rest costs nothing until something changes next to it. There is no pressure, so water never rises. Change amounts with `WaterManager.SetWater`; the command `set tile 8 (x,y)` fills a tile (`cur` instead of the coordinates means the one under the cursor).

The iron bucket moves liquids around. It is made at the anvil from 3 iron ingots (see [Iron ore](#iron-ore)). There is one item per content (`BucketLiquid` in `Items.json`: 0 empty, 1 water, 2 lava), and using a bucket swaps the item in its slot for another. A bucket holds one full tile, taken from the tiles connected to the chosen one, up to 3 away. `Tools/GenerateBucketSprites.ps1` draws the icons.

## Lava

Lava works like water: it is the same amount on each tile, with `CollisionTile.IsLava` set, moved by the same `WaterManager`. World generation puts it only in the caves of the depths, below `WorldGenContext.LavaLevel` (`LavaLakePass`). It glows, and burns the player and the mobs that touch it (`Entity.LavaDamage`). Dropped items that fall into it are destroyed, unless they are already flying to the player. Grass and tall grass up to 2 tiles away from it die, and don't grow back while it is there (`GrassManager.LavaRange`). Lava that touches water turns to stone. The command `set tile 21 (x,y)` fills a tile with it.

- **Sprites**: `Tools/GenerateLavaSprites.ps1` draws its texture.

## Background

Behind each tile there is a background one, which doesn't block movement and can hold torches and lanterns. The B key, or the button next to the action bar, switches between the two: the highlighted square of the button is the layer in use. In background mode blocks are placed in the background, and the hammer removes them from there and gives them back, also those the world was generated with. Everything else works the same in both modes. A background tile can't be changed while a full block in front hides it, nor replaced without removing it first (`Map.PlaceBackgroundTile`, `Map.RemoveBackgroundTile`).

## Platforms

Platforms hold what falls onto them, and let everything through from below and from the sides. The player jumps up through them, and drops down with S + Spacebar, one platform for each press. Zombies and slimes also stand on them, and drop when the player is below. Items lie on them, and torches and stations can be placed on top. They don't stop light, water or projectiles. The rules are the same for all of them and are in `PlatformHelper`.

The wooden platform is made by hand: one piece of any [wood](#wood) gives two.

- **New platform**: add it to `TileType` and to `Data/Tiles.json` with `"IsPlatform": true` and both `IsSolid` and `IsOccupied` false, its texture to `atlas.png` and `Data/TileMap.json`, and an item with its `TileId` to `Data/Items.json`.
- **Sprites**: `Tools/GenerateWoodenPlatformSprites.ps1` draws the wooden platform and its icon.

## Wood

Each kind of tree gives its own wood. They are all worth the same: recipes ask for "Any Wood", and take them mixed (see [Recipes](#recipes)). Only the blocks are made from one of them.

| Wood | Tree | Color |
|---|---|---|
| Wood | the green trees of the forest | Brown |
| Boreal wood | the snowy pines of the [tundra forest](#tundra-forest) | The darkest |
| Palm wood | the palms of the [desert](#desert) | Golden |
| Ipe wood | the ipes, of any color | The lightest |
| Void wood | the dead trees of [the void](#the-void) | Almost black, with a hint of purple |

Pines and palms from before they had their own wood still give the common one; those that grow from now on give theirs.

- **New wood**: add its trunk and its block to `TileType`, `Data/Tiles.json`, `ImageHelper.MapColors` and `ExploredMap.BlockColors`, and the wood, with `"MaterialGroup": "Any Wood"`, and the block to `Items` and `Data/Items.json`. Add the trunk to `TreeSpecies`, also to `IsTrunk`, and to `TreeAutotile`, in `Trunks` and with a color for the bark. Then add its colors to `Tools/GenerateWoodenBlockSprites.ps1`, its textures to `Data/TileMap.json` and `Content.mgcb`, and the recipe of the block.

## Wooden blocks

Solid blocks for building, one for each kind of [wood](#wood), made by hand: one wood gives five. Like any other block it can also be placed in the background, for the walls of a cabin. The hammer turns it into slopes, for roofs and stairs.

- **Slopes for another block**: add a texture named like its `TileType` plus `Slope` to `atlas.png` and `Data/TileMap.json`, filled at the right and bottom (/). The game turns it for the other three directions. If the pattern must not turn, like these planks, list one texture for each direction in `Alt`, each turned counterclockwise as many times as the game will turn it back.
- **Sprites**: `Tools/GenerateWoodenBlockSprites.ps1` draws the blocks, their slopes and their icons, and the logs of every wood but the common one.

## Doors

The wooden door is made at the crafting table from 6 of any wood. It is one tile wide and three high, and stands on the floor below the tile that is clicked, anywhere in the doorway. Right-click opens and closes it. While it is closed nothing gets through: neither the player, nor mobs, projectiles or items. Light and water do. It doesn't close while someone is in the way, and is placed open if the player stands there. The pickaxe takes it down and gives it back.

On hard [difficulty](#difficulty), zombies hit the closed door between them and the player once a second. Each blow takes their `DoorDamage` (`Mobs.json`) from its `Hardness` (`Items.json`): eight of them destroy it, and leave nothing. The blows add up, also with those of the pickaxe, until the door is taken down or its part of the world is unloaded.

- **New door**: add an item with `"IsInteractive": true` and `"InteractionType": 3` to `Items.json`, with an `OpenTextureName` for when it is open.
- **Sprites**: `Tools/GenerateWoodenDoorSprites.ps1` draws the door, closed and open, and its icon.

## Roof tiles

A block of red clay tiles for decoration, baked from [clay](#clay-and-mud) in the furnace: one clay gives one, in half a second. It can also be placed in the background, and the hammer turns it into slopes whose tiles stay in line with the blocks around.

- **Sprites**: `Tools/GenerateRoofTilesSprites.ps1` draws the block, its slopes and its icon.

## Iron ore

Veins of iron ore run through the stone of the rock layers, few near the top and more in the depths (`WorldGenRules.Ores`). Mining it gives the ore, which can be placed back like any other block. The furnace smelts two of them into an iron ingot, in 2 seconds. Worlds made before it was added have none.

- **Sprites**: `Tools/GenerateIronOreSprites.ps1` draws its three textures and its icon, and `Tools/GenerateIronIngotSprites.ps1` the ingot.

## Copper, tin and bronze

Copper is the first metal: it is found in the rocks of the dirt layer and in the upper rock. Tin starts in the upper rock. The furnace smelts two ores into an ingot in 2 seconds, and melts 3 copper and 1 tin ingot into 4 of bronze in 3 seconds. Worlds made before they were added have none.

The anvil makes armor (see [Equipment](#equipment)), a sword and a pickaxe of copper, bronze, iron (see [Iron ore](#iron-ore)) and the metal of [the void](#the-void). Tin is only good for bronze.

| | Ingots | Wood | Plain, for comparison | Copper | Bronze | Iron | Void |
|---|---|---|---|---|---|---|---|
| Sword, damage | 6 | 1 | - | 15 | 20 | 26 | 42 |
| Pickaxe, mining power | 8 | 3 | 20 | 30 | 40 | 50 | 70 |

Before any metal there is the wooden sword, with a damage of 5, made from 8 wood at the crafting table.

The steel sword is the best one without going into the void, with a damage of 32. It takes twice the iron of the iron sword: 12 iron ingots and 1 wood.

- **Sprites**: `Tools/GenerateCopperAndTinOreSprites.ps1` draws the ores from those of the iron ore, and `Tools/GenerateMetalGearSprites.ps1` everything made of metal.
- **New metal**: add its colors to `GenerateMetalGearSprites.ps1`, its ore as any other block (see [World Generation](#world-generation)), and its items, recipes and set to the files in `Data`.

## Clay and mud

Soft materials for recipes. Patches of both are scattered in the dirt, from the surface down, and fewer in the rock below (`WorldGenRules.Soils`). All water that reaches the open sky has a bed of them two to four blocks thick, also in the desert and the tundra forest but not in [the void](#the-void) (`LakeBedPass`); lakes that are only in caves don't. The furnace bakes clay into [roof tiles](#roof-tiles), and dries two mud into one clay. At the crafting table, one of either makes one clay brick or mud brick, harder blocks for building; not in the furnace, which only makes the first recipe that its input allows. Both can be placed back, also in the background, and the hammer turns them into slopes. Only [fungal grass](#fungal-caves) grows on mud, and nothing on clay. On the surface they don't count when `BiomeFinder` looks for the biome of a place. Worlds made before they were added have none.

- **Sprites**: `Tools/GenerateClaySprites.ps1` draws both blocks, their slopes, their bricks and the icons.

## Desert

Every new world has a desert at one side of the spawn: a half ellipse of sand in the ground with dunes on top (`DesertPass`). Most have an oasis in the middle, unless caves are in the way. Cacti grow on the sand, and palms around the water (`WorldDecorator.PlantDesert`). Cacti come down like trees, and each piece gives a cactus item. Used on flat sand, away from other cacti, it plants a segment that grows into a whole cactus in the same time as a sapling (`SaplingManager`); other cacti don't grow. Worlds made before it was added have none.

The landscape behind it is also its own, with mesas, dunes and cacti (see [Landscapes](#landscapes)).

Cacti hurt the player and the mobs that touch them, about once every 0.7 seconds. To make another tile hurt, set `ContactDamage` in `Tiles.json`.

Sand can't stay in mid-air: `FallingBlockManager` drops it when what is under it goes away, and it waits above players and mobs instead of burying them. It falls through water, leaves and plants, knocks off torches, and rests on blocks, platforms, trunks and furniture. It can't be placed in the background. To make another block fall, set `Falls` in `Tiles.json`.

Sandstone is the rock of the desert: as hard as stone, and it stays where it is placed, also in the background. World generation puts it over caves to hold the sand (`SandSupportPass`), and in place of the stone patches that are in sand (`DepositRule.TileInSand`). Moss doesn't grow on it, and recipes that need stone don't take it. The furnace bakes it into sandstone brick, a harder block for building.

- **Sprites**: `Tools/GenerateDesertSprites.ps1` draws the sand, its slope, the sandstone and its brick, the color of the cactus and their icons. `CactusAutotile` draws the shape of the cactus when the game starts, and `Tools/GenerateCactusSwordSprites.ps1` makes the cactus sword from the steel one, whose texture is still called `Sword`.

The furnace also melts sand into glass. It is a solid block, but light goes through it and the background shows behind it. In the background it works as a window, which lets in the light of the sky. To make another block see-through, set `IsTransparent` in `Tiles.json` and draw it with some transparency. `Tools/GenerateGlassSprites.ps1` draws the glass and its icon.

## Tundra forest

Every new world has a tundra forest at the other side of the spawn from the desert: a cone of frozen ground, wide at the surface and with its tip deep in the rock (`TundraPass`). Everything that would be dirt in it is snow, and everything that would be stone is ice, also in the patches of one inside the other. Hills, caves and lakes are the same as elsewhere, but it has no ores and no moss. A dense wood of snowy pines covers it (`WorldDecorator.PlantTundra`). Worlds made before it was added have none.

Snow is as soft as sand but doesn't fall, and ice is as hard as stone, but recipes that need stone don't take it. Grass doesn't grow on either.

The landscape behind it is also its own, with snowy mountains, snowfields and pines (see [Landscapes](#landscapes)).

At night, and while it [snows](#weather), the frozen zombie appears here besides the normal one. It is slower but tougher, its hits [freeze](#status-effects) the player, and it leaves snow and ice.

The evil snowman appears at the same times, but only about a third as often. It is stronger than any zombie but that of [the void](#the-void): 90 health, 22 attack and 5 defense. From 5 to 22 tiles away it stops to throw snowballs at the player, each doing 12 damage, and in between it keeps coming. Up close it hits on contact, which also freezes. It always leaves 3 to 6 snow, and 15% of the time a frozen core, a material that no recipe uses yet.

- **Sprites**: `Tools/GenerateTundraSprites.ps1` draws the snow, its slope, the ice and their icons, `Tools/GenerateFrozenZombieSprites.ps1` the zombie, and `Tools/GenerateEvilSnowmanSprites.ps1` the snowman, its snowball and the frozen core.

## Fungal caves

The fungal biome is a stretch of the caves of every new world, far below the surface: at least one, and more in bigger worlds. In the middle there is a huge chamber, more than 100 tiles wide unless there is no room for it, with hills on its floor, sometimes a small lake, and ledges in mid-air (`FungalChamberPass`). Tunnels link it to at least five of the caverns around it. `FungalPass` follows them for 50 to 80 steps from its sides, and turns the stone, dirt and clay around them into mud. Worlds made before it was added have none.

Fungal grass covers the mud that touches the air, also on ceilings and under blocks, where other grass doesn't grow. It grows, spreads and is scraped off like the grass of the surface, but only on mud (`GrassManager.GetGrassOf`), and it gives off green light. So do its small plants and the caps of the fungal trees.

Fungal trees are giant mushrooms (`TreeShape.Mushroom`), planted when the world is made (`WorldDecorator.PlantFungalTrees`). They come down like the other trees, and each piece of stem gives 1 or 2 fungus. Fungus is also their seed: planted on flat fungal grass, it grows into a new one in the same time as a [sapling](#trees), if there is room for it. The fungal zombie, slime and bat only appear here, and leave fungus too. At the crafting table, 5 fungus and 2 wood make a fungus lamp: a steady green light at full brightness, placed or in the hand like the [lantern](#light-sources).

- **Sprites**: `Tools/GenerateFungalSprites.ps1` draws the grass slope, the plants, the fungus, also planted, its lamp and the zombie, `Tools/GenerateSlimeSprites.ps1` the slime and `Tools/GenerateCaveBatSprites.ps1` the bat. `GrassAutotile` recolors the grass and `TreeAutotile` draws the trees when the game starts.

## The void

The void is the most dangerous place of a new world: a dark and barren shaft of ground, 340 to 440 tiles wide, that goes from the surface down to the depths, with steep sides and a round bottom (`VoidPass`, `VoidLand`). It is where the spawn, the desert and the tundra forest leave room for it. Small worlds have little, so there it is narrower, and one with less than 110 tiles left has none. Hills, caves and lakes are the same as elsewhere, but half of its bodies of water, on the surface and in the caves, are lava instead (`VoidLakePass`). Its only metal is void ore, and it has no moss. Worlds made before it was added have none.

Only 20% of the light of the day gets through its sky, and it never rains (see [Weather](#weather)). The biome counts both on the surface and in the caves.

| Block | Instead of | Hardness |
| --- | --- | --- |
| Void dirt | Dirt | 60, twice as much |
| Void stone | Stone | 100, twice as much |
| Void granite | Granite, in veins | 140, twice as much |
| Void ore | Iron ore, in veins | 140, twice as much |
| Trunk of a void tree | Tree trunk | 500, ten times as much |

Recipes that need stone don't take the one of the void.

Void ore is found nowhere else, and no mob drops it. Its veins run through the void stone, more in the depths (`WorldGenRules.Ores`). The furnace smelts two into a void ingot in 3 seconds. The anvil makes the best armor, sword and pickaxe of them (see [Copper, tin and bronze](#copper-tin-and-bronze) and [Equipment](#equipment)): 34 ingots for everything, or 68 ores. The void pickaxe breaks any rock of the void with two blows, and the trunk of a void tree with 8. Voids made before it was added have none.

Void grass covers the void dirt that faces the sky, and is the only one that grows on it. It gives off a faint purple light, like the plants over it, too dim to keep any mob away. Lava doesn't harm it, and it even grows below it (`GrassManager`).

The trees are crooked and almost bare (`TreeShape.Dead`), and there are few (`WorldDecorator.PlantVoid`). They give void [wood](#wood). A tree seed planted on void grass grows into one.

No mob from elsewhere appears here, only three of its own, which drop more ore than any other and leave a ring twice as often:

| Mob | Id | Health | Attack | Defense | Speed |
|---|---|---|---|---|---|
| Void slime | 16 | 160 | 34 | 10 | 170 |
| Void zombie | 17 | 200 | 40 | 12 | 110 |
| Void bat | 18 | 80 | 24 | 6 | 210 |

They appear at any time of the day, as it is always dark enough, and don't leave at dawn. The zombie breaks doors twice as fast as the others.

- **Sprites**: `Tools/GenerateVoidSprites.ps1` draws the blocks and the ore, their icons, the plants and the zombie, `Tools/GenerateMetalGearSprites.ps1` the ingot, `Tools/GenerateSlimeSprites.ps1` the slime, `Tools/GenerateCaveBatSprites.ps1` the bat, and `Tools/GenerateWoodenBlockSprites.ps1` the wood. `GrassAutotile` recolors the grass and `TreeAutotile` draws the trees when the game starts.

## Landscapes

The forest, the tundra forest, the desert and the void each have a landscape behind the surface, in three layers: `Hills_Back`, `Hills_Middle` and `Hills_Front`. It fades into the next one when the player changes biome (`SceneryFade`), while the sky and the clouds stay the same. Caves and the sky keep the last one.

- **Images**: `Tools/GenerateSurfaceBackgrounds.ps1` draws them.
- **New landscape**: put its three images in a folder of `Content/Layers` and in `Content.mgcb`, and add the folder to `BackgroundManager.LandscapeFolders`.

Below the surface, the caverns, the underground and the underworld each have their own images: `Back`, `Middle` and `Front`. They repeat in every direction, so they cover the screen at any depth. They show where there is no block and no [background](#background) one: the large caverns of new worlds have no wall in the middle (`CavernWallPass`), and the player can remove more. What shows is as dark as a wall there would be, so it has to be lit too. One place fades into the next.

All of this is only from `Global.OpenSkyDepth` rows below the ground on. Further up, a missing wall is a hole to the sky: it lets in the light and the rain, and shows as sky on the world map.

The main menu shows the landscape of the forest.

- **Images**: `Tools/GenerateCaveBackgrounds.ps1` draws them.

## Trees

Mining the base of a trunk, or the ground under it, brings down the whole tree; mining higher up brings down what is above. Wide trunks stand until both halves are cut. Each piece of trunk gives 1 to 3 of the [wood](#wood) of its tree and has a 10% chance of a tree seed (see `TreeTrunk` in `Tiles.json`); leaves give nothing. `TreeFelling` decides what falls.

A tree seed used on flat grass, void grass, sand or snow becomes a sapling, which `SaplingManager` turns into a tree after 5 to 10 minutes of play (`MinGrowTime`, `MaxGrowTime`), also while the player is far away. On sand the tree is a palm, and on snow a pine covered in snow (`TreeSpecies.SnowyPine`), and in [the void](#the-void) a dead tree. Without enough room it waits. Mining a sapling gives the seed back.

Some of the trees on grass are ipes (`WorldDecorator.IpeChance`), of the genus Handroanthus: yellow (*H. albus*), pink (*H. heptaphyllus*), purple (*H. impetiginosus*) and white (*H. roseoalbus*). They are always in bloom. Each blossom has a 3% chance of the seed of its color, whether it is mined on its own or comes down with the tree; the trunks give ipe wood but no seeds. Ipe seeds are planted like tree seeds, but only on grass, and always grow into an ipe of the same color.

Now and then a leaf comes off the underside of a crown, or a petal off that of an ipe, and sways down to the ground, where it soon fades (`LeafManager`, `DropChance`). It is only for show. Fungal trees drop none.

- **Sprites**: `Tools/GenerateTreeSeedSprites.ps1` draws the seed and the sapling, and `Tools/GenerateIpeSprites.ps1` those of the ipes. `TreeAutotile` draws the trees when the game starts.
- **New ipe color**: add its blossom and sapling to `TileType`, `Data/Tiles.json` and `ImageHelper.MapColors`, its seed to `Items` and `Data/Items.json`, and the sapling to the atlas and `Data/TileMap.json`. Then add it to `TreeSpecies.Ipes`, `TreeSpecies.IsLeaf`, `LeafManager.GetColor`, and `TreeAutotile.LeafTypes` and `GetPalette`.

## Moss

Cave moss comes in six colors and grows on stone only: on floors, walls and ceilings, in any light and also under water. World generation puts it in air pockets that nothing connects to the caves (`MossPocketPass`), so it only gets out when the player digs into one. From then on it spreads along the stone surfaces it can reach, but never through a wall two or more blocks thick (`MossManager`, `SpreadChance`). Using the pickaxe on it scrapes it off and leaves the stone.

- **New moss**: add it to `TileType`, `Data/Tiles.json`, `MossManager.Types` and `ImageHelper.MapColors`, and give it colors in `MossAutotile.GetPalette`, which draws it.

## Plants growing

`GrowthManager` gives each loaded chunk a tick of grass, moss and [wild plants](#wild-plants) every 5 seconds (`Interval`), a few chunks at a time so the game doesn't stutter. Chunks that are not loaded don't grow, but it keeps when each one last did (`WorldData.LastGrown`, in seconds played). Once loaded again, they make up for that time in up to 10 passes (`MaxCatchUpPasses`), each with the chances of several ticks, so grass and moss spread up to 10 tiles however long the player was away. Saplings, sprouts and cacti count their own time, see [trees](#trees).

## Wild plants

Three plants are collected for their products, the ingredients of [potions](#potions).

| Plant | Grows on | Chance per block and tick | A seed grows in |
|---|---|---|---|
| Sunpetal | grass | 0.02% | 5 to 10 minutes |
| Paleroot | stone, also with moss, and dirt; wild only in the caverns and the underground | 0.01% | 7.5 to 15 minutes |
| Emberbloom | fungal grass | 0.005% | 10 to 20 minutes |

New worlds have some of each (`PlantManager.PlantWorld`), and later others appear fully grown on flat ground, so those that were collected are replaced over time (`PlantManager`). They also take the place of tall grass, which would otherwise soon leave them no room. None appears with another plant up to 12 tiles away (`Spacing`), planted ones included, so they stay rare however long the player is away. Worlds made before they were added get them this way too.

A grown plant gives 1 or 2 of its product, and half of the time 1 or 2 seeds (`Tiles.json`, `BonusDropChance`, `BonusDropMin` and `BonusDropMax`). That is less than one seed per plant, so a farm needs seeds from wild ones now and then. A seed used on flat ground of its kind becomes a sprout, and `SaplingManager` turns it into a grown plant. A sprout only gives its seed back. Unlike tall grass, plants are in the way of blocks and items, and drop what they give when the ground under them is mined or made a slope. Lava burns them.

- **Sprites**: `Tools/GeneratePlantSprites.ps1` draws the plants, their sprouts, products and seeds.
- **New plant**: add the grown plant and its sprout to `TileType`, `Data/Tiles.json` and `ExploredMap.BlockColors`, its product and seed to `Items` and `Data/Items.json`, and both sprites to the atlas and `Data/TileMap.json`. Then add it to `PlantSpecies`, with its ground in `GrowsOn`, and to the hint in `PlayerActions.PlaceTile`.

## Decorations

Rocks, bones, crystals and the like lie on the ground of new worlds only to be looked at (`WorldDecorator.ScatterDecorations`). Nothing collides with them, and they give nothing. One blow breaks a whole one, and it also goes away when the ground under any part of it is mined or made a slope, or when a block or an item is placed there.

| Decoration | Lies on | Where |
|---|---|---|
| Mossy rocks | grass | everywhere |
| Dead wood | grass | the surface |
| Sandstone rocks | sand and sandstone | everywhere |
| Ice rocks | snow and ice | everywhere |
| Bones | sand and sandstone; stone, dirt and granite only in the caves | everywhere |
| Rubble, granite rubble | stone and dirt, granite | everywhere |
| Relics of miners | stone and dirt | the caverns and the underground |
| Crystals | stone and granite | the underground and the underworld |
| Fungal rocks | fungal grass and mud | the caves |

Crystals and fungal rocks give off a faint light. Each kind has five sprites, of 3x2, 2x1 and 1x1 tiles, and the wide ones are chosen more often where they fit. Worlds made before they were added have none.

- **Sprites**: `Tools/GenerateDecorationSprites.ps1` draws them.
- **New decoration**: draw it in that script, and add it to `TileType`, `Data/Tiles.json` and `ExploredMap.BlockColors`. Add its sprites to `Data/TileMap.json`, with the name of the type and a number, and their `Width` and `Height` in tiles. Then add it to `DecorationKind.All`, with its ground, its layers and its chance, and to `SoundManager.GetHitSound` if it sounds like rock.

## Mining

Each blow of a tool adds its `ToolPower` (`Items.json`) to the block, which breaks when that reaches its `Hardness` (`Tiles.json`). The table is for the plain pickaxe, which has 20 and new players no longer get. Copper has 30, bronze 40, iron 50 and the void one 70, which need fewer. Each swing is a blow, and those of the copper pickaxe are slower: 0.3 seconds instead of 0.25.

| Blows | Hardness | Blocks |
| --- | --- | --- |
| 1 | up to 20 | Leaves, plants, torches and lanterns |
| 2 | up to 40 | Dirt, clay, mud, sand, snow, glass, wooden blocks and platforms, cactus, roof tiles, mud bricks, fungal stems |
| 3 | up to 60 | Stone, ice, sandstone, clay bricks, copper and tin ore, tree trunks, stations and chests, void dirt |
| 4 | up to 80 | Granite, stone and sandstone bricks, iron ore, ipe trunks |
| 5 | up to 100 | Void stone, leaves of the void trees |
| 7 | up to 140 | Void granite and void ore |
| 25 | up to 500 | Trunks of the void trees |

Grass and moss take one more, which scrapes them off. Placed items have their `Hardness` in `Items.json`.

- **Sounds**: `Map.BlockHit` is raised by every blow to a block, and `SoundManager.GetHitSound` says what is heard. Dirt, void dirt, clay, mud and their grass share the `dig_dirt` files; the other blocks have no sound yet.

## Blended edges

Where two natural materials meet, the softer one spills over the edge of the harder one: void dirt over void stone, void stone over snow, snow over sand, sand over sandstone, sandstone over mud, mud over dirt, dirt over clay, clay over ice, ice over stone, and stone over granite, also that of the void. Iron ore and moss count as stone. Bricks and wood keep straight edges, and so do slopes and the background. `BlendAutotile` draws the edges into the atlas when the game starts, and a tile only looks for its own when it or a neighbour changes, so each frame just draws one more sprite for each tile at a border.

- **Blend another block**: give it a rank in `BlendAutotile.CreateRanks`. The ones above granite also need their texture in `Textures`, in the same order.

## Recipes

Recipes are defined in `Data/Recipes.json`. Items and stations are written with their `Name` from `Items.json`:

```json
{
  "Name": "Stone Brick",
  "Station": "Furnace",
  "Ingredients": { "Stone": 1 },
  "Output": "Stone Brick",
  "OutputQuantity": 1,
  "Time": 0.5
}
```

- `Name` must be unique.
- `Station` is the item it is made at. Leave it out for recipes made by hand: they are in the window that the C key opens, and also show at every crafting station, below its own.
- `Ingredients` can also name a group of materials, like `"Any Wood"`: every item with that `MaterialGroup` in `Items.json`. They can be mixed, and are used up in the order of that file, so the common wood goes first.
- `OutputQuantity` is 1 if left out.
- `Time` is the seconds each craft takes. Stations that work over time (`"InteractionType": 2`) need it; the others ignore it.
- `Level` is the [level](#levels) the player needs, 1 if left out. The window shows the recipe before, with "Needs level 5" in red. Stations that work over time can't have it, because they work without the player.

A mistake, like an item that doesn't exist, stops the game at startup with a message that says which recipe is wrong.

It starts with wood, which tree trunks drop: a crafting table is made by hand, and so are torches, from wood and the gel that slimes drop; the furnace and the anvil at the crafting table, the bow and its arrows also at the crafting table, and the swords of metal at the anvil. The wooden sword and [armor](#equipment) are also made there, from wood alone, to face the first slimes. Cactus dyes torches green by hand, and makes the cactus sword at the crafting table: weaker than the others, but faster. A tile drops the item that places it, unless `DropItem` in `Tiles.json` names another one. `DropMin` and `DropMax` say how many, and `BonusDropItem` with `BonusDropChance` adds another item now and then.

- **New crafting station**: add a placeable item with `"IsInteractive": true` and `"InteractionType": 0` to `Items.json`, and use its name as the `Station` of its recipes.
- **Sprites**: `Tools/GenerateCraftingTableSprites.ps1` draws the crafting table and the wood, `Tools/GenerateAnvilSprites.ps1` the anvil, and `Tools/GenerateGelSprites.ps1` the gel.

## Picking up items

What mined blocks, felled trees and defeated mobs leave falls to the ground and stays there. Once the player is within 2 tiles of it (`PickupManager.PickupRange`, counted from the hitbox) and has room for it, it flies to the inventory. It joins the stacks of the same item in the action bar or the inventory first, and only then takes an empty slot. Items on the ground are saved with the player.

## Equipment

The equipment window ("Gear") opens and closes with the inventory (E key). It has slots for headgear, chest, leggings, boots, gloves and three accessories (`Player.EquipmentSlots`). Right-click an item in the inventory to put it on, in a free slot or else in exchange for what is worn. Clicking it and then its slot also works; each slot only takes what is worn there, one at a time. What is worn is saved with the player, stays on after a respawn, and doesn't change how the player looks.

The `Defense` of everything worn adds up, and is taken from the damage of each hit, also from lava and cacti. A hit always does at least 1. The details of the item show it.

The panel below the inventory sums up the stats of the player (`PlayerStats`). "6 (4 + 2) defense" is the total, then what the pieces, the complete sets and the potions give, without those that give nothing. While something multiplies the defense, like [broken armor](#status-effects), the total is what is left, and a line below says by how much it changes. The other [bonuses](#bonuses), also those of the weapon in the hand, only show when something gives them. The panel scrolls if they don't fit. An open chest takes the place of the panel.

Armor is made at the anvil from ingots of copper, bronze, iron or the void, 20 for the whole set:

| Piece | Ingots | Copper | Bronze | Iron | Void |
|---|---|---|---|---|---|
| Helmet | 4 | 1 | 2 | 2 | 3 |
| Chestplate | 6 | 2 | 2 | 3 | 4 |
| Leggings | 5 | 2 | 2 | 2 | 3 |
| Boots | 3 | 1 | 1 | 1 | 2 |
| Gloves | 2 | 1 | 1 | 1 | 2 |
| Bonus of the whole set | | 1 | 3 | 5 | 7 |
| **Total defense** | **20** | **8** | **11** | **14** | **21** |

A piece of a better metal never protects less, but the bonus of the whole set is most of what makes it worth it.

The first armor is of wood, made at the crafting table: a helmet (5 wood), a chestplate (8) and leggings (7), with a defense of 1 each. There are no wooden boots or gloves, and no set bonus, so its total of 3 stays well below copper.

The cactus armor has the same three pieces for the same amounts, but of cactus instead of wood, and boots (4 cactus), also with a defense of 1. Making them takes level 5. Its set needs all four, and adds 2 defense, for a total of 6, a bit less than copper. Every enemy that hits the player gets 1 damage back.

The mining helmet has a defense of 1. Its lamp gives white light while it is worn, also with something else in the hand. It is dropped by miner zombies (see [Mobs](#mobs)).

An item set gives a bonus while all of its items are worn at once. The details of each item show it. An item can be in several sets, and every complete set gives its bonus (`Player.CompleteSets`).

- **New item set**: add it to `ItemSets.json` with a `Name`, its `Items` (names from `Items.json`) and its [bonuses](#bonuses). Mistakes, like items that can't all be worn at once, are reported when the game starts.
- **New equipment**: add the item to `Items.json` with an `EquipmentType` (`Head`, `Chest`, `Legs`, `Feet`, `Hands` or `Accessory`) and a `StackSize` of 1. With `IsLightSource` it lights the way while it is worn, but not in the hand. `Defense` is 0 when left out.
- **Sprites**: `Tools/GenerateMetalGearSprites.ps1` draws the armor, also the wooden one and its sword and the cactus one, and `Tools/GenerateMiningHelmetSprites.ps1` the mining helmet and the outlines of the empty slots.

## Magical items

Items are normal or magical (`Quality` in `Items.json`). Magical ones have a special attribute that normal ones don't, and their name is green instead of white in the details of the item, in the crafting window and when they are picked up (`CommonComponents.GetNameColor`).

| Item | Like | Attribute |
|---|---|---|
| Slime Slayer | Wooden Sword | +5 damage against slimes |
| Ring of Vigor | | +1 health per second while health comes back |
| Ring of Might | | +1 damage with any weapon |
| Ring of Swiftness | | +1 walking speed, in tiles per second (about 5%) |
| Ring of Resilience | | +1 defense |
| Ring of Peace | | Enemies appear 10% less often |
| Ring of War | | Enemies appear 10% more often |

The slime slayer is made at the crafting table from a wooden sword and 10 gel, from level 3.

The rings are accessories, so up to three can be worn at once, also several of the same, which add up. They can't be made. Each chest of the caves has a 3% chance of having each of them, and the mobs leave them with a chance of 0.5% (`Tools/GenerateRingSprites.ps1` draws them):

| Mobs | Rings |
|---|---|
| Slimes | Vigor, Peace |
| Zombies | Might, War |
| Miner zombies | Might, War, Resilience |
| Bats | Swiftness |
| Evil snowmen | Resilience |

- **New variant**: add an item to `Items.json` with an `Id`, a `Name`, `"VariantOf": "Wooden Sword"` and `"Quality": "Magical"`, and its id to `Items.cs`. Give it a recipe or a drop, because it doesn't take those of the other item. It takes everything else from that item, also its textures and icon, so only write what is different. A variant can't be of another variant.
- **Attributes**: any of the [bonuses](#bonuses).

## Books

Books are items that show a text. They can't be placed. A right click on one in the inventory, the action bar or a chest opens its window (`BookWindow`), and so does a left click with it in the hand. The window is where the crafting window would be, so opening one closes the other. If the text doesn't fit, the window has buttons to go through its pages, as many as the size of the screen makes necessary (`BookPages`). Esc closes it.

New players start with the basic survival book, which explains the first steps: the controls, trees, crafting, the night, the hammer and metals. Players of worlds from before it was added get it with the command `add item`.

- **New book**: add an item to `Items.json` with a `StackSize` of 1 and a `Book`, the list of its paragraphs, and its id to `Items.cs`. An empty line separates them, and they stay whole on a page if they fit in one. `\n` starts a new line, like after a title. Then give it a recipe, a drop or a place in a chest.
- **Sprites**: `Tools/GenerateBookSprites.ps1` draws the icon.

## Bonuses

Items (`Items.json`), item sets (`ItemSets.json`) and [status effects](#status-effects) (`StatusEffectRules`) share the same bonuses, in the class `Bonuses`. Each kind works in any of them:

| Property | What it does | Together |
|---|---|---|
| `Defense` | Each hit hurts the player less | Adds up |
| `DefenseFactor` | Multiplies the whole defense of the player, rounded down: 0.5 is half | Multiplies |
| `AttackerDamage` | Each mob that hits the player gets this damage back, before its defense is taken from it | Adds up |
| `Damage` | More damage to any mob, before its defense is taken from it | Adds up |
| `BonusDamage` | More damage to a family of mobs, like `{ "Slime": 5 }`, before their defense is taken from it. The families are in `MobFamily`, and the `Family` of each mob in `Mobs.json` | Adds up |
| `Regeneration` | More health comes back each second, on top of the 2 that do after 5 seconds without a hit | Adds up |
| `Speed` | More tiles walked each second, before `SpeedFactor` | Adds up |
| `SpeedFactor` | Multiplies the walking speed: 1.1 is 10% faster | Multiplies |
| `JumpHeightFactor` | Multiplies the height of jumps | Multiplies |
| `StopsLava` | Lava does nothing to the player | |
| `OreGlowRadius` | The ores up to this many tiles away glow | The longest |
| `SpawnRateFactor` | Multiplies how often enemies appear, on top of the [difficulty](#difficulty). Not how many there can be, nor the critters | Multiplies |

What is worn gives its bonuses while it is worn, a set while it is complete, and a weapon while it is in the hand. Those of ammunition only count for its own hits, so it can only have `BonusDamage`. A shot keeps the bonuses that the player had when shooting. An item with a bonus that would do nothing, like a material, is reported when the game starts, and so are unknown properties.

- **New kind of bonus**: add a property to `Bonuses`, say in `Bonuses.Combine` what several do together, describe it in `BonusDetails`, and use it where it matters from `Player.ActiveBonuses`. Then it works everywhere, and shows in the details of the items and in the stats of the player. The tests fail if it is not combined or described.

## Ranged weapons

The slingshot and the wooden bow shoot at the cursor, and use up one piece of ammunition each time. A weapon takes any ammunition whose `AmmoType` is its `RequiredAmmoType` (1 is pebbles, 2 is arrows). With more than one kind at hand it uses the first one in the action bar, then in the inventory. The damage and knockback of the ammunition are added to those of the weapon:

| Weapon | Ammunition | Damage |
|---|---|---|
| Slingshot | Pebble | 5 |
| Wooden Bow | Wooden Arrow | 6 + 2 |
| Wooden Bow | Fire Arrow | 6 + 6 |

Ammunition with `SticksToBlocks`, like the arrows, stays in the block it hits for 30 seconds (`Projectile.StuckTime`). The player takes it back by coming near it (see [Picking up items](#picking-up-items)); if the block is removed, it falls to the ground as an item. Stuck ammunition isn't saved. Ammunition that is also a light source, like the fire arrow, lights its surroundings in flight, while stuck, and in the hand (see [Light sources](#light-sources)).

- **New ammunition**: add an item with `"IsAmmo": true`, its `AmmoType` and its `WeaponDamage` to `Items.json`. Its texture must point right; the game turns it to where it flies.
- **Sprites**: `Tools/GenerateBowSprites.ps1` draws the bow, the arrows and their icons.

## Light sources

Any placeable item with `"IsLightSource": true` in `Items.json` lights its surroundings. `LightColorName` is the name of an XNA color, `LightIntensity` goes up to 1 (full brightness) and `IsFlickeringLight` makes it flicker. A tile only shows the colors that are in the light: the orange of the torch has no blue in it, so caves look dull. The lantern is the upgrade: steady, white and at full brightness. It is made at the anvil from stone bricks and granite, which is only found in the rock layers.

Light loses strength on every tile it crosses, set in `Global`: full brightness reaches about 15 tiles through the air (`LightDecayAir`) and 25 on the background (`LightDecayBackgroundAir`). It also gets about 6 blocks into a wall (`LightDecayTiles`), but never comes out on the other side, so closed caves stay dark.

Blocks can shine too: `LightColorName` and `LightIntensity` in `Tiles.json` do the same for a tile, like the [fungal grass](#fungal-caves).

Lights also work in the hand: while one is selected in the action bar, the player carries it and it lights the way. `GripX` and `GripY` say which pixel of the texture is held.

A light with an `UprightTextureName` is drawn according to what holds it: upright on the floor, on a background wall or under a ceiling, and with `TextureName` leaning away from a block at its side. That texture is drawn for a block on the left, and mirrored for one on the right. The pose comes from the neighboring tiles (`Map.GetAttachedPose`), so it isn't saved.

- **Sprites**: `Tools/GenerateLanternSprites.ps1` draws the lantern, `Tools/GenerateGraniteSprites.ps1` the three textures of the granite and its icon, and `Tools/GenerateTorchSprites.ps1` the upright torch and the green one.
- **Testing**: the command `add item lantern cur` places a lantern at the cursor. It takes the name or id of any item, and `(x,y)` instead of `cur` for another tile. Items that can't be placed, like tools, go to the action bar or the inventory instead. So does everything when the position is left out, or with an amount: `add item bronze ingot 20`.

## Stations

Stations are placed items that make things over time, like the furnace: right-click it, put items in, and it works through them on its own, also while the window is closed or the player is far away. While it works it shows its fire and lights its surroundings. In its window, left click moves whole stacks and right click puts in one item or takes half. Mining a station gives back what is inside.

- **New recipe**: add it to `Recipes.json` with the `Station` and a `Time` in seconds (see [Recipes](#recipes)). It can have several ingredients if the station has enough input slots.
- **New station**: add an item with `"InteractionType": 2` to `Items.json`. `ActiveTextureName` is drawn over it while it works, and `LightsOnlyWhenActive` ties its light to that. `ProcessingStation` takes the number of input and output slots; every station has two inputs (`StationManager.InputSlots`) and one output.
- **Sprites**: `Tools/GenerateFurnaceSprites.ps1` draws the furnace, its fire and the stone brick.

## Mobs

Mobs are defined in `Data/Mobs.json` and owned by `MobManager`, which spawns, updates and removes them. A mob with a `Spawn` rule appears on its own: each second it has `Chance` of being placed just off-screen, on the ground, where the light is at most `MaxLight`. The zombie uses 0.5, which allows the surface at night and while it rains, and dark caves at any time, but not places lit by torches. At most `MobManager.MaxEnemies` are alive at once, and those that stay off-screen for too long are removed.

A `Spawn` rule can also have a `Layer`, the only one where the mob appears, and its own `MaxEnemies`, to stop appearing before the limit and leave room for others. Slimes use both: they appear on the surface at any time of the day, but only while fewer than 3 enemies are alive, so there is always room for zombies at night. Water is solid for them (`Hop`): they hop across its surface, and float up if it covers them. Lava is not.

| Slime | Id | Health | Attack | Defense | Speed | Jump | Hops every | Chance |
|---|---|---|---|---|---|---|---|---|
| Blue (`Slime`) | 0 | 25 | 6 | 0 | 100 | 350 | 1.4 s | 6% |
| Green | 3 | 35 | 10 | 2 | 130 | 350 | 1.1 s | 4% |
| Red | 4 | 50 | 16 | 4 | 170 | 400 | 0.8 s | 2% |
| Purple | 5 | 80 | 22 | 6 | 140 | 460 | 1.6 s | 1% |
| Sand (desert only) | 6 | 40 | 12 | 3 | 120 | 380 | 1.5 s | 12% |
| Ice (tundra forest only) | 7 | 45 | 10 | 3 | 110 | 380 | 1.5 s | 12% |
| Fungal (fungal caves only) | 10 | 45 | 12 | 3 | 120 | 400 | 1.3 s | 12% |
| Void ([the void](#the-void) only) | 16 | 160 | 34 | 10 | 170 | 460 | 1 s | 15% |

`TopLayer` is the highest layer where a mob appears; it also appears in those below. The miner zombie uses `Underground`, so it only appears below the caverns, down to the depths.

A `Spawn` rule can have a `Biome` too, the only one where the mob appears. `BiomeFinder` tells it from the most common block around the place where the mob would appear: dirt or grass is `Forest`, sand or sandstone is `Desert`, snow or ice is `TundraForest`. Air doesn't count, and where another block is the most common, there is no biome. These three are only on the surface layer. The blocks of the void are `Void`, on the surface and below it, and mobs without a `Biome` don't appear there. Only below the surface there is `Fungal`, where mud is the most common and there are at least 10 blocks of fungal grass (`MinFungalGrass`). The sand, ice and fungal slimes, the frozen and fungal zombies, the fungal bat and the evil snowman use it. The fungal ones have a `MaxLight` of 0.8, because the grass of their caves shines.


Mobs with `"MobType": 1` are critters: harmless, and only the player hurts them, enemies leave them alone. They use the same `Spawn` rules, except that `MaxEnemies` and the difficulty don't count for them: at most `MobManager.MaxCritters` are alive at once, besides the enemies, and they stay until the player goes away. The snail appears on the surface of the forest. The glowing snail appears in the dark of the caverns, and lights them because its `WornItem` is the fungus lamp.

The cave bat (id 14) appears on the surface at night and while it rains, like the zombie, and in dark caves at any time. On the surface it leaves at dawn, except those that hang from a ceiling of blocks. It is weak, with 15 health, 5 attack and no defense, but it is fast and passes over the player again and again. Half of them (`RoostChance`) appear hanging from a ceiling, or from a horizontal branch of a tree (`TreeAutotile.IsHorizontalBranch`). They stay there until the player is within 10 tiles (`Fly.WakeDistance`), something hurts them or the block or branch above is gone, and from then on they never stop flying. At most `MobManager.MaxRoosting` hang at once. They don't count as enemies for `MaxEnemies` until they wake, and are not removed for being off-screen.

The fungal bat (id 15) is its variant of the [fungal caves](#fungal-caves), and only appears there. It is a bit slower but stronger, with 22 health, 8 attack and 1 defense, and half of the time it leaves a fungus.

- **New enemy**: add it to `Mobs.json` with its hitbox size and a `Spawn` rule, and its sprites to `Content/Entities/<Name>`. Enemies with `AttackPower` hurt the player on contact.
- **New slime color**: add it to `Tools/GenerateSlimeSprites.ps1`, which recolors the blue slime, and run it. Then add the mob to `Mobs.json` and its sprites to `Content.mgcb`.
- **Bat sprites**: `Tools/GenerateCaveBatSprites.ps1` draws the bats, the fungal one with other colors and a mushroom on its head, and the one of the void with other colors.
- **Snail sprites**: `Tools/GenerateSnailSprites.ps1` draws both snails, the same drawing with other colors. There is one frame: the game turns it to the side it is on, also on the diagonals of slopes, and swings it around outer corners (`Snail.Slopes.cs`).
- **Stuck mobs**: a mob that chases the player but gets nowhere for 3 seconds (`Movement.StuckTime`), like behind a high wall or right above the player, goes 4 to 8 tiles away and then chases again. Zombies that are breaking a door stay at it.
- **Flying**: mobs with the movement `Fly` never stop in mid-air. Their speed changes only little by little, so to turn back they first slow down, and swoop around. They bounce off blocks, water and lava, pass through platforms, and when a block is between them and the player they fly along it for a moment to look for a way around. They appear in the air, and with a `RoostChance` in their `Spawn` rule some of them hang from a ceiling instead. The sprite `<Name>` is the one hanging, and `Walk` the flapping.
- **Leaving at dawn**: mobs with `RetreatsAtDawn` that are on the surface layer at sunrise, or when the sky clears during the day, walk off the screen, and are removed as soon as they are out of sight.
- **Held items**: a mob with a `HeldItem` rule has `Chance` of spawning with that item in its hand, held at `HandX`, `HandY` of its sprite. Light sources light the way as the mob moves; 5% of the zombies carry a torch. The item is in `Mob.HeldItem`, and always drops when the mob is defeated.
- **Worn items**: `WornItem` is the `Name` of an item that all the mobs of a kind wear. A light source lights the way, like the helmet of the miner zombie. It has to be drawn in the sprite, and only drops if it is also in `Drops`.
- **Drops**: `Drops` lists what a mob can leave when it is defeated, like `{ "Item": "Pebble", "Chance": 0.5, "Min": 1, "Max": 3 }`. `Item` is a `Name` from `Items.json`. Each line has its own chance, so a mob can leave several items or none. `Chance`, `Min` and `Max` are 1 when left out. Mobs that leave or despawn drop nothing, and mistakes in the file are reported when the game starts.
- **Debuffs**: `HitDebuff` gives a debuff to the player with each hit, like `{ "Type": "Frozen", "Seconds": 4 }` (see [Status effects](#status-effects)).
- **Sounds**: `JumpSound`, `IdleSound`, `HurtSound`, `DeathSound` and `FallSound` are names from the enum `Sound`, all optional. The last hit plays the `DeathSound` instead of the `HurtSound`, or the `HurtSound` again for mobs without one.
- **Throwing**: `Throw` lets a mob throw something at the player from a distance, like the snowballs of the evil snowman. It needs a `Name`, `Damage`, `Speed`, `Interval`, and the `MinDistance` and `MaxDistance` to the player in tiles; `Knockback` and `Sound` are optional. The mob has to be on screen with no block between it and the player. It aims at where the player is when it lets go, so moving away dodges it. The level and the difficulty change the damage as they do for hits. The sprites `Throw` (one frame, with the arm up) and `<Name>` go with the others of the mob. Only mobs that walk stand still to throw.
- **Testing**: the command `add mob 2 cur` places a zombie at the cursor, `add mob 2 5 cur` five of them side by side (up to 50), `add mob 2 cur item` one that always carries its item, `add mob 14 cur roost` a bat hanging from the block or branch above the cursor, and `set time night` brings the night.

## Ages

The player goes through ages by working better metals. Mobs only drop the ores of the ages up to theirs:

| Age | Reached by making | Mobs also drop |
|---|---|---|
| Copper | The start | Copper ore |
| Bronze | Anything of bronze at the anvil | Tin ore |
| Iron | Anything of iron or of the metal of the void at the anvil, or the steel sword | Iron ore |

Only making an item counts, not smelting ingots nor finding it. Making something of iron first skips the Bronze Age, and unlocks its drops too. Slimes and bats have a 5% chance of leaving each ore, zombies and evil snowmen 8%, and miner zombies, which leave up to 3, 25% for copper and tin and 40% for iron. A banner and a sound announce each new age.

The age is in `Player.Age` and is saved with the player, so each world has its own. In saves from before there were ages, it is that of the gear the player carries and wears (`Player.GuessAge`).

- **Items**: `Age` in `Items.json` is the age that making the item brings, and mobs don't drop the item before it, whatever their `Drops` say. Leave it out for items that don't belong to any.
- **New age**: add it to the `Age` enum, in order, and set it on its ore and its gear. Then add the ore to the `Drops` of the mobs.
- **Sound**: `Tools/GenerateAgeSound.ps1` makes it.

## Levels

The player starts at level 1 and gains experience by defeating enemies, up to level 30. Each level gives 3 health. The level is at the left of the health bar, with the experience towards the next one in a line below, and in the stats under the inventory.

Enemies have levels too, shown with their health under the cursor. A new one is at most 1 level away from the player, but always within the range of its layer, so the surface gets safer with time and going deep early is dangerous:

| Layer | Levels |
|---|---|
| Sky and surface | 1 to 8 |
| Caverns | 5 to 15 |
| Underground and underworld | 10 to 30 |

On hard they are 1 to 3 levels higher than that. The values in `Mobs.json` are those of level 1. Each level after it adds 8% of the health and 5% of the attack, but no defense, which would make weak weapons useless. That is more than the player gains, so better gear is what keeps the player ahead. Critters have no levels.

- **Experience**: an enemy gives as much as its health and its attack together, with its level. From more than 2 levels below the player it gives 20% less for each one, down to 10%. The next level takes 100 for each level the player has. Enemies that only lava or cacti hurt give none, and neither do critters.
- **Recipes**: some special ones need a level (`Level` in `Recipes.json`): the slime slayer 3, the cactus armor 5, the greater healing potion 8 and the lava ward potion 10. Metals need none, because going down for the ore is what makes them hard to get.
- **Saves**: the level is saved with the player. In saves from before there were levels, it is 1, 5 or 10 for the Copper, Bronze and Iron [Age](#ages).
- **Sound**: `Player.LevelReached` plays `level_up`, once even if several levels are gained together.
- **Balance**: all the numbers are in `LevelRules`, and what hard adds in `DifficultyRules`.
- **Testing**: the command `set level 10` changes the level of the player. `add mob` picks the level of the mobs as when they appear on their own.

## Achievements

Achievements are things to accomplish, once in each world. They give nothing but the honor. ACHIEVEMENTS in the pause menu lists them all, with the progress of those that take several steps, and a box at the top right corner tells when one is unlocked.

| Achievement | Unlocked by |
|---|---|
| First Blood | Defeating an enemy |
| Bottoms Up | Drinking a potion |
| Gear Up | Wearing a piece of armor in every slot, of any material. Accessories don't count |
| Perfect Match | Wearing a complete [set of armor](#equipment) |
| Something Special | Getting a [magical item](#magical-items) |
| Jack of All Trades | Making 25 different items by hand or at the crafting stations |
| Prospector | Carrying every kind of ore at once |
| Slime Time | Defeating one of each type of slime |
| Zombie Slayer | Defeating one of each type of zombie |
| Meltdown | Defeating an evil snowman |
| Monster Hunter | Defeating 100 enemies |
| Explorer | Visiting every biome, also the fungal caves and the void |
| Rock Bottom | Reaching the underworld |
| Veteran | Reaching level 10 |
| Legend | Reaching level 30 |

Like for experience, enemies that only lava or cacti hurt don't count. An unlocked achievement stays so, also after taking off the armor. In worlds from before there were achievements, what the player has and their level count right away, but what they did before was not written down.

- **New achievement**: add it to `Achievement.All`, with its progress and its goal. `AchievementManager` compares them twice per second. New slimes, zombies, ores and biomes become part of the goals on their own.
- **What the player has done** is in `Player.Records` (`PlayerRecords`), which is saved with the player. Add there what a new achievement has to count.

## Difficulty

The difficulty is chosen in the settings menu, is the same for every world, and takes effect right away. The values in `Mobs.json` are those of normal, and `DifficultyRules` multiplies them for the others:

| | Peaceful | Easy | Normal | Hard |
|---|---|---|---|---|
| Spawn chance | x0.5 | x0.75 | x1 | x1.5 |
| Enemies at once (slimes stop at) | 2 (1) | 4 (2) | 5 (3) | 8 (5) |
| Mob damage | none | x0.5 | x1 | x1.5 |
| Drop chance | x0.5 | x0.75 | x1 | x1.5 |
| Levels of enemies (see [Levels](#levels)) | +0 | +0 | +0 | +1 to 3 |
| Zombies break [doors](#doors) | no | no | no | yes |

Drops that are certain, like gel from slimes, stay certain on every difficulty. A drop chance above 1 is a chance to leave the drop twice. On peaceful, mobs still appear, because torches need gel, but they don't hit or give debuffs. Lava, cacti and the items that mobs carry are the same on all of them.

## Potions

Potions are brewed at the alchemy table from [wild plants](#wild-plants), a glass bottle and something else. The alchemy table (10 wood, 5 glass and 5 stone) and the bottles (2 from one glass) are made at the crafting table.

| Potion | Ingredients | What it does |
|---|---|---|
| Healing | 2 sunpetal, 1 gel | +40 health |
| Swiftness | 2 sunpetal, 1 cactus | 25% faster walking for 2 minutes |
| Ironskin | 2 paleroot, 1 iron ore | +4 defense for 3 minutes |
| Glow | 2 paleroot, 1 fungus | The player gives off light for 4 minutes |
| Spelunker | 2 paleroot, 1 copper ore | Ores up to 20 tiles away glow faintly for 3 minutes, also inside the rock |
| Greater healing | 1 emberbloom, 2 sunpetal | +80 health. Needs level 8 |
| Lava ward | 2 emberbloom, 1 paleroot | Lava does nothing for 30 seconds. Needs level 10 |

Left click drinks the selected one, wherever the cursor is, once per click. Right click on one in the inventory, the action bar or a chest drinks it from there. After a potion that heals, no other can be drunk for 30 seconds (`Potion.HealingCooldown`), and at full health they are kept. The bottle is used up.

- **New potion**: add it to `Items` and `Items.json` with a `Potion`, like `{ "Heals": 40 }` or `{ "Effect": "Swiftness", "Seconds": 120 }`, and its recipe to `Recipes.json`.
- **Sprites**: `Tools/GeneratePotionSprites.ps1` draws the potions, the bottle, the alchemy table and the icon of the cooldown.

## Status effects

Status effects help or hinder the player for a while. They are shown above the health bar as icons with the time left: green boxes for the good ones and red for the harmful ones, the debuffs. Getting one again starts its time over, but doesn't make it stronger. Different ones add up. They are not saved, and end when the player respawns.

- **Frozen**: the player turns blue, walks at half speed and jumps half as high, which is still enough to get onto a block. The hits of the ice slime give it for 4 seconds, and those of the frozen zombie for 3.
- **Broken armor**: the player has half the defense, rounded down, also of that from sets and potions. The hits of the sand slime give it for 8 seconds. The hit that gives it still counts the whole defense. `Tools/GenerateBrokenArmorSprites.ps1` draws its icon.
- **Swiftness, Ironskin, Glow, Spelunker and Lava ward**: from [potions](#potions).
- **Ores that glow**: those with `"IsOre": true` in `Tiles.json`. `OreGlow` has how bright they are, and the light fades over the last 5 tiles.
- **Healing cooldown**: no potion that heals can be drunk.
- **New effect**: add it to `StatusEffect`, and what it does to `StatusEffectRules`: any of the [bonuses](#bonuses), or something that only status effects do. Then give it with a `Potion` in `Items.json`, with `HitDebuff` in `Mobs.json`, or with `Player.AddEffect`.

## Development

This project uses several key technologies:
- **MonoGame Framework**: 2D game rendering and input handling
- **Myra**: Cross-platform GUI library for game interfaces
- **Newtonsoft.Json**: JSON serialization for game data
- **xUnit**: Unit testing framework

### Running Tests
```bash
dotnet test TileMaster.Test/TileMaster.Test.csproj
```

## Current Status

This is an **experimental prototype** rather than a complete game. The project serves as a learning platform for:
- Procedural generation algorithms
- 2D physics and collision detection
- Entity component patterns
- Game state management
- UI/UX design for games

## Contributing

As this is primarily a learning/experimental project, contributions focus on:
- Bug fixes and stability improvements
- New tile types and items
- Enhanced procedural generation
- Performance optimizations
- Additional game mechanics

Feel free to experiment with the codebase and submit pull requests for improvements!