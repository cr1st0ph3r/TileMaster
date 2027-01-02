# Biomes

The places of the world, each with its blocks, mobs and landscape.

## Sizes

The desert, the tundra forest, the void and the dark forest are as many times wider and deeper as the world is wider (`WorldGenContext.GetWidthScale`), so they take the same share of the surface in every size. The desert and the tundra forest count from a small world, and the void and the dark forest from a medium one, the smallest with room for all of them. The fungal caves, geodes, dungeons and caverns of the underworld keep their size, and larger worlds have more of them.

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

Ice is slippery, also as a slope and where the player places it: walking speed is gained as usual, but the player slides over six tiles before stopping from a full walk, instead of two, and takes longer to turn around. One foot on another block is enough to brake normally, and so is being in the air. Mobs don't slip. To make another block slippery, set its `Grip` in `Tiles.json` below 1 (`Player.GetGrip`).

The landscape behind it is also its own, with snowy mountains, snowfields and pines (see [Landscapes](#landscapes)).

At night, and while it [snows](weather-and-liquids.md#weather), the frozen zombie appears here besides the normal one. It is slower but tougher, its hits [freeze](equipment-and-combat.md#status-effects) the player, and it leaves snow and ice.

The evil snowman appears at the same times, but only about a third as often. It is stronger than any zombie but those of [the void](#the-void) and [the underworld](#the-underworld): 90 health, 22 attack and 5 defense. From 5 to 22 tiles away it stops to throw snowballs at the player, each doing 12 damage, and in between it keeps coming. Up close it hits on contact, which also freezes. It always leaves 3 to 6 snow, and 15% of the time a frozen core, a material that no recipe uses yet.

Any enemy defeated here, also a normal slime or zombie, has a 0.5% chance to leave the [ice bow](equipment-and-combat.md#ranged-weapons) (`BiomeDropRules`).

- **Sprites**: `Tools/GenerateTundraSprites.ps1` draws the snow, its slope, the ice and their icons, `Tools/GenerateFrozenZombieSprites.ps1` the zombie, and `Tools/GenerateEvilSnowmanSprites.ps1` the snowman, its snowball and the frozen core.

## Fungal caves

The fungal biome is a stretch of the caves of every new world, far below the surface: at least one, and more in bigger worlds. In the middle there is a huge chamber, more than 100 tiles wide unless there is no room for it, with hills on its floor, sometimes a small lake, and ledges in mid-air (`FungalChamberPass`). Tunnels link it to at least five of the caverns around it. `FungalPass` follows them for 50 to 80 steps from its sides, and turns the stone, dirt and clay around them into mud. Worlds made before it was added have none.

Fungal grass covers the mud that touches the air, also on ceilings and under blocks, where other grass doesn't grow. It grows, spreads and is scraped off like the grass of the surface, but only on mud (`GrassManager.GetSoilOf`), and it gives off green light. So do its small plants and the caps of the fungal trees.

Fungal trees are giant mushrooms (`TreeShape.Mushroom`), planted when the world is made (`WorldDecorator.PlantFungalTrees`). They come down like the other trees, and each piece of stem gives 1 or 2 fungus. Fungus is also their seed: planted on flat fungal grass, it grows into a new one in the same time as a [sapling](plants.md#trees), if there is room for it. The fungal zombie, slime, bat and brute only appear here, and leave fungus too. At the crafting table, 5 fungus and 2 wood make a fungus lamp: a steady green light at full brightness, placed or in the hand like the [lantern](items-and-crafting.md#light-sources).

The fungal brute (id 31) is a hulk under a huge mushroom, 3 tiles wide and tall, that behaves like the [evil snowman](#tundra-forest). It appears about a third as often as the other mobs of the caves, but it is much stronger: 120 health, 26 attack and 7 defense, and attacks push it only half as far (`KnockbackFactor`). It is slow. From 5 to 20 tiles away it stops to throw globs of amber sap, each doing 14 damage, and in between it keeps coming. Up close it hits on contact, which also breaks the armor for 4 seconds. It always leaves 3 to 6 fungus, and ores more often than the others.

- **Sprites**: `Tools/GenerateFungalBruteSprites.ps1` draws the brute and its glob. `Tools/GenerateFungalSprites.ps1` draws the grass slope, the plants, the fungus, also planted, its lamp and the zombie, `Tools/GenerateSlimeSprites.ps1` the slime and `Tools/GenerateCaveBatSprites.ps1` the bat. `GrassAutotile` recolors the grass and `TreeAutotile` draws the trees when the game starts.

## Dark forest

The dark forest is a wild version of the forest: giant trees with vines on the surface, and below it a shaft full of mud. Every new world has one, 340 to 460 tiles wide in a medium world and more in larger ones (see [sizes](#sizes)). It goes straight down for half of its depth, then narrows to a tip in the bottom half of the map (`DarkForestPass`, `DarkForest`). It is where the spawn, the desert, the tundra forest and the void leave room for it (`SurfaceRoom`). Small worlds have little, so there it is smaller and doesn't reach as deep, and one with less than 90 tiles left has none. Worlds made before it was added have none.

Everything that would be dirt or stone in it is mud, also in the background, except for some patches of stone, where its ores are. Its caves are the same as elsewhere. Geodes, fungal caves and moss keep out of it. Dungeons do too, unless there is no room for a big one elsewhere: then one can lie in the narrow part (`DungeonSitePass`).

Its surface is wild and full of hollows (`DarkForestSurfacePass`), in worlds made since this was added. On top of rough ground, three landforms take turns:

- **Arches**: steep hills with a chamber inside, open to one side or to both.
- **Ledges**: plates of ground with open space below, on one or two pillars, or floating.
- **Hollows**: pits whose edges hang over them, with a way down on one side.

Most can hold a pool, on top or on their floor. They stay dry where a cave drains them. The sky shows through the larger openings, in a ragged frame of background wall. Trees only grow on the top of it all. Mountains are lowered inside the forest, and where there is still no room up to the sky layer, a hollow takes the place of an arch or a ledge.

- **Another landform**: add it to `Landforms` in that pass, with its width. Raise ground with `SetSurface`, open it with `WorldGenContext.Carve`, and add the places for water to `WorldGenContext.Pools`.

Its lime green grass covers all mud that touches the air, also on ceilings. It follows the rules of [fungal grass](plants.md#grass), but it gives off no light, so the caves are dark. Its enemies leave its [seed](plants.md#grass-seeds).

Four of every five trees are giants (`TreeShape.Giant`), over 40 tiles tall, with a trunk two tiles wide and branches on both sides. They give common wood, and a tree seed planted on this grass grows into one too, if there is room. Their branches never grow into those of another tree, so a seed planted close to one becomes a smaller tree, or waits. [Vines](plants.md#vines) hang from them everywhere. The trees are so dense that it is always 20% darker here than in the forest, day and night and in any weather (`WeatherCycle.DarkForestLight`).

`BiomeFinder` tells the biome from the grass: at least 10 blocks of it around (`MinMudGrass`), on the surface and in the caves. It rains here like in the forest, whose landscape and sounds it shares.

Five enemies live only here, among the common zombies, slimes and cave bats:

| Enemy | Id | Where and when | Health | Attack | Defense | Speed |
|---|---|---|---|---|---|---|
| Moss slime | 41 | surface and caves, any time | 50 | 13 | 3 | 130 |
| Overgrown zombie | 42 | surface at night or in the rain, caves any time | 60 | 17 | 4 | 80 |
| Hornet | 43 | surface by day | 25 | 9 | 1 | 190 |
| Vine spider | 44 | under leaves, branches and ceilings, in the dark | 40 | 15 | 2 | 140 |
| Treant | 45 | surface, any time | 180 | 28 | 8 | 50 |

- The **overgrown zombie** heals 3 health per second once nothing has hurt it for 4 seconds (`Mob.RegenerationDelay`), so finish what you start.
- The **hornet** swoops like a bat and can be heard buzzing before it is seen, and its sting [poisons](equipment-and-combat.md#status-effects). At most two are around at once, and they leave when the night or clouds come.
- The **vine spider** hangs still on a thread among the vines, and drops when the player walks underneath (`Ambush`). Its bite poisons too. From then on it chases on foot. Those that still hang in the morning stay there.
- The **treant** is rare, and there is only one at a time. It is slow and attacks hardly push it. It throws logs from 5 to 22 tiles away (16 damage), and always leaves 5 to 10 wood, often with tree seeds.

It has no critters nor fish of its own yet. Until then those of the forest are on its surface, and those of the plain caves below (`BiomeFinder.GetSharedLife`). The enemies of the forest, like the raincoat zombie, stay in the forest.

- **Another enemy**: give it `"Biome": "DarkForest"` in its `Spawn` rule (see [Mobs](mobs.md#mobs)), and the grass seed in its `Drops`.
- **Its own critters or fish**: to keep those of the forest out, remove the biome from `BiomeFinder.GetSharedLife`.
- **Enemy sprites**: `Tools/GenerateDarkForestMobSprites.ps1` draws them and the icon of the poison, and `Tools/GenerateSlimeSprites.ps1` the moss slime. Run `GenerateZombieSprites.ps1` first if the zombie changes.
- **Sprites**: `Tools/GenerateDarkForestSprites.ps1` draws the slope of the grass, its plants and the vines. `GrassAutotile` recolors the grass and `TreeAutotile` draws the trees when the game starts.

## The void

The void is the most dangerous place of a new world: a dark and barren shaft of ground, 340 to 440 tiles wide in a medium world and more in larger ones (see [sizes](#sizes)), that goes from the surface down to the depths, with steep sides and a round bottom (`VoidPass`, `VoidLand`). It is where the spawn, the desert and the tundra forest leave room for it (`SurfaceRoom`). Small worlds have little, so there it is narrower, and one with less than 110 tiles left has none. Hills, caves and lakes are the same as elsewhere, but half of its bodies of water, on the surface and in the caves, are lava instead (`VoidLakePass`). Its only metal is void ore, and it has no moss. Worlds made before it was added have none.

Only 20% of the light of the day gets through its sky, and it never rains (see [Weather](weather-and-liquids.md#weather)). The biome counts both on the surface and in the caves, and so does its music, which is heard instead of the sound of the caves (`SoundManager.GetAmbience`).

| Block | Instead of | Hardness |
| --- | --- | --- |
| Void dirt | Dirt | 60, twice as much |
| Void stone | Stone | 100, twice as much |
| Void granite | Granite, in veins | 140, twice as much |
| Void ore | Iron ore, in veins | 140, twice as much |
| Trunk of a void tree | Tree trunk | 500, ten times as much |

Recipes that need stone don't take the one of the void.

Void ore is found nowhere else, and no mob drops it. Mining it takes at least the iron pickaxe (see [Mining](blocks.md#mining)). Its veins run through the void stone, more in the depths (`WorldGenRules.Ores`). The furnace smelts two into a void ingot in 3 seconds. The anvil makes the best armor, sword and pickaxe of them (see [Copper, tin and bronze](blocks.md#copper-tin-and-bronze) and [Equipment](equipment-and-combat.md#equipment)): 34 ingots for everything, or 68 ores. The void pickaxe breaks any rock of the void with two blows, and the trunk of a void tree with 8. Voids made before it was added have none.

Void grass covers the void dirt that faces the sky, and is the only one that grows on it. It gives off a faint purple light, like the plants over it, too dim to keep any mob away. Lava doesn't harm it, and it even grows below it (`GrassManager`).

The trees are crooked and almost bare (`TreeShape.Dead`), and there are few (`WorldDecorator.PlantVoid`). They give void [wood](blocks.md#wood). A tree seed planted on void grass grows into one.

No mob from elsewhere appears here, only three of its own, which drop more ore than any other and leave a ring twice as often:

| Mob | Id | Health | Attack | Defense | Speed |
|---|---|---|---|---|---|
| Void slime | 16 | 160 | 34 | 10 | 170 |
| Void zombie | 17 | 200 | 40 | 12 | 110 |
| Void bat | 18 | 80 | 24 | 6 | 210 |

They appear at any time of the day, as it is always dark enough, and don't leave at dawn. The zombie breaks doors twice as fast as the others.

- **Sprites**: `Tools/GenerateVoidSprites.ps1` draws the blocks and the ore, their icons, the plants and the zombie, `Tools/GenerateMetalGearSprites.ps1` the ingot, `Tools/GenerateSlimeSprites.ps1` the slime, `Tools/GenerateCaveBatSprites.ps1` the bat, and `Tools/GenerateWoodenBlockSprites.ps1` the wood. `GrassAutotile` recolors the grass and `TreeAutotile` draws the trees when the game starts.

## The underworld

At the very bottom of every new world lie the caverns of the underworld: a row of huge open spaces of ash and fire, one for each 256 tiles of its width, so 6 in a small world, 12 in a big one and 24 in a huge one. Together they are almost as wide as the map, but there is always rock between them, so to go from one to the next the player has to climb back to the caves or dig (`UnderworldPass`, `UnderworldCavern`). Three tunnels lead down into each (`TunnelPass.LinkUnderworld`). Worlds made before it was added have none.

Don't confuse the two meanings of the word in the code: `Layer.Underworld` is the depths, all the rows below the underground, and `Biome.Underworld` only these caverns.

Nothing else is down there: the void, the geodes and the other caverns stay above it (`UnderworldPass.MaxReach`), and there is no water. The hollows of the floor are lakes of lava (`UnderworldLakePass`). The background is open, with a frame of ash, and the last rows of the map (`Global.EmberRows`) glow in it like embers, so the caverns are never quite dark (`TileShadeManager`).

| Block | Hardness | Where |
| --- | --- | --- |
| Ash | 50 | The floor |
| Basalt | 120, twice as much as stone and more | The rock around the caverns |
| Basalt brick | 100 | The buildings, or a basalt in the furnace |
| Trunk of an ash tree | 400 | |

Recipes that need stone don't take basalt. Ash grass covers the ash. It shines a faint orange, and like void grass it doesn't mind [lava](weather-and-liquids.md#lava), and even grows below it. The ash trees are charred, with embers instead of leaves (`TreeShape.Burning`, `WorldDecorator.PlantAshTrees`). They give ash [wood](blocks.md#wood), and a tree seed planted on ash grass grows into one.

The keep, the temple and the spire, of basalt brick, stand on the dry floor. Each has a chest with the loot of the depths (see [Structures](world-generation.md#structures)).

No mob from elsewhere appears here, only three of its own, also in the light:

| Mob | Id | Health | Attack | Defense | Speed |
|---|---|---|---|---|---|
| Lava slime | 23 | 80 | 20 | 6 | 160 |
| Lava zombie | 24 | 100 | 25 | 8 | 105 |
| Lava bat | 25 | 40 | 15 | 3 | 200 |

They are the strongest of their kind after those of the void. Their hits can set the player on [fire](equipment-and-combat.md#status-effects). Lava does nothing to them (`ImmuneToLava` in `Mobs.json`), nor does burning, so fire arrows only do the damage of the shot. The slime hops across lava as the others do on water. They leave coal, ash, basalt, ash wood and ores.

`BiomeFinder` tells the biome from the ash behind the place or the most common block around it. The caverns are taller than it looks, so where there is only air around, the ground below decides.

- **Sprites**: `Tools/GenerateUnderworldSprites.ps1` draws the blocks, their icons, the plants and the zombie, `Tools/GenerateSlimeSprites.ps1` the slime, `Tools/GenerateCaveBatSprites.ps1` the bat, `Tools/GenerateWoodenBlockSprites.ps1` the wood, and `Tools/GenerateSlopeSprites.ps1`, run after them, the slopes of the basalt.
- **Music**: it has none yet, and is as silent as the rest of the depths. To give it some, add it to `SoundManager.GetAmbience`.

## Geodes

A geode is a huge, flat and hollow ellipse of quartz, 184 to 216 tiles wide and half as high, sealed in the rock between the dirt and the lava. Every new world has at least three where there is room, one of each color, and more in big worlds (`GeodeSitePass`, `GeodePass`). Even the smallest is bigger than a screen of 1920 x 1080, so mobs can appear off the screen wherever the player stands: keep it so when changing `MinRadiusX`. Each is of a single color: clear quartz, amethyst (purple) or citrine (golden). No cave leads into one, as the tunnels go around them (`Geode.GoAround`), so the player has to dig through the shell. Inside there is a platform from wall to wall, a gap in it that leads down to a pool, and some small islands in the air above. Crystals of all sizes point inwards from the shell, and others hang from the platform and the islands, so nothing in it is smooth (`GeodePass.GrowCrystals`). Those in the pool stay under water, so they never close the way along it. No buildings, moss or stalactites are found there. Worlds made before they were added have none.

The three colors are different blocks but otherwise the same: a bit harder than granite, they give themselves, and can be placed, also in the background, and made into [slopes](blocks.md#slopes). The [jewelcrafting station](items-and-crafting.md#jewelcrafting) cuts them into gemstones. For `BiomeFinder` they are all one. The whole geode has a background of quartz, so below the surface layer a place with quartz behind it is a geode, up to the shell, and so is one where quartz is the most common block around (see [Mobs](mobs.md#mobs)). There its own music is heard instead of the sound of the caves (`SoundManager.GetAmbience`). The quartz slime only appears here, also in the light of the crystals. It leaves gel, often clear quartz, and now and then a crystal seed, a ruby, an emerald or a sapphire (see [Mobs](mobs.md#mobs)).

The quartz guardian is a rare golem that behaves like the [evil snowman](#tundra-forest), but it is the strongest enemy outside [the void](#the-void): 260 health, 36 attack and 12 defense. While the player is in a geode one appears about every 2 minutes, never while another is alive, and about half of them in the caves outside, where they can't get in. From 5 to 24 tiles away it stops to throw quartz shards, each doing 22 damage, and in between it keeps coming. Its hits on contact also [break the armor](equipment-and-combat.md#status-effects) for 8 seconds. It always leaves 5 to 10 clear quartz, and each half of the time amethyst, citrine and crystal seeds. Rubies, emeralds and sapphires have a 25% chance each. It has a 1% chance to leave a ring of might, and the same for one of resilience.

The other mobs of the caves appear too, where it is dark enough.

Crystal trees grow on the platform and the islands (`TreeShape.Crystal`, `WorldDecorator.PlantCrystalTrees`). Instead of leaves they have big crystals that give off light of the color of the geode: white, purple or golden. They come down like the other trees. The trunk gives [quartz wood](blocks.md#wood), the same in the three colors, and has a 10% chance of a crystal seed; the crystals give nothing. The seed is planted on flat quartz, also on quartz that the player placed elsewhere, and grows in the same time as a [sapling](plants.md#trees) if the whole tree fits. The quartz under it decides the color (`TreeSpecies.FromQuartz`). Geodes made before the trees were added have none, but the quartz slime can leave the seed.

- **Sprites**: `Tools/GenerateQuartzSprites.ps1` draws the blocks, the seed, the sapling and their icons, and `Tools/GenerateSlopeSprites.ps1`, run after it, the slopes. `Tools/GenerateQuartzGuardianSprites.ps1` draws the guardian and its shard.
- **New color**: add its block like any other (see [World Generation](world-generation.md#world-generation)), with its colors in `GenerateQuartzSprites.ps1`, and to `Geode.Colors`, `BiomeFinder.GetGround` and `MossPocketPass`. Its trees need a crystal in `TileType`, `Data/Tiles.json` (with its light), `ImageHelper.MapColors` and `ExploredMap.BlockColors`, and in `TreeSpecies.Crystals` (in the order of `Geode.Colors`), `TreeSpecies.IsLeaf`, `TreeAutotile.CrystalTypes` and `GetPalette`, and `SoundManager.GetHitSound`.

## The dungeon

A dungeon is a maze of rooms of dungeon brick, sealed in the rock between the dirt and the underworld. Every new world has one where there is room, big worlds two and huge ones up to nine (`DungeonSitePass`). It is about 300 tiles wide and over 100 high, with some 45 rooms besides the passages, but smaller where that doesn't fit, which is common in small worlds. It has no entrance, and no cave leads to it. The only way in is to dig through its walls, at least four tiles thick, and dungeon brick needs the [iron pickaxe](blocks.md#mining) or a better one, and withstands bombs. Worlds made before it was added have none.

No two are the same. They are put together from prefabs, pieces with openings that fit each other (`DungeonPrefab`):

| Prefab | What it is |
|---|---|
| Great hall | The biggest room, with balconies. Every dungeon starts with one in the middle, which has the bone throne of the [skeleton king](mobs.md#bosses). There can be others, without a throne |
| Hall, gallery, tower, chamber | Rooms of all sizes, some with ways up or down |
| Library, crypt, treasury, cellar | Rooms that can have a chest. The cellar is always the end of the way |
| Corridor, stairs, shaft | The passages between rooms, of any length. Shafts have platforms to climb |

`DungeonPlanner` joins one after another to the openings of those already there, mostly a passage after a room and a room after a passage, also mirrored, until no more fit in the ellipse of the dungeon. Then it links openings that face each other, so there is often more than one way around, walls up the ones that are left, and removes passages that lead nowhere. All rooms can be reached on foot from any other. `DungeonPass` builds it all, with a background of the same brick.

Up to a third of the rooms have a chest, first those at the end of the way, with the loot of its depth (see [Structures](world-generation.md#structures)). Some torches and lanterns still burn (`StructureGenerator.FurnishDungeons`), and there are bones and cobwebs. There is no water, lava or moss. Each dungeon also has [secret rooms](#secret-rooms). Most rooms have a [trap](wiring.md#traps-in-the-world).

For `BiomeFinder` a place with dungeon brick behind it is the dungeon. Mobs from elsewhere keep out, like in the void and the underworld. It has no music of its own.

The armored skeleton (id 26) only appears here, where no light reaches, so lit rooms are safer. It runs at the player and hits on contact. It is tougher than the zombies of the caves, with 90 health, 24 attack and 10 defense, and leaves ores, sometimes a ring, and rarely the helmet, the chestplate or the sword of iron.

The skeleton archer (id 27) appears in the same places, but at most two are alive at once. From 2 to 24 tiles away, when nothing is between them, it stops every 2 seconds to shoot an arrow at the player, which does 18 damage. It keeps its distance: it runs away from a player who comes within 10 tiles, stands where it is from there on, and only comes closer when it can't see them or they are too far away. In a corner it stands its ground and shoots. Touching it hurts too. The arrows fly almost straight, to pass through the corridors, but moving away or a block dodges them. It is easier to defeat than the armored one, with 60 health, 16 attack and 4 defense, and leaves wooden arrows, ores, and rarely a wooden bow or a ring.

Two casters appear there too, at most one of each at once. They keep their distance like the archer, but at 12 tiles, and cast the spells of the [tomes](equipment-and-combat.md#magic): bolts that light the way and fly straight, but slower than arrows, so there is time to dodge them. Both have 55 health, 14 attack and 3 defense. They leave ores, half of the time coal or ice, sometimes a mana potion, and rarely a ring or the tome of their spell.

| Caster | Id | Bolt | Its hits |
|---|---|---|---|
| Skeleton pyromancer | 28 | 14 damage, every 2.6 s | 50% chance of [burning](equipment-and-combat.md#status-effects) for 3 seconds |
| Skeleton cryomancer | 29 | 12 damage, every 2.4 s | [Frozen](equipment-and-combat.md#status-effects) for 3 seconds |

Neither lava nor burning hurts the pyromancer. All four are of the family `Skeleton`.

Dungeon brick can be taken and placed elsewhere, also in the background, and made into [slopes](blocks.md#slopes). There is no recipe for it.

- **New room**: draw it in `DungeonPrefab.Rooms`, whose summary explains the characters and how to place the openings and the platforms. The tests check that it is well made and can be crossed on foot.
- **New mob of the dungeon**: give it `"Biome": "Dungeon"` in its `Spawn` rule. In the middle of the dungeon most of it is on the screen, where nothing appears, so its `Chance` has to be higher than elsewhere.
- **Sprites**: `Tools/GenerateSkeletonSprites.ps1` draws the skeletons, `Tools/GenerateDungeonSprites.ps1` the brick and its icon, and `Tools/GenerateSlopeSprites.ps1`, run after it, its slopes.

### Secret rooms

One in every 12 rooms, and at least one in each dungeon, has a secret door in its wall, with a sealed room behind it (`DungeonPlanner.AddVaults`). Its chest has the loot of the underworld, whatever its depth, and a treasure: a steel sword, a tome or a ring (`StructureGenerator.VaultTreasures`). It can be [trapped](wiring.md#trapped-chests) like any other.

The door looks like the wall. Only a lever opens it, which is at the wall of another room, at most 45 tiles to the side and 30 up or down, or in the same room if there is no place (`SecretDoorWirer`). Who carries [pliers](wiring.md#pliers) can follow the wire from one to the other. Until then the room stays black, also on the map. Digging around the door with an iron pickaxe works too. How the door behaves is in [Wiring](wiring.md#secret-doors).

- **New secret room**: draw it in `DungeonPrefab.Vaults`, with one opening in the left wall and a chest. The first that fits is used.

## Landscapes

The forest, the tundra forest, the desert and the void each have a landscape behind the surface, in three layers: `Hills_Back`, `Hills_Middle` and `Hills_Front`. The dark forest shows that of the forest. It fades into the next one when the player changes biome (`SceneryFade`), while the sky and the clouds stay the same. Caves and the sky keep the last one.

- **Images**: `Tools/GenerateSurfaceBackgrounds.ps1` draws them.
- **New landscape**: put its three images in a folder of `Content/Layers` and in `Content.mgcb`, and add the folder to `BackgroundManager.LandscapeFolders`.

Below the surface, the caverns, the underground and the underworld each have their own images: `Back`, `Middle` and `Front`. They repeat in every direction, so they cover the screen at any depth. They show where there is no block and no [background](blocks.md#background) one: the large caverns of new worlds have no wall in the middle (`CavernWallPass`), and the player can remove more. What shows is as dark as a wall there would be, so it has to be lit too. One place fades into the next.

All of this is only from `Global.OpenSkyDepth` rows below the ground on. Further up, a missing wall is a hole to the sky: it lets in the light and the rain, and shows as sky on the world map.

The main menu shows the landscape of the forest.

- **Images**: `Tools/GenerateCaveBackgrounds.ps1` draws them.
