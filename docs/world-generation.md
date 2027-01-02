# World generation

The passes that build a world, and what is put in it afterwards.

## World Generation

A world is built by the passes listed in `WorldGeneration/WorldGenerator.cs`, in order: terrain, rock layer, desert, dirt and rock patches, tundra forest, the void, the dark forest and its wild surface, clay and mud patches, fungal chambers, the places of the geodes and of the dungeons, the caverns of the underworld, the other caverns, tunnels, fissures, burrows, surface entrances, cave smoothing and carving, geodes, dungeons, surface lakes, the lava of the underworld, lava lakes, cave lakes, the lava lakes of the void, the beds of the ones under the open sky, fungal caves, ores, grass, moss pockets, the sandstone that holds the sand over caves and the openings in the walls of large caverns. The same seed always gives the same blocks, caves and lakes.

- **New block or ore**: add it to `TileType` and `Data/Tiles.json`, then add a rule to `WorldGenRules` saying which blocks it replaces, in which layers, how often and how large. A color in `ImageHelper.MapColors` makes it show in `GeneratedMap.png`, the image that debug builds save in the folder of the game when a world is created, and one in `ExploredMap.BlockColors` in the map of the player.
- **New kind of feature**: implement `IWorldGenPass` and add it to `WorldGenerator.CreateDefaultPasses`. Passes that open caves draw with `WorldGenContext.Carve` and go before the smoothing pass.
- **New sealed place**, that no cave may open: derive it from `Enclave`, like `Geode` and `Dungeon`, and add it to `WorldGenContext.Enclaves`. Caves, tunnels and lakes then keep out of it. Leave `Enclave.Spacing` between any two of them.

## Slopes

