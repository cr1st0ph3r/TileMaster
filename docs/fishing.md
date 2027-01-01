# Fishing

The rod, bait, what lives in which water, what fish are good for, and the bug net.

## Fishing

A fishing rod is made at the crafting table from 8 wood of any kind. There is only one: what is caught depends on the bait and on the lake. A click casts the line towards the cursor, up to 30 tiles away, and the next one pulls it in: the rod goes up, and the float flies back in an arc with what bit on it. While the float is in the water something bites now and then: the float dips with a splash and a "!", and there are 1.2 seconds (`FishingRules.BiteSeconds`) to click. What bites eats the bait, whether it is caught or not. Pulling the line in early costs nothing. Going too far away or running out of bait pulls it in too, and selecting another item takes it away at once, but never what was already out of the water.

- **Bait** is used like ammunition: the first one in the action bar, then in the inventory. The higher its power, the more often something bites, and some fish only come for good bait. Without any the line isn't cast.
- **The size of the water** counts too (`WaterManager.GetVolume`): below 15 full tiles (`MinWater`) nothing bites, and from there the chance grows until 200 (`MaxWater`). A small pond has 40% of the chance of a large lake. It is measured each time, so lakes that the player digs and fills work as well.
- **The place** decides what bites: the [biome](biomes.md) around the float and its layer.
- **Skills**: each catch gives experience in fishing, a [secondary skill](progression.md#secondary-skills) with its own level and points. Its tree makes the bait better, sometimes keeps it, and sometimes catches two fish at once. Only fish come in twos, not the other catches.
- **Lava** burns the line, but the bait is kept.

| Bait | Power | From |
|---|---|---|
| Grasshopper | 15 | Forest, while the sun shines |
| Snail | 20 | Forest, at any time |
| Cave Cricket | 25 | The dark of any cave, except in the void |
| Butterfly | 30 | Forest, while the sun shines |
| Worm | 35 | Forest, only while it rains, but then there are many |
| Scarab | 35 | Desert |
| Frost Moth | 35 | Tundra forest |
| Fungus Beetle | 40 | Fungal caves |
| Firefly | 45 | Forest, at night. It also gives a little light, in the air and in the hand, and is used for the [hunter potion](equipment-and-combat.md#potions) |
| Glowing Snail | 50 | The dark of the caverns |
| Void Moth | 60 | The void |

| Fish | Where |
|---|---|
| Carp | Any lake under the open sky, except in the void |
| Trout | Forest, also the dark one |
| Golden Carp | Forest, also the dark one, rare. Needs 100 tiles of water and bait with a power of 40 |
| Sandfish | The oasis of the desert |
| Icefin | Tundra forest |
| Blind Cavefish | Any cave, except in the void |
| Rockfish | Any cave, except in the void, less often. It is also a weapon: a wooden sword with more knockback |
| Sporefish | Fungal caves |
| Crystal Tetra | Geodes |
| Void Angler | The void, where nothing else lives |

One of every ten catches is something else (`FishingRules.OtherChance`): leaves, wood, bottles, ropes, now and then a potion, and in the caves a gemstone for good bait.

`FishingManager` has the line and what it does, `FishingRules` the chances, and `FishingLineRenderer` draws it. The way back is an arc that ends where the player is by then, lower or higher if there are blocks in the way (`ReelHeights`), and `ToolSwing.Pull` is the movement of the rod. The line isn't saved.

- **New fish or other catch**: add it to `Fishing.json` with the `Name` of its item and a `Weight`, how likely it is compared to the others at the same place. `Experience` is what it teaches, 10 if it isn't there. `Biome`, `TopLayer`, `BottomLayer`, `MinWater` and `MinBait` limit it. Without a `Biome` it is everywhere but in the void, the underworld and the dungeon. The item of a fish has `"IsFish": true`; the rest are the other catches. Lakes of new worlds rarely have more than 150 tiles, except in geodes, so don't ask for much more.
- **New bait**: add an item with a `BaitPower` up to 100 to `Items.json`, and its id to `Items.cs`.
- **Sprites**: `Tools/GenerateFishingSprites.ps1` draws the rod, the float, the bug net and the fish. A new fish needs a line in `$fish`, with one of the shapes and its colors.
- **Testing**: `add item fishing rod`, `add item snail 50`, and `set tile 8 cur` to fill a pond.

## What fish are good for

Meals are cooked at a [campfire](items-and-crafting.md#campfire) and last long. They are eaten like potions are drunk, but only the last one counts (`Potion.MealEffects`): it takes the place of the one before, also of a better one. Making them teaches [cooking](progression.md#secondary-skills).

| Meal | Ingredients | What it does |
|---|---|---|
| Cooked fish | 1 of any common fish: carp, trout, sandfish, icefin or blind cavefish | +1 health per second for 5 minutes |
| Mushroom stew | 1 sporefish, 1 common fish, 2 fungus | +2 health per second and 20 more health for 8 minutes |
| Golden roast | 1 golden carp, 2 sunpetal | +3 health per second, 40 more health and +3 damage for 10 minutes |

Potions are brewed at the alchemy table from a glass bottle, a plant and a fish:

| Potion | Ingredients | What it does |
|---|---|---|
| Angler | 1 trout, 1 sunpetal | +25 power for any bait for 4 minutes. With it a snail is enough for the golden carp |
| Thorns | 1 sandfish, 1 cactus | Attackers take 6 damage for 3 minutes |
| Calm | 1 blind cavefish, 1 paleroot | Enemies appear half as often for 4 minutes |
| Clarity | 1 crystal tetra, 1 paleroot | +3 mana per second and +3 magic damage for 3 minutes |

| Weapon | Ingredients | What it does |
|---|---|---|
| Rockfish maul | 2 rockfish, 4 bronze ingots, 2 wood, at the anvil | 26 damage, slow, and throws enemies far away |
| Icefin blade | 3 icefin, 4 bronze ingots, 1 wood, at the anvil | 16 damage, fast, and freezes 30% of the time |
| Angler tome | 2 void anglers, 1 arcane tome, at the crafting table | A spell with 19 damage for 10 mana, which 25% of the time burns with void flames |

- **New meal**: add an item with a `Potion` that has `"IsMeal": true` and one of the `MealEffects`, and a recipe with the `Station` `Campfire` and an `Experience`. A new effect also goes in that list.
- **Common fish**: those with the `MaterialGroup` `Any Fish`. Recipes take them in the order of `Items.json`.
- **Sprites**: `Tools/GenerateFishingSprites.ps1` also draws the meals and the maul and the blade, `Tools/GeneratePotionSprites.ps1` the potions, and `Tools/GenerateTomeSprites.ps1` the tome.

## The bug net

The bug net is made at the crafting table from 5 wood and 2 gel. Swinging it at a critter catches it unharmed and turns it into an item (`MobManager.CatchCritters`). It does nothing to enemies.

- **New critter that can be caught**: give it a `CaughtItem` in `Mobs.json`, the `Name` of its item. The rest is as for any [critter](mobs.md#mobs). `Tools/GenerateCritterSprites.ps1` draws them and their icons: add a line to `$critters`, with one of the shapes and its colors.
