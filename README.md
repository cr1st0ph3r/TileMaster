# TileMaster

A 2D tile-based platformer game built with MonoGame and C#/.NET. This project serves as a prototype experimenting with various game development concepts including procedural map generation, physics simulation, entity management, and crafting systems.

## Features

### Core Gameplay
- **Procedural World Generation**: Randomly generated tile-based worlds with varied terrain
- **Physics System**: Player movement with gravity, collision detection, and slope handling
- **Camera System**: Smooth camera following with chunk-based world loading
- **Lighting System**: Dynamic lighting with light sources like torches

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
- **Jump**: Spacebar
- **Inventory**: I key
- **Crafting**: C key
- **Debug Menu**: F1 key
- **Mouse**: Look around and interact with tiles/items

## Configuration

Game data is configured through JSON files in the `Data/` directory:
- **Tiles.json**: Define tile properties, textures, and behaviors
- **Items.json**: Configure items, their properties, and UI icons
- **Recipes.json**: Set up crafting recipes and requirements
- **Mobs.json**: Define entity types and their characteristics

## World Generation

A world is built by the passes listed in `WorldGeneration/WorldGenerator.cs`, in order: terrain, rock layer, dirt and rock patches, caverns, tunnels, fissures, burrows, surface entrances, cave smoothing and carving, surface lakes, cave lakes, ores and grass. The same seed always gives the same blocks, caves and lakes.

- **New block or ore**: add it to `TileType` and `Data/Tiles.json`, then add a rule to `WorldGenRules` saying which blocks it replaces, in which layers, how often and how large. A color in `ImageHelper.MapColors` makes it show in the debug image `GeneratedMap.png`.
- **New kind of feature**: implement `IWorldGenPass` and add it to `WorldGenerator.CreateDefaultPasses`. Passes that open caves draw with `WorldGenContext.Carve` and go before the smoothing pass.

## Water

Water is not a block. Each tile holds an amount of it (`CollisionTile.Water`), so it can share a tile with slopes, plants or placed items. `WaterManager` lets it fall and level out, and only looks at tiles that are awake: water at rest costs nothing until something changes next to it. There is no pressure, so water never rises. Change amounts with `WaterManager.SetWater`; the command `set tile 8 (x,y)` fills a tile (`cur` instead of the coordinates means the one under the cursor).

## Stations

Stations are placed items that make things over time, like the furnace: right-click it, put items in, and it works through them on its own, also while the window is closed or the player is far away. While it works it shows its fire and lights its surroundings. In its window, left click moves whole stacks and right click puts in one item or takes half. Mining a station gives back what is inside.

- **New recipe**: add a `Recipe` to `CraftingManager` with the name of the station and a `processingTime` in seconds. It can have several ingredients if the station has enough input slots.
- **New station**: add an item with `"InteractionType": 2` to `Items.json`. `ActiveTextureName` is drawn over it while it works, and `LightsOnlyWhenActive` ties its light to that. `ProcessingStation` takes the number of input and output slots; every station has one of each for now.
- **Sprites**: `Tools/GenerateFurnaceSprites.ps1` draws the furnace, its fire and the stone brick.

## Mobs

Mobs are defined in `Data/Mobs.json` and owned by `MobManager`, which spawns, updates and removes them. A mob with a `Spawn` rule appears on its own: each second it has `Chance` of being placed just off-screen, on the ground, where the light is at most `MaxLight`. The zombie uses 0.5, which allows the surface at night and dark caves at any time, but not places lit by torches. At most `MobManager.MaxEnemies` are alive at once, and those that stay off-screen for too long are removed.

- **New enemy**: add it to `Mobs.json` with its hitbox size and a `Spawn` rule, and its sprites to `Content/Entities/<Name>`. Enemies with `AttackPower` hurt the player on contact.
- **Leaving at dawn**: mobs with `RetreatsAtDawn` that are on the surface layer at sunrise walk off the screen, and are removed as soon as they are out of sight.
- **Held items**: a mob with a `HeldItem` rule has `Chance` of spawning with that item in its hand, held at `HandX`, `HandY` of its sprite. Light sources light the way as the mob moves; 5% of the zombies carry a torch. The item is in `Mob.HeldItem`.
- **Testing**: the command `add mob 2 cur` places a zombie at the cursor, `add mob 2 cur item` one that always carries its item, and `set time night` brings the night.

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