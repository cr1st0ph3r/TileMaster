# Weather and liquids

Rain, snow and fog, water, buckets and lava.

## Weather

`WeatherCycle` holds the weather of the world: sunny, overcast, rainy or rainy with fog. It changes on its own every few minutes, day and night, with clouds always before the rain, and is saved with the world. During the day an overcast sky lets 75% of the light through, and a rainy one 50%; nights are as dark as always. It only rains in the forest and the dark forest: in the tundra forest it snows instead, just as dark, and in the desert and [the void](biomes.md#the-void) a rainy world is overcast. The void also takes away 80% of the light of any day, and leaves its nights just as dark (`VoidDaylight`, `VoidMoonlight`). The trees of the [dark forest](biomes.md#dark-forest) take 20% of any light, also at night (`DarkForestLight`). In caves the last biome of the surface still counts.

Rain lets zombies appear on the surface during the day, because its light is within their `MaxLight` (see [Mobs](mobs.md#mobs)). The raincoat zombie only appears while it rains. An overcast day is too bright for zombies to appear, but those already there stay until the sky clears. The drops (`RainManager`) are only for show: they stop at blocks and water, and leave no water behind. So do the flakes of snow (`SnowManager`), which are slower and make no sound. Rain also keeps the player and the mobs under the open sky from [burning](equipment-and-combat.md#status-effects) (`Map.IsRainedOn`), but doesn't put out torches. The sound of the rain replaces the one of the forest, but is not heard in caves. The command `set weather <sunny|overcast|rainy|foggyrain>` changes the weather.

One of every three rains is foggy (`Weather.FoggyRain`). It does all that a normal rain does, and is just as dark. In the tundra forest it is snow with fog, and in the desert and the void it is overcast, without fog. `FogManager` draws the fog, which is only for show: most of it is behind the blocks and hides the landscape, and a thin veil covers what is under the open sky and thins out below roofs and overhangs, but doesn't enter places with a wall behind, like caves and houses. `WeatherCycle.FogAmount` fades it in and out.

## Water

Water is not a block. Each tile holds an amount of it (`CollisionTile.Water`), so it can share a tile with slopes, plants or placed items. `WaterManager` lets it fall and level out, and only looks at tiles that are awake: water at rest costs nothing until something changes next to it. There is no pressure, so water never rises. It [puts out torches](items-and-crafting.md#light-sources). Change amounts with `WaterManager.SetWater`; the command `set tile 8 (x,y)` fills a tile (`cur` instead of the coordinates means the one under the cursor).

The iron bucket moves liquids around. It is made at the anvil from 3 iron ingots (see [Iron ore](blocks.md#iron-ore)). There is one item per content (`BucketLiquid` in `Items.json`: 0 empty, 1 water, 2 lava), and using a bucket swaps the item in its slot for another. A bucket holds one full tile, taken from the tiles connected to the chosen one, up to 3 away. `Tools/GenerateBucketSprites.ps1` draws the icons.

## Lava

Lava works like water: it is the same amount on each tile, with `CollisionTile.IsLava` set, moved by the same `WaterManager`. World generation puts it only in the caves of the depths, below `WorldGenContext.LavaLevel` (`LavaLakePass`), most of it in [the underworld](biomes.md#the-underworld), and in [the void](biomes.md#the-void). It glows, and burns the player and the mobs that touch it (`Entity.LavaDamage`), who also go on [burning](equipment-and-combat.md#status-effects) for 3 seconds after they leave it. Dropped items that fall into it are destroyed where it covers more than half of the tile (`PickupManager.MinLavaDepth`), unless they are already flying to the player. In shallower lava they stay on the ground. Grass and tall grass up to 2 tiles away from it die, and don't grow back while it is there (`GrassManager.LavaRange`). Lava that touches water turns to stone. The command `set tile 21 (x,y)` fills a tile with it.

- **Sprites**: `Tools/GenerateLavaSprites.ps1` draws its texture.
