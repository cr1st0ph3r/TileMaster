# Blocks

Mining, the background layer, building blocks and ores.

## Reach

Blocks can only be mined, hammered and placed up to 5 tiles away from the player (`Player.InteractionRange`), in the background too. The same goes for placed items, using them included, and for buckets. Further away nothing happens, and a message says why. `PlayerActions.CheckReach` is the check; weapons and typed commands have no such limit.

Solid blocks can't be placed where the player or a mob is, who would get stuck in them (`Map.IsSomeoneInTheWay`); a message says so. Platforms, plants and the background are in nobody's way.

## Support

The player can't start building in mid-air: a block needs a wall behind it, or a block, slope, platform or trunk at one of its four sides (`Map.IsInMidAir`). Corners are not enough. In the background the blocks around it, in front or behind, hold it too. This is only looked at when placing: what was built stays when the blocks that held it are removed, and can be continued. Typed commands and [bombs](equipment-and-combat.md#bombs) have no such limit. Seeds and placed items have their own rules.

## Mining

Each blow of a tool adds its `ToolPower` (`Items.json`) to the block, which breaks when that reaches its `Hardness` (`Tiles.json`). The table is for the plain pickaxe, which has 20 and new players no longer get. Copper has 30, bronze 40, iron 50 and the void one 70, which need fewer. Each swing is a blow, and those of the copper pickaxe are slower: 0.3 seconds instead of 0.25.

| Blows | Hardness | Blocks |
| --- | --- | --- |
| 1 | up to 20 | Leaves, plants, torches and lanterns |
| 2 | up to 40 | Dirt, clay, mud, sand, snow, glass, wooden blocks and platforms, timber beams, plaster, cactus, roof and slate tiles, mud bricks, fungal stems |
| 3 | up to 60 | Stone, ice, sandstone, clay bricks, copper ore, tree trunks, stations and chests, void dirt, ash |
| 4 | up to 80 | Granite, stone and sandstone bricks, ipe trunks, quartz of any color, stone with gemstones |
| 5 | up to 100 | Void stone, basalt bricks, leaves of the void and ash trees |
| 6 | up to 120 | Basalt |
| 7 | up to 140 | Void granite, dungeon brick |
| 20 | up to 400 | Trunks of the ash trees |
| 25 | up to 500 | Trunks of the void trees |

Grass and moss take one more, which scrapes them off. Placed items have their `Hardness` in `Items.json`.

Ores have to be mined in order, each with at least the pickaxe of the metal before it. A weaker one does nothing to them, and a message says which one is needed; the details of the ore say it too. Other blocks only take longer.

| Ore | Hardness | Weakest pickaxe | Its blows |
| --- | --- | --- | --- |
| Copper | 60 | any | 2 with the copper one |
| Tin | 60 | Copper | 2 |
| Iron | 70 | Bronze | 2 |
| Ruby, emerald, sapphire | 80 | Bronze | 2 |
| Void | 140 | Iron | 3 |

The rule is `RequiredToolPower` in `Tiles.json`, the least `ToolPower` that can mine the block. It also counts for ores that the player placed, but not for those in the background, which the hammer removes. Pickaxes found in chests skip steps.

