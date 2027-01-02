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
- **Windows** or **Linux**, 64-bit, with OpenGL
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
   dotnet run --project TileMaster/TileMaster.csproj
   ```

### Linux

Make a build for Linux on any system. It brings its own .NET:

```bash
dotnet publish TileMaster/TileMaster.csproj -c Release -r linux-x64 --self-contained -o publish/linux
```

Copy the folder to the Linux computer and start the game from inside it, because it looks for its data and keeps the worlds in the current folder:

```bash
chmod +x TileMaster
./TileMaster
```

To build on Linux instead, the fonts in `TileMaster/Content/Fonts` (Arial and VCR OSD Mono) must be installed there.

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
├── Tools/                 # Scripts that draw the sprites
├── docs/                  # How each part of the game works
└── TileMaster.sln        # Solution file
```

## Controls

The game features standard platformer controls:
- **Movement**: Arrow keys or WASD
- **Jump**: Spacebar. The longer it is held, the higher the jump
- **Drop through a platform**: S + Spacebar
- **Climb a rope**: W and S. Spacebar jumps off, S + Spacebar lets go
- **Select an action bar item**: 1 to 9 and 0 keys (0 is the tenth slot), or the mouse wheel
- **Inventory and equipment**: E key
- **Close all windows**: Esc key. With none open it pauses the game, from where you can save and exit to the main menu. In a menu it goes one step back
- **Move a stack to or from a chest**: Shift + left click on it, in the chest, the inventory or the action bar, while the chest is open
- **Items in slots**: Left click selects or moves the item, right click uses it: reads a book, drinks a potion or puts on armor, in the inventory, the action bar or a chest. In the window of a station, right click moves a part of the stack
- **Grappling hook**: Q key, with one in the inventory. Shoots it at the cursor, and lets go of it. W pulls you up to it, A and D swing, and a jump also lets go (see [Grappling hooks](docs/equipment-and-combat.md#grappling-hooks))
- **Put back the item at the cursor**: Q key, before it shoots the grappling hook. It returns to the action bar or the inventory, and what doesn't fit is dropped on the ground
- **Crafting**: C key, for recipes that need no station
- **Background mode**: B key, or the button next to the action bar
- **Wires**: with pliers in the hand, left click lays wire and right click cuts it. The button at the left of the action bar chooses the color (see [Wiring](docs/wiring.md#pliers))
- **Automatic block selection**: Alt key. The pickaxe mines the nearest block in the way, towards the side the cursor is at (see [Mining](docs/blocks.md#automatic-selection))
- **Skills**: K key, or the button at the top, from level 3 on (see [Skills](docs/progression.md#skills))
- **Mob almanac**: L key, or the button at the top. Tells all about the enemies the player has defeated 50 times, and the bosses defeated once (see [Almanac](docs/progression.md#almanac))
- **Item list**: I key, or the button in the debug window. What every item does and where it comes from, for debugging (see [Item list](docs/items-and-crafting.md#item-list))
- **World map**: M key. Shows the explored parts of the world
- **Debug Menu**: F1 key
- **Mouse**: Look around and interact with tiles/items. While the cursor carries an item taken from a slot, clicking the world uses that one instead of the selected one

## Configuration

Game data is configured through JSON files in the `Data/` directory:
- **Tiles.json**: Define tile properties, textures, and behaviors
- **Items.json**: Configure items, their properties, and UI icons
- **ItemSets.json**: Define the bonuses for wearing certain items together (see [Equipment](docs/equipment-and-combat.md#equipment))
- **Recipes.json**: Set up crafting recipes and requirements (see [Recipes](docs/items-and-crafting.md#recipes))
- **Fishing.json**: Define what can be fished, and where (see [Fishing](docs/fishing.md))
- **Mobs.json**: Define entity types and their characteristics

## Documentation

How each part of the game works, and how to add to it:

- [Architecture](docs/architecture.md): how the game is put together: the loop, who owns which state, and the settings.
- [Worlds and saving](docs/worlds.md): world files and sizes, autosave, the save format and the explored map.
- [World generation](docs/world-generation.md): the passes that build a world, and what is put in it afterwards.
- [Biomes](docs/biomes.md): the places of the world, each with its blocks, mobs and landscape.
- [Weather and liquids](docs/weather-and-liquids.md): rain and snow, water, buckets and lava.
- [Plants](docs/plants.md): everything that grows: grass, trees, moss and wild plants.
- [Blocks](docs/blocks.md): mining, the background layer, building blocks and ores.
- [Wiring and traps](docs/wiring.md): wires, pliers, pressure plates, levers, wired doors, and the traps of the caves and the dungeon.
- [Items and crafting](docs/items-and-crafting.md): recipes, stations, dropped items, light sources, the campfire, furniture, books and the item list.
- [Equipment and combat](docs/equipment-and-combat.md): what the player wears, enchants, shoots, casts and drinks, the bonuses it gives, and grappling hooks.
- [Mobs](docs/mobs.md): enemies, critters and companions: spawning, behavior, drops and difficulty.
- [Events](docs/events.md): what now and then happens to the whole world for a night, like the nightmare.
- [Fishing](docs/fishing.md): the rod, bait, what lives in which water, what fish are good for, and the bug net.
- [Progression](docs/progression.md): ages, levels, skills, achievements and the almanac of enemies.

## Development

This project uses several key technologies:
- **MonoGame Framework** (DesktopGL): 2D game rendering and input handling, the same on Windows and Linux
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
