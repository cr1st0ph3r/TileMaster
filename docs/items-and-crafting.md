# Items and crafting

Recipes, stations, dropped items, light sources, the campfire, furniture, books and the list of all items.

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
- A full bucket among the ingredients comes back empty. Not in stations that work over time.
- `OutputQuantity` is 1 if left out.
- `Time` is the seconds each craft takes. Stations that work over time (`"InteractionType": 2`) need it; the others ignore it.
- `Level` is the [level](progression.md#levels) the player needs, 1 if left out. The window shows the recipe before, with "Needs level 5" in red. Stations that work over time can't have it, because they work without the player.

The crafting window has two buttons for each recipe: "Craft" makes it once, and "Craft all" as often as the ingredients allow (`CraftingManager.CraftAll`). It stops when the inventory is full, so that at most what one craft gives falls to the ground.

A mistake, like an item that doesn't exist, stops the game at startup with a message that says which recipe is wrong.

It starts with wood, which tree trunks drop: a crafting table is made by hand, and so are torches, from wood and the gel that slimes drop; the furnace and the anvil at the crafting table, the bow and its arrows also at the crafting table, and the swords of metal at the anvil. The wooden sword and [armor](equipment-and-combat.md#equipment) are also made there, from wood alone, to face the first slimes. Cactus dyes torches green by hand, and makes the cactus sword at the crafting table: weaker than the others, but faster. A tile drops the item that places it, unless `DropItem` in `Tiles.json` names another one. `DropMin` and `DropMax` say how many, and `BonusDropItem` with `BonusDropChance` adds another item now and then.

- **New crafting station**: add a placeable item with `"IsInteractive": true` and `"InteractionType": 0` to `Items.json`, and use its name as the `Station` of its recipes.
- **Sprites**: `Tools/GenerateCraftingTableSprites.ps1` draws the crafting table and the wood, `Tools/GenerateAnvilSprites.ps1` the anvil, and `Tools/GenerateGelSprites.ps1` the gel.

## Jewelcrafting

The jewelcrafting station cuts gemstones from the quartz of the [geodes](biomes.md#geodes), and sets them in [magical rings](equipment-and-combat.md#magical-items). It is made at the crafting table from 10 wood, 4 bronze ingots and 3 glass, and some [buildings of the caves](world-generation.md#structures) have one.

| Gemstone | Made from | Ring | With 3 ingots of |
|---|---|---|---|
| Ruby | 5 amethyst, 2 iron ore | Vigor | Bronze |
| Topaz | 5 citrine, 2 tin ore | Might | Iron |
| Emerald | 5 clear quartz, 2 copper ore | Swiftness | Bronze |
| Sapphire | 5 clear quartz, 2 paleroot | Resilience | Iron |
| Diamond | 15 clear quartz | Peace | Bronze |
| Onyx | 5 amethyst, 5 granite | War | Iron |

Working there teaches [jewelcrafting](progression.md#secondary-skills), a secondary skill that saves quartz and gives more gemstones and better rings.

Rubies, emeralds and sapphires are also found in [the stone of the depths](blocks.md#gemstones-in-the-stone), and the mobs of the [geodes](biomes.md#geodes) sometimes leave them.

Gemstones can't be placed. They are used for the rings, for the scrolls of the [enchanting table](equipment-and-combat.md#enchanting), and for the colored [light posts](#light-posts).

- **New gemstone**: add it to `Items`, `Items.json` and `Recipes.json`, and its colors and shape to `$gemstones` in the script. The ring that uses it should have a stone of the same color. Give both recipes an `Experience`.
- **Sprites**: `Tools/GenerateJewelcraftingSprites.ps1` draws the station and the gemstones.

## Stations

Stations are placed items that make things over time, like the furnace: right-click it, put items in, and it works through them on its own, also while the window is closed or the player is far away. While it works it shows its fire and lights its surroundings. In its window, left click moves whole stacks and right click puts in one item or takes half. Mining a station gives back what is inside.

Besides bricks, glass and ingots, the furnace makes coal: one from each wood of any kind. It is an ingredient of [bombs](equipment-and-combat.md#bombs).

### Smelting crafted items

The furnace also takes crafted items apart, like the armor that mobs leave, in 3 seconds each. It gives back half of each ingredient, rounded down (`SmeltingRules`): a copper helmet of 4 ingots gives 2, and boots of 3 give 1. The details of an item say what it "Smelts into".

- Only materials with `"SurvivesSmelting": true` in `Items.json` come back: ingots, stone, stone bricks, granite, glass, quartz and gemstones. Everything else burns away, so the wood of a sword is lost, and gear of wood or cactus can't be smelted at all.
- The single gemstone of a ring is lost too, because half of one is none.
- Not smelted are the materials themselves, bombs, scrolls, the items of [companions](mobs.md#companions), what can't be crafted, and [enchanted](equipment-and-combat.md#enchanting) gear, which stays in its slot.
- It follows from `Recipes.json`, so new gear needs no recipe for it. A new material that should come back needs `SurvivesSmelting`. An item can have at most as many of them as there are output slots.

- **New recipe**: add it to `Recipes.json` with the `Station` and a `Time` in seconds (see [Recipes](#recipes)). It can have several ingredients if the station has enough input slots.
- **New station**: add an item with `"InteractionType": 2` to `Items.json`. `ActiveTextureName` is drawn over it while it works, and `LightsOnlyWhenActive` ties its light to that. `ProcessingStation` takes the number of input and output slots; every station has two inputs (`StationManager.InputSlots`) and two outputs (`StationManager.OutputSlots`).
- **Sprites**: `Tools/GenerateFurnaceSprites.ps1` draws the furnace, its fire and the stone brick, and `Tools/GenerateCoalSprites.ps1` the coal.

The [enchanting table](equipment-and-combat.md#enchanting) (`"InteractionType": 4`) is a crafting station with a second window.

## Picking up items

What mined blocks, felled trees and defeated mobs leave falls to the ground and stays there. Once the player is within 2 tiles of it (`PickupManager.PickupRange`, counted from the hitbox) and has room for it, it flies to the inventory. It joins the stacks of the same item in the action bar or the inventory first, and only then takes an empty slot. When the player dies, what was flying falls to the ground there instead of following to the spawn point (`PickupManager.DropFlying`). Items on the ground are saved with the player.

The [hearts and mana stars](mobs.md#mobs) that enemies leave (`Orb`) are not items. They move like them, but fly to the player from twice as far, 4 tiles (`PickupManager.OrbRange`), need no room, and are used as soon as they arrive, also when nothing is missing anymore. They are not saved. `Tools/GenerateOrbSprites.ps1` draws them.

A text over the player says what was picked up and how many. While it is still visible, more of the same item are added to its number instead of showing another text (`DamageNumberManager.AddItem`).

## Light sources

Any placeable item with `"IsLightSource": true` in `Items.json` lights its surroundings. `LightColorName` is the name of an XNA color, `LightIntensity` is 1 for full brightness, and more than that makes the light reach further, not brighter and `IsFlickeringLight` makes it flicker. A tile only shows the colors that are in the light: the orange of the torch has no blue in it, so caves look dull. The lantern is the upgrade: steady, white and at full brightness. It is made at the anvil from stone bricks and granite, which is only found in the rock layers.

Light loses strength on every tile it crosses, set in `Global`: full brightness reaches about 15 tiles through the air (`LightDecayAir`) and 25 on the background (`LightDecayBackgroundAir`). It also gets about 6 blocks into a wall (`LightDecayTiles`), but never comes out on the other side, so closed caves stay dark.

Blocks can shine too: `LightColorName` and `LightIntensity` in `Tiles.json` do the same for a tile, like the [fungal grass](biomes.md#fungal-caves).

Lights of one tile also work in the hand: while one is selected in the action bar, the player carries it and it lights the way. `GripX` and `GripY` say which pixel of the texture is held.

A light with an `UprightTextureName` is drawn according to what holds it: upright on the floor, on a background wall or under a ceiling, and with `TextureName` leaning away from a block at its side. That texture is drawn for a block on the left, and mirrored for one on the right. The pose comes from the neighboring tiles (`Map.GetAttachedPose`), so it isn't saved.

Water puts out lights with `GoesOutUnderwater`, the two torches, and they burn again as soon as they are out of it. A placed one goes out when water covers half of its tile, and one in the hand of the player or a mob when its light is below the surface. Meanwhile it is drawn with `UnlitTextureName` and `UnlitUprightTextureName`. The other lights, like the lantern, the fungus lamp, the mining helmet and [glowsticks](equipment-and-combat.md#glowsticks), work underwater.

- **Sprites**: `Tools/GenerateLanternSprites.ps1` draws the lantern, `Tools/GenerateGraniteSprites.ps1` the three textures of the granite and its icon, and `Tools/GenerateTorchSprites.ps1` the upright torch, the green one, and both without their flame.
- **Testing**: the command `add item lantern cur` places a lantern at the cursor. It takes the name or id of any item, and `(x,y)` instead of `cur` for another tile. Items that can't be placed, like tools, go to the action bar or the inventory instead. So does everything when the position is left out, or with an amount: `add item bronze ingot 20`.

## Light posts

A light post is an iron post with three lamps, three tiles wide and six high, for streets and large halls. Its light is twice as strong as that of the lantern: it reaches about 30 tiles through the air, and it works underwater too. It is made at the anvil from 5 iron ingots and 3 glass. With 3 gemstones instead of the glass its light has their color:

| Light post | Made with | Light |
|---|---|---|
| Light post | Glass | White |
| Green light post | [Emerald](#jewelcrafting) | Green |
| Red light post | Ruby | Red |
| Blue light post | Sapphire | Blue |

It stands on the floor below the tile that is clicked, anywhere along its height, with the post in that column (`StandsOnFloor` in `Items.json`). The whole area must be free. Nobody bumps into it. It is too large to light the way in the hand.

- **New color**: add a variant of the light post (`"VariantOf": "Light Post"`) to `Items.json` and its id to `Items`, a recipe, and its colors to `$posts` in the script. Its light should reach as far as the others: the brightest channel of `LightColorName`, from 0 to 1, times `LightIntensity` is 2.
- **Larger lights**: a light with an intensity above 2 also needs a larger `TileShadeManager.LightMarginTiles`, and a placed item higher than 6 tiles a larger `Game.DrawMarginTiles`.
- **Sprites**: `Tools/GenerateLightPostSprites.ps1` draws the posts and their icons.

## Campfire

A campfire is made by hand from 10 wood, 5 stone and a torch, and stands on the floor. It lights its surroundings, and while the player is within 8 tiles of it (`Map.WarmthRange`), also behind a wall, it gives the [status effect](equipment-and-combat.md#status-effects) Warm: 2 more health each second while health comes back, and for 2 seconds after leaving (`Player.WarmthSeconds`). Several campfires don't add up. It never burns out, not even in the rain, but water that covers its wood puts it out until it is gone.

A right click on it opens the crafting window, to cook [fish](fishing.md#what-fish-are-good-for). Not while it is out.

- **New fire that warms**: add a placeable item with `"GivesWarmth": true` to `Items.json`. `ActiveTextureName` is its flames, drawn while it burns, and `LightsOnlyWhenActive` ties its light to them and keeps it from shining in the hand.
- **Sprites**: `Tools/GenerateCampfireSprites.ps1` draws the campfire, its flames and the icon.

## Furniture

Furniture is only there to be looked at. It is found in the [houses](world-generation.md#houses) of the surface, can be picked up with the pickaxe, and is made at the crafting table. Nobody bumps into it.

| Piece | Size | Made from |
|---|---|---|
| Wooden table | 3 x 2 | 8 wood |
| Wooden chair | 1 x 2 | 4 wood |
| Bookcase | 2 x 3 | 12 wood, 6 leaves |
| Bed | 3 x 2 | 10 wood, 10 leaves |
| Potted flower | 1 x 2 | 3 clay, 1 sunpetal |
| Grandfather clock | 1 x 3 | 10 wood, 2 glass, 2 copper ingots |
| Wooden fence | 1 x 1 | 1 wood for two |
| Wall shelf | 2 x 1 | 4 wood, 1 glass bottle |
| Painting | 2 x 2 | 4 wood, 2 leaves, 1 sunpetal |

Wall shelves and paintings hang on a wall in the background or at the side of a block. The rest stands on the floor.

- **New piece**: add a placeable item with its `Width` and `Height` to `Items.json`, with `PlaceableOnBackground` and `AttachesToBlocks` if it hangs, and a recipe. To find it in houses too, see [Houses](world-generation.md#houses).
- **Sprites**: `Tools/GenerateFurnitureSprites.ps1` draws all of them and their icons.

## Books

Books are items that show a text. They can't be placed. A right click on one in the inventory, the action bar or a chest opens its window (`BookWindow`), and so does a left click with it in the hand. The window is where the crafting window would be, so opening one closes the other. If the text doesn't fit, the window has buttons to go through its pages, as many as the size of the screen makes necessary (`BookPages`). Esc closes it.

New players start with the basic survival book, which explains the first steps: the controls, trees, crafting, the night, the hammer and metals. Players of worlds from before it was added get it with the command `add item`.

- **New book**: add an item to `Items.json` with a `StackSize` of 1 and a `Book`, the list of its paragraphs, and its id to `Items.cs`. An empty line separates them, and they stay whole on a page if they fit in one. `\n` starts a new line, like after a title. Then give it a recipe, a drop or a place in a chest.
- **Sprites**: `Tools/GenerateBookSprites.ps1` draws the icon.

## Item list

The item list is for debugging: it shows every item of the game, also those the player never had (`ItemBrowserWindow`). The I key or "Item List" in the debug window opens it. Beside the list is what the chosen item does, the same as when the cursor is over it, and every way to get it: how it is made, what gives it when smelted, who drops it with the chance and where they live, chests, fishing, the bug net, and the blocks that give it. Ages and levels it needs are included, and the chances of drops are those of the current [difficulty](mobs.md#difficulty).

The search looks at all of that, and every word has to be there: "zombie" finds what zombies drop, "anvil iron" what is made of iron at the anvil. A number finds the item with that id. The list beside it only shows one kind of item, or with "Not obtainable" those that no player can get. While the search is being typed, the keys don't move the player. Enter or a click elsewhere ends it.

- **New item**: it is in the list on its own, with its sources (`ItemSources`), if they are in the JSON files or in `WorldGenRules`. What only the code puts in the world has to be added to `ItemSources`: blocks of the generation passes and structures to `Places`, and placed items to `Placed`. A test in `ItemSourcesTests` fails for items without any source.