The brick of [the dungeon](biomes.md#the-dungeon) follows the same rule: it needs the iron pickaxe, which breaks it with 3 blows. Bombs do nothing to it.

[Bombs](equipment-and-combat.md#bombs) break blocks too: the hardness says how far they dig, and `RequiredToolPower` which ores withstand them.

- **Require a pickaxe for another block**: set its `RequiredToolPower` to the `ToolPower` of the weakest one.
- **Sounds**: `Map.BlockHit` is raised by every blow to a block, and `SoundManager.GetHitSound` says what is heard. Dirt, void dirt, ash, clay, mud and their grass share the `dig_dirt` files, and rocks, ores and bricks the `rock_mine` ones; the other blocks have no sound yet. `Map.BlockBroken` is raised once the block breaks, and `SoundManager.GetBreakSound` says what is heard then: only ice has such a sound, and its earlier blows are silent. Bombs raise neither.

## Automatic selection

The Alt key turns on a mode in which the pickaxe chooses the block, so the player doesn't have to point at each one. The cursor only tells the direction, from any distance: left, right, up or down of the player, and in the corners the side it is further away from. A frame shows the block that is next.

- **To the sides** it opens a tunnel of three rows, from the feet up. **Up and down** it opens a shaft as wide as the player, normally two columns.
- The nearest block goes first, and among those at the same distance the one closest to the cursor. Only those within [reach](#reach) count.
- Trees, plants, platforms and placed items are never chosen, nor ores that need a better pickaxe: it goes on with what is behind them. With no block to choose, the pickaxe works on the tile under the cursor, as always.
- Other items are not affected. The mode is off when a world is entered.

`BlockSelector` chooses the block and `PlayerActions.GetAutoSelected` says when it is used. Alt counts when it is released (`AltTap`), so Alt + Tab doesn't switch the mode.

## Blended edges

Where two natural materials meet, the softer one spills over the edge of the harder one: ash over basalt, basalt over void dirt, void dirt over void stone, void stone over snow, snow over sand, sand over sandstone, sandstone over mud, mud over dirt, dirt over clay, clay over ice, ice over stone, and stone over granite, also that of the void. The ores, the stone with gemstones and moss count as stone. Bricks and wood keep straight edges, and so do slopes and the background. `BlendAutotile` draws the edges into the atlas when the game starts, and a tile only looks for its own when it or a neighbour changes, so each frame just draws one more sprite for each tile at a border.

The finished atlas (`GrassAutotile.ComposeFullAtlas`) is padded with empty rows so that its height is a power of two, like its width. With other sizes, lines flash between the blocks when the camera moves.

- **Blend another block**: give it a rank in `BlendAutotile.CreateRanks`. The ones above granite also need their texture in `Textures`, in the same order.

## Background

Behind each tile there is a background one, which doesn't block movement and can hold torches and lanterns. The B key, or the button next to the action bar, switches between the two: the highlighted square of the button is the layer in use. In background mode blocks are placed in the background, and the hammer removes them from there and gives them back, also those the world was generated with. Everything else works the same in both modes. A background tile can't be changed while a full block in front hides it, nor replaced without removing it first (`Map.PlaceBackgroundTile`, `Map.RemoveBackgroundTile`).

## Platforms

Platforms hold what falls onto them, and let everything through from below and from the sides. The player jumps up through them, and drops down with S + Spacebar, one platform for each press. Zombies and slimes also stand on them, and drop when the player is below. Items lie on them, and torches and stations can be placed on top. They don't stop light, water or projectiles. The rules are the same for all of them and are in `PlatformHelper`.

The wooden platform is made by hand: one piece of any [wood](#wood) gives two.

- **New platform**: add it to `TileType` and to `Data/Tiles.json` with `"IsPlatform": true` and both `IsSolid` and `IsOccupied` false, its texture to `atlas.png` and `Data/TileMap.json`, and an item with its `TileId` to `Data/Items.json`.
- **Sprites**: `Tools/GenerateWoodenPlatformSprites.ps1` draws the wooden platform and its icon.

## Ropes

A rope is the way back up from a cave, or down a shaft. It hangs from a ceiling, a trunk or a platform, not from slopes, and is made by hand from two [leaves](plants.md#trees). Using it on what holds it, or on the open tile below, hangs the first piece. Using more on any part of it makes it longer at the lower end, however far down that is.

W and S take hold of a rope and climb it. Without a key the player hangs still, also in water, and grabbing one breaks a fall. Spacebar jumps off, S + Spacebar lets go, and so does moving aside. At the lower end the player stops instead of falling. To climb down from the surface, put platforms over the shaft and hang the rope from one: the player climbs through it, in both directions. The player is wider than a block, so the way needs to be two wide. A [grappling hook](equipment-and-combat.md#grappling-hooks) gets up without a rope.

Mining a piece also brings down all that hangs from it, and mining what holds the rope brings down the whole. All of it drops in one stack at the upper end. Sand that falls on it does the same. Mobs, light, water and projectiles ignore ropes. The rules of climbing are in `RopeHelper` and `Player.UpdateClimbing`, and those of hanging in `Map.HangRope` and `Map.DropRopeUnder`.

- **New rope**: add it to `TileType` and to `Data/Tiles.json` with `"IsClimbable": true` and both `IsSolid` and `IsOccupied` false, its texture to `atlas.png` and `Data/TileMap.json`, its color to `ExploredMap.BlockColors`, and an item with its `TileId` to `Data/Items.json`.
- **Sprites**: `Tools/GenerateRopeSprites.ps1` draws the rope, the shears, the leaves and their icons.

## Wood

Each kind of tree gives its own wood. They are all worth the same: recipes ask for "Any Wood", and take them mixed (see [Recipes](items-and-crafting.md#recipes)). Only the blocks, and the [void bow and arrows](equipment-and-combat.md#ranged-weapons), are made from one of them.

| Wood | Tree | Color |
|---|---|---|
| Wood | the green trees of the forest | Brown |
| Boreal wood | the snowy pines of the [tundra forest](biomes.md#tundra-forest) | The darkest |
| Palm wood | the palms of the [desert](biomes.md#desert) | Golden |
| Ipe wood | the ipes, of any color | The lightest |
| Void wood | the dead trees of [the void](biomes.md#the-void) | Almost black, with a hint of purple |
| Quartz wood | the crystal trees of [the geodes](biomes.md#geodes) | Pale lilac, almost white |
| Ash wood | the burning trees of [the underworld](biomes.md#the-underworld) | Charred, with a reddish glow |

Pines and palms from before they had their own wood still give the common one; those that grow from now on give theirs.

- **New wood**: add its trunk and its block to `TileType`, `Data/Tiles.json`, `ImageHelper.MapColors` and `ExploredMap.BlockColors`, and the wood, with `"MaterialGroup": "Any Wood"`, and the block to `Items` and `Data/Items.json`. Add the trunk to `TreeSpecies`, also to `IsTrunk`, and to `TreeAutotile`, in `Trunks` and with a color for the bark. Then add its colors to `Tools/GenerateWoodenBlockSprites.ps1`, its textures to `Data/TileMap.json` and `Content.mgcb`, and the recipe of the block.

## Wooden blocks

Solid blocks for building, one for each kind of [wood](#wood), made by hand: one wood gives five. Like any other block it can also be placed in the background, for the walls of a cabin. The hammer turns it into [slopes](#slopes), for roofs and stairs.

- **Sprites**: `Tools/GenerateWoodenBlockSprites.ps1` draws the blocks, their slopes and their icons, and the logs of every wood but the common one.

## Slopes

The hammer turns every solid block that can be placed into a slope, except for [traps](wiring.md#traps). Each blow gives the next of its four directions, and the fifth the full block again (`Map.HammerTile`, `Map.SetSlope`). A slope can't be changed while the player or a mob is in its tile, also standing on it, or they could get stuck. Grass and [moss](plants.md#moss) also grow on slopes, and leave them as they were when scraped off (`Map.SetTileKeepingSlope`). New worlds [also have slopes](world-generation.md#slopes), of any block that has them. Walking up a slope stops where the head has no room, like at a wall (`Player.IsCeilingInTheWay`).

- **Slopes for another block**: every new solid block that can be placed needs them, unless it is a trap, or a test fails. If it is a pattern that must not turn, or stone lit from above, add it to `$blocks` in `Tools/GenerateSlopeSprites.ps1`, which cuts the four directions out of the block, and its four textures to `Data/TileMap.json`, like those of `StoneSlope`. Otherwise one texture is enough, named like its `TileType` plus `Slope` and filled at the right and bottom (/): the game turns it for the other three directions. With `Alt` there is one texture for each direction, each turned counterclockwise as many times as the game will turn it back.
- **Sprites**: `Tools/GenerateSlopeSprites.ps1` draws the slopes of stone, granite, sandstone, ice, bricks, glass, ores, quartz, basalt and the stones of the void. Run it again after changing the texture of one of them. The scripts of the other blocks draw their own.

## Doors

The wooden door is made at the crafting table from 6 of any wood. It is one tile wide and three high, and stands on the floor below the tile that is clicked, anywhere in the doorway. Right-click opens and closes it, and so does a [signal](wiring.md#wired-doors). While it is closed nothing gets through: neither the player, nor mobs, projectiles or items. Light and water do. It doesn't close while someone is in the way, and is placed open if the player stands there. The pickaxe takes it down and gives it back.

On hard [difficulty](mobs.md#difficulty), zombies hit the closed door between them and the player once a second. Each blow takes their `DoorDamage` (`Mobs.json`) from its `Hardness` (`Items.json`): eight of them destroy it, and leave nothing. The blows add up, also with those of the pickaxe, until the door is taken down or its part of the world is unloaded.

The [secret door](wiring.md#secret-doors) of the dungeon only opens with a signal.

- **New door**: add an item with `"IsInteractive": true` and `"InteractionType": 3` to `Items.json`, with an `OpenTextureName` for when it is open.
- **Sprites**: `Tools/GenerateWoodenDoorSprites.ps1` draws the door, closed and open, and its icon.

## Roof tiles

A block of red clay tiles for decoration, baked from [clay](#clay-and-mud) in the furnace: one clay gives one, in half a second. It can also be placed in the background, and the hammer turns it into slopes whose tiles stay in line with the blocks around.

Slate tiles are the same in blue-gray, split from stone at the crafting table: one for each.

- **Sprites**: `Tools/GenerateRoofTilesSprites.ps1` draws both blocks, their slopes and their icons.

## Plaster and timber beams

What [houses](world-generation.md#houses) are made of, both from the crafting table. Plaster is a bright wall: one clay and one sand give four. Timber beams are dark, squared trunks with upright grain, for posts and corners: one of any wood gives three. Both can be placed in the background, and the hammer turns them into slopes.

- **Sprites**: `Tools/GenerateHouseBlockSprites.ps1` draws both blocks and their icons. Run `Tools/GenerateSlopeSprites.ps1` after it for their slopes.

## Clay and mud

Soft materials for recipes. Patches of both are scattered in the dirt, from the surface down, and fewer in the rock below (`WorldGenRules.Soils`). All water that reaches the open sky has a bed of them two to four blocks thick, also in the desert and the tundra forest but not in [the void](biomes.md#the-void) (`LakeBedPass`); lakes that are only in caves don't. The furnace bakes clay into [roof tiles](#roof-tiles), and dries two mud into one clay. At the crafting table, one of either makes one clay brick or mud brick, harder blocks for building; not in the furnace, which only makes the first recipe that its input allows. Both can be placed back, also in the background, and the hammer turns them into slopes. Only [fungal grass](biomes.md#fungal-caves) grows on mud, and nothing on clay. On the surface they don't count when `BiomeFinder` looks for the biome of a place. Worlds made before they were added have none.

- **Sprites**: `Tools/GenerateClaySprites.ps1` draws both blocks, their slopes, their bricks and the icons.

## Iron ore

Veins of iron ore run through the stone of the rock layers, few near the top and more in the depths (`WorldGenRules.Ores`). Mining it gives the ore, which can be placed back like any other block. The furnace smelts two of them into an iron ingot, in 2 seconds. Worlds made before it was added have none.

- **Sprites**: `Tools/GenerateIronOreSprites.ps1` draws its three textures and its icon, and `Tools/GenerateIronIngotSprites.ps1` the ingot.

## Gemstones in the stone

Small veins of rubies, emeralds and sapphires, of 3 to 7 blocks each, are scattered in the stone of the lower part of the map (`WorldLayer.Deep`, `WorldGenRules.Ores`). Mining a block gives the [gemstone](items-and-crafting.md#jewelcrafting) itself, ready to use, so the block can't be placed back nor made into a slope. It needs the bronze pickaxe, and glows with the spelunker effect like the ores. Worlds made before they were added have none, but the gemstones can still be cut from quartz.

- **New vein of a fixed size**: use `DepositShape.Cluster` in its rule, with `MinTiles` and `MaxTiles`. Veins of the same block never touch each other.
- **Sprites**: `Tools/GenerateGemstoneOreSprites.ps1` draws the three textures of each.

## Copper, tin and bronze

Copper is the first metal: it is found in the rocks of the dirt layer and in the upper rock. Tin starts in the upper rock. The furnace smelts two ores into an ingot in 2 seconds, and melts 3 copper and 1 tin ingot into 4 of bronze in 3 seconds. Worlds made before they were added have none.

The anvil makes armor (see [Equipment](equipment-and-combat.md#equipment)), a sword and a pickaxe of copper, bronze, iron (see [Iron ore](#iron-ore)) and the metal of [the void](biomes.md#the-void). Tin is only good for bronze. Working at the anvil teaches [blacksmithing](progression.md#secondary-skills).

| | Ingots | Wood | Plain, for comparison | Copper | Bronze | Iron | Void |
|---|---|---|---|---|---|---|---|
| Sword, damage | 6 | 1 | - | 15 | 20 | 26 | 42 |
| Pickaxe, mining power | 8 | 3 | 20 | 30 | 40 | 50 | 70 |

Before any metal there is the wooden sword, with a damage of 5, made from 8 wood at the crafting table.

The steel sword is the best one without going into the void, with a damage of 32. It takes twice the iron of the iron sword: 12 iron ingots and 1 wood.

Swords push back what they hit (`WeaponKnockback` in `Items.json`). Most have 2, the light cactus sword 1, the iron sword 3 and the steel sword 4, the strongest push of all.

- **Sprites**: `Tools/GenerateCopperAndTinOreSprites.ps1` draws the ores from those of the iron ore, and `Tools/GenerateMetalGearSprites.ps1` everything made of metal.
- **New metal**: add its colors to `GenerateMetalGearSprites.ps1`, its ore as any other block (see [World Generation](world-generation.md#world-generation)) with the [pickaxe it needs](#mining), and its items, recipes and set to the files in `Data`. Its ingot has `"IsIngot": true`, and its recipes an `Experience`.
