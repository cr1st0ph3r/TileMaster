# Plants

Everything that grows: grass, trees, vines, moss and wild plants.

## Grass

There are five kinds, and none turns into another: common grass on dirt, [fungal grass](biomes.md#fungal-caves) and that of the [dark forest](biomes.md#dark-forest) on mud, void grass on [void dirt](biomes.md#the-void) and ash grass on [ash](biomes.md#the-underworld). The rules are in `GrassManager`, whose summary has them in full; `GrassAutotile` decides how a tile looks.

- **Spreading**: soil turns to grass by chance when its top or a side touches air and there is grass of its kind among its 8 neighbors. Mud gets the one of its two kinds that is there. On mud the bottom counts too, so its grass covers ceilings. Grass moves at most one tile per tick.
- **Dying**: grass covered on all those sides, by blocks or by water, turns back to its soil. A side in a chunk that is not loaded never kills it.
- **Lava**: kills grass close to it, and keeps it from coming back. It does nothing to void grass nor ash grass.
- **Tall grass**: grows on full blocks of grass with air above, not on slopes, and goes away with the grass below it.

The chances and distances are `SpreadChance`, `TallGrassChance` and `LavaRange`. When the ticks happen, also for chunks that were not loaded, is in [Plants growing](#plants-growing).

### Grass seeds

Each kind of grass has a seed, to bring it to soil that has none of it nearby. Used on its bare soil, or on the open tile above it, the seed turns that block into grass at once, also on a slope, and it spreads from there. The soil has to be where the grass can live by the rules above: it touches air, and there is no lava close to common grass and the two kinds of mud (`GrassManager.CanSow`).

The enemies of the biome of each grass leave its seed, each with a chance of 0.5% that follows the [difficulty](mobs.md#difficulty). Mining grass gives none.

| Seed | Sown on | Left by |
|---|---|---|
| Grass | dirt | green slime, giant slime, raincoat zombie |
| Fungal grass | mud | fungal zombie, slime, bat and brute |
| [Dark forest](biomes.md#dark-forest) grass | mud | moss slime, overgrown zombie, hornet, vine spider and treant |
| Void grass | void dirt | void slime, zombie and bat |
| Ash grass | ash | lava slime, zombie and bat |

- **Sprites**: `Tools/GenerateGrassSeedSprites.ps1` draws the five icons, the same drawing with other colors.
- **Seed for a new grass**: add an item with the grass in `Sows` to `Items.json` and its id to `Items`, its colors to the script, and the item to the `Drops` of the mobs of its biome.

## Plants growing

`GrowthManager` gives each loaded chunk a tick of grass, moss, [vines](#vines) and [wild plants](#wild-plants) every 5 seconds (`Interval`), a few chunks at a time so the game doesn't stutter. Chunks that are not loaded don't grow, but it keeps when each one last did (`WorldData.LastGrown`, in seconds played). Once loaded again, they make up for that time in up to 10 passes (`MaxCatchUpPasses`), each with the chances of several ticks, so grass and moss spread up to 10 tiles however long the player was away. Saplings, sprouts and cacti count their own time, see [trees](#trees).

## Trees

Mining the base of a trunk, or the ground under it, brings down the whole tree; mining higher up brings down what is above. Wide trunks stand until both halves are cut. Each piece of trunk gives 1 to 3 of the [wood](blocks.md#wood) of its tree and has a 10% chance of a tree seed (see `TreeTrunk` in `Tiles.json`); leaves give nothing without [shears](#shears). `TreeFelling` decides what falls.

A tree seed used on flat grass, the grass of the dark forest, void grass, ash grass, sand or snow becomes a sapling, which `SaplingManager` turns into a tree after 5 to 10 minutes of play (`MinGrowTime`, `MaxGrowTime`), also while the player is far away. In the [dark forest](biomes.md#dark-forest) the tree is most often a giant. On sand it is a palm, and on snow a pine covered in snow (`TreeSpecies.SnowyPine`), in [the void](biomes.md#the-void) a dead tree and on ash grass a [burning one](biomes.md#the-underworld). Fungal and [crystal trees](biomes.md#geodes) have their own seeds and ground. Without enough room it waits. Mining a sapling gives the seed back.

Some of the trees on grass are ipes (`WorldDecorator.IpeChance`), of the genus Handroanthus: yellow (*H. albus*), pink (*H. heptaphyllus*), purple (*H. impetiginosus*) and white (*H. roseoalbus*). They are always in bloom. Each blossom has a 3% chance of the seed of its color, whether it is mined on its own or comes down with the tree; the trunks give ipe wood but no seeds. Ipe seeds are planted like tree seeds, but only on grass, and always grow into an ipe of the same color.

Now and then a leaf comes off the underside of a crown, or a petal off that of an ipe, and sways down to the ground, where it soon fades (`LeafManager`, `DropChance`). It is only for show. Fungal and crystal trees drop none.

- **Sprites**: `Tools/GenerateTreeSeedSprites.ps1` draws the seed and the sapling, and `Tools/GenerateIpeSprites.ps1` those of the ipes. `TreeAutotile` draws the trees when the game starts.
- **New ipe color**: add its blossom and sapling to `TileType`, `Data/Tiles.json` and `ImageHelper.MapColors`, its seed to `Items` and `Data/Items.json`, and the sapling to the atlas and `Data/TileMap.json`. Then add it to `TreeSpecies.Ipes`, `TreeSpecies.IsLeaf`, `LeafManager.GetColor`, and `TreeAutotile.LeafTypes` and `GetPalette`.

### Vines

Vines hang from the trees of the [dark forest](biomes.md#dark-forest). They sprout under the leaves that stand over its grass, in most of the columns, and get longer over time, up to 26 tiles (`VineManager`, `SproutChance`, `GrowChance`). New worlds already have them. They stop 3 tiles above the ground (`Clearance`), and no one collides with them. Who cuts one brings down what hangs below, and it gives nothing. They also fall with their leaf, and a block can be placed right over them.

### Shears

Shears, made at the anvil from 2 copper ingots and a wood, give leaves, for [ropes](blocks.md#ropes). They work on every tree but mushrooms and crystals (`TreeSpecies.IsFoliage`), in two ways:

- **In the hand** they cut leaves one by one. Blossoms can also give their seed, and leaves of the void take several cuts. Leaves don't grow back.
- **Anywhere in the action bar or the inventory** they make every tree the player fells drop its leaves too, one for each tile of them (`keepsLeaves` in `Map.PerformActionOnTile`). Without them, and when a bomb brings the tree down, those leaves are lost. Mining a single leaf with another tool gives nothing either way.

## Moss

Cave moss comes in six colors and grows on stone only: on floors, walls and ceilings, in any light and also under water. World generation puts it in air pockets that nothing connects to the caves (`MossPocketPass`), so it only gets out when the player digs into one. From then on it spreads along the stone surfaces it can reach, but never through a wall two or more blocks thick (`MossManager`, `SpreadChance`). It also covers [slopes](blocks.md#slopes), along the cut. Using the pickaxe on it scrapes it off and leaves the stone.

- **New moss**: add it to `TileType`, `Data/Tiles.json`, `MossManager.Types` and `ImageHelper.MapColors`, and give it colors in `MossAutotile.GetPalette`, which draws it, also its slopes.

## Wild plants

Three plants are collected for their products, the ingredients of [potions](equipment-and-combat.md#potions).

| Plant | Grows on | Chance per block and tick | A seed grows in |
|---|---|---|---|
| Sunpetal | grass | 0.02% | 5 to 10 minutes |
| Paleroot | stone, also with moss, and dirt; wild only in the caverns and the underground | 0.01% | 7.5 to 15 minutes |
| Emberbloom | fungal grass | 0.005% | 10 to 20 minutes |

New worlds have some of each (`PlantManager.PlantWorld`), and later others appear fully grown on flat ground, so those that were collected are replaced over time (`PlantManager`). They also take the place of tall grass, which would otherwise soon leave them no room. None appears with another plant up to 12 tiles away (`Spacing`), planted ones included, so they stay rare however long the player is away. Worlds made before they were added get them this way too.

A grown plant gives 1 or 2 of its product, and half of the time 1 or 2 seeds (`Tiles.json`, `BonusDropChance`, `BonusDropMin` and `BonusDropMax`). That is less than one seed per plant, so a farm needs seeds from wild ones now and then. A seed used on flat ground of its kind becomes a sprout, and `SaplingManager` turns it into a grown plant. A sprout only gives its seed back. Unlike tall grass, plants are in the way of blocks and items, and drop what they give when the ground under them is mined or made a slope. Lava burns them.

- **Sprites**: `Tools/GeneratePlantSprites.ps1` draws the plants, their sprouts, products and seeds.
- **New plant**: add the grown plant and its sprout to `TileType`, `Data/Tiles.json` and `ExploredMap.BlockColors`, its product and seed to `Items` and `Data/Items.json`, and both sprites to the atlas and `Data/TileMap.json`. Then add it to `PlantSpecies`, with its ground in `GrowsOn`, and to the hint in `PlayerActions.PlaceTile`.