Many steps of one tile in the ground of new worlds are [slopes](blocks.md#slopes), in stretches of 20 to 60 tiles that alternate with others that stay blocky. Sand, snow, clay and mud are always smooth. The surface has them (`WorldDecorator.AddSlopes`), and so do the floors and ceilings of the caves and moss pockets (`WorldDecorator.AddCaveSlopes`). Higher steps stay as they are, and so do blocks that hold a tree, a stalactite or a stalagmite, those of buildings, and steps in the floor under a ceiling too low to walk up them. The steps of [the dungeon](biomes.md#the-dungeon) are always smooth. Worlds made before cave slopes were added only have those of the surface.

## Structures

A few abandoned buildings stand on the surface of every new world, one for each 384 tiles of its width on average: 4 in a small world, 6 in a medium one, 8 in a big one and 16 in a huge one, or fewer if there are not enough flat places. Most of them are [houses](#houses); about one in seven is a ruin of stone brick, empty and with more holes in it than walls. All can be mined for their materials, or repaired and lived in. One of the houses is always the workshop, not far from the spawn if the ground allows it. It has a furnace, an anvil and a chest with a hammer, a slingshot with pebbles, torches, blocks for repairs, some copper ingots and sometimes [potions that teleport](equipment-and-combat.md#teleporting). The chest of the workshop is the only one on the surface. Worlds made before they were added have none, and those made before the houses have simple cabins and towers instead.

New players start with only a copper pickaxe and the [basic survival book](items-and-crafting.md#books): nothing can be mined without one, and all the recipes for pickaxes need metal. The better ones, made at the anvil, are the upgrades, and each is needed to mine the ore of the next (see [Mining](blocks.md#mining)). The hammer and the slingshot can't be made, only found in the workshop.

The caves of new worlds have buildings too, in every layer from the caverns down, with their entrance at the floor of a cave (`StructureGenerator.GenerateUnderground`). All have a chest with the loot of their depth (`Data/ChestLoot.json`), and more than half a light still burning. Some of the chests are [trapped](wiring.md#trapped-chests). Their stations can be used, or mined and taken home:

| Building | Where | Stations |
|---|---|---|
| Shelter | the caverns | |
| Storeroom | the caverns and the underground | |
| Jeweler | the caverns and the underground | [Jewelcrafting station](items-and-crafting.md#jewelcrafting) |
| Forge | the underground and the underworld | Furnace, anvil |
| Vault | the underworld | Jewelcrafting station |
| Keep, temple, spire | the caverns of [the underworld](biomes.md#the-underworld), on dry floor | |

Worlds made before a building or its furniture was added don't get it.

- **New furniture**: give the item a letter in `Structure.PlacedItems`, and write it in the plans where its top left tile goes.
- **New structure**: draw its plan in `Structure` and add it to `Structure.Ruins`, to `Structure.Underground` with its layers, or to `Structure.Underworld`. `StructureGenerator` chooses the places, wears the buildings down and fills the chest (`_loot`).

## Houses

No two houses are alike. `HousePlanner` designs each one on its own, and `HouseBuilder` puts it into the world:

- **Size**: cottages and houses of one to three floors, and narrow towers of three or four. Most have a room under the roof as well. Each floor is reached by jumping up two platforms.
- **Shape**: upper floors can stick out over the ground floor. The roof is steep or flat, and towers can have battlements instead. There can be a porch in front of the door, a side room under a lower roof or a balcony at the back, and a chimney, often with a [campfire](items-and-crafting.md#campfire) at its foot.
- **Inside**: windows, torches and [furniture](items-and-crafting.md#furniture), all of which can be taken home.
- **Wear**: nearly half are well kept, with hardly a hole in them. Others miss a few blocks, and one in five is half ruined, with less furniture and no lights.

What they are made of depends on the ground (`HouseStyle`): plaster, wood or clay brick between timber beams in the forest, sandstone brick and palm wood in the desert, boreal wood in the tundra forest, mud brick in the dark forest and void wood in the void. The roof has red or slate tiles.

The ground under a house can be uneven by up to 4 tiles. It stands on a base of stone that goes down to the ground, with steps in front of the door where that is lower. Where no house fits after some attempts, a cottage is tried.

- **New style**: add a `HouseStyle` to those of its ground. All its blocks but the ones of the walls need slopes.
- **New furniture**: add the item (see [Furniture](items-and-crafting.md#furniture)) to `HousePlanner.Furnish`, and to `Placed` in `ItemSources`.
- **New part**: draw it in `HousePlanner` like `DrawWing`, with the entrance of the house on the left; mirroring comes at the end. The tests in `HousePlannerTests` check hundreds of houses: that every floor can be reached, the door is free and nothing overlaps.

## Stalactites and stalagmites

They grow in the caves, from the ceiling and the floor, in the rock of the block that holds them: granite, or stone for all others (`SpikeAutotile`). They give nothing. When that block is mined, blown up or falls they go away with it, and so they do when the hammer makes a slope of it that is not flat on their side (`Map.RemoveLooseSpikes`). Those left floating in worlds from before this rule stay until they are mined.

## Decorations

Rocks, bones, crystals and the like lie on the ground of new worlds only to be looked at (`WorldDecorator.ScatterDecorations`). Nothing collides with them, and they give nothing. One blow breaks a whole one, and it also goes away when the ground under any part of it is mined or made a slope, or when a block or an item is placed there.

| Decoration | Lies on | Where |
|---|---|---|
| Mossy rocks | grass, also that of the dark forest | everywhere |
| Dead wood | grass, also that of the dark forest | the surface |
| Sandstone rocks | sand and sandstone | everywhere |
| Ice rocks | snow and ice | everywhere |
| Bones | sand and sandstone; stone, dirt, granite, ash, basalt and dungeon brick only in the caves | everywhere |
| Rubble, granite rubble | stone and dirt, granite | everywhere |
| Relics of miners | stone and dirt | the caverns and the underground |
| Crystals | stone and granite | the underground and the underworld |
| Fungal rocks | fungal grass and mud | the caves |

Crystals and fungal rocks give off a faint light. Each kind has five sprites, of 3x2, 2x1 and 1x1 tiles, and the wide ones are chosen more often where they fit. Worlds made before they were added have none.

- **Sprites**: `Tools/GenerateDecorationSprites.ps1` draws them.
- **New decoration**: draw it in that script, and add it to `TileType`, `Data/Tiles.json` and `ExploredMap.BlockColors`. Add its sprites to `Data/TileMap.json`, with the name of the type and a number, and their `Width` and `Height` in tiles. Then add it to `DecorationKind.All`, with its ground, its layers and its chance, and to `SoundManager.GetHitSound` if it sounds like rock.

## Traps

The levers of the secret doors are wired (`SecretDoorWirer`) and pressure plates wired to hidden traps are set in the caves and the dungeon when everything else is finished, see [Traps in the world](wiring.md#traps-in-the-world).
