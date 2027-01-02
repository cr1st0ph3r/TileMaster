# Equipment and combat

What the player wears, enchants, shoots, casts, throws and drinks, the bonuses it gives, and grappling hooks.

## Equipment

The equipment window ("Gear") opens and closes with the inventory (E key). It has slots for headgear, chest, leggings, boots, gloves and three accessories (`Player.EquipmentSlots`). Right-click an item in the inventory to put it on, in a free slot or else in exchange for what is worn. Clicking it and then its slot also works; each slot only takes what is worn there, one at a time. What is worn is saved with the player, stays on after a respawn, and doesn't change how the player looks, except for the whole [void armor](#the-look-of-the-void).

The `Defense` of everything worn adds up, and is taken from the damage of each hit, also from lava and cacti. A hit always does at least 1. The details of the item show it.

The panel below the inventory sums up the stats of the player (`PlayerStats`). "6 (4 + 2) defense" is the total, then what the pieces with their [enchantments](#enchanting), the complete sets, the [skills](progression.md#skills) and the potions give, without those that give nothing. While something multiplies the defense, like [broken armor](#status-effects), the total is what is left, and a line below says by how much it changes. The other [bonuses](#bonuses), also those of the weapon in the hand, only show when something gives them. The panel scrolls if they don't fit. An open chest takes the place of the panel.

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

A piece of a better metal never protects less, but the bonus of the whole set is most of what makes it worth it. The whole void armor is also the only one that survives an [explosive trap](wiring.md#traps).

### The look of the void

While all five pieces of the void armor are worn, the void takes hold of the player: the eyes glow violet, also in the dark, a purple edge around the body pulses slowly, and dark wisps rise from it and stay behind when the player runs. The last piece brings it with a burst of wisps, and taking any off fades it out. It also gives a faint purple light (`VoidLook.Glow`), which makes the player stand out in the dark but shows little more than the nearest blocks, so caves still need a torch. Rings don't matter.

`VoidLook` has all of it, and draws the edge behind the body and the eyes over it. A set does this with `"VoidLook": true` in `ItemSets.json`. It is meant as a mark of the best gear, so other armor doesn't have one. `Tools/GenerateVoidLookSprites.ps1` finds the edge and the eyes from the sprites of the player: run it again when those change.

### Other armor

The first armor is of wood, made at the crafting table: a helmet (5 wood), a chestplate (8), leggings (7), boots (4) and gloves (3), with a defense of 1 each. There is no set bonus, so its total of 5 stays well below copper.

The cactus armor has the same five pieces for the same amounts, but of cactus instead of wood, also with a defense of 1 each. Making them takes level 5. Its set needs all five, and adds 2 defense, for a total of 7, a bit less than copper. Every enemy that hits the player gets 1 damage back.

The mining helmet has a defense of 1. Its lamp gives white light while it is worn, also with something else in the hand. It is dropped by miner zombies (see [Mobs](mobs.md#mobs)).

An item set gives a bonus while all of its items are worn at once. The details of each item show it. An item can be in several sets, and every complete set gives its bonus (`Player.CompleteSets`).

- **New item set**: add it to `ItemSets.json` with a `Name`, its `Items` (names from `Items.json`) and its [bonuses](#bonuses). Mistakes, like items that can't all be worn at once, are reported when the game starts.
- **New equipment**: add the item to `Items.json` with an `EquipmentType` (`Head`, `Chest`, `Legs`, `Feet`, `Hands` or `Accessory`) and a `StackSize` of 1. With `IsLightSource` it lights the way while it is worn, but not in the hand. `Defense` is 0 when left out.
- **Sprites**: `Tools/GenerateMetalGearSprites.ps1` draws the armor, also the wooden one and its sword and the cactus one, and `Tools/GenerateMiningHelmetSprites.ps1` the mining helmet and the outlines of the empty slots.

## Magical items

Items are normal, magical or rare (`Quality` in `Items.json`). Magical ones have a special attribute that normal ones don't, and their name is green instead of white in the details of the item, in the crafting window and when they are picked up (`CommonComponents.GetNameColor`). Rare ones are also magical, but stronger, and their name is blue.

| Item | Like | Attribute |
|---|---|---|
| Slime Slayer | Wooden Sword | +5 damage against slimes |
| Ring of Vigor | | +1 health per second while health comes back |
| Ring of Might | | +1 damage with any weapon |
| Ring of Swiftness | | +1 walking speed, in tiles per second (about 7%) |
| Ring of Resilience | | +1 defense |
| Ring of Peace | | Enemies appear 10% less often |
| Ring of War | | Enemies appear 10% more often |
| Ring of the Guardian (rare) | | +3 defense |
| Ring of Foxfire (rare) | | The player shines with a steady green light, half as bright as a torch |
| Crown of the Skeleton King (rare) | Iron Helmet | -6 damage from skeletons. Left by [the skeleton king](mobs.md#bosses) |

The slime slayer is made at the crafting table from a wooden sword and 10 gel, from level 3.

The rings are accessories, so up to three can be worn at once, also several of the same, which add up. The magical ones are made at the [jewelcrafting station](items-and-crafting.md#jewelcrafting), each with its own gemstone. They can also be found: each chest of the caves has a 3% chance of having each of the magical ones, and the mobs leave them with a chance of 0.5% (`Tools/GenerateRingSprites.ps1` draws them):

| Mobs | Rings |
|---|---|
| Slimes, the giant slime (1%) | Vigor, Peace |
| Zombies | Might, War |
| Miner zombies | Might, War, Resilience |
| Bats | Swiftness |
| Evil snowmen | Resilience |
| Fungal brutes (1%) | Resilience |
| The quartz guardian (1%) | Might, Resilience |
| The witch (1%) | Vigor |
| The stitched monster (1%) | Might, Vigor |

The ring of the guardian can't be made. It only comes from the quartz guardian, with a chance of 2%.

The ring of foxfire can't be made either. It only comes from the fungal brute, with a chance of 2%. Its light is that of a [worn light source](#other-armor), so it works underwater and with something else in the hand, and several of them don't shine brighter.

- **New variant**: add an item to `Items.json` with an `Id`, a `Name`, `"VariantOf": "Wooden Sword"` and `"Quality": "Magical"`, and its id to `Items.cs`. Give it a recipe or a drop, because it doesn't take those of the other item. It takes everything else from that item, also its textures and icon, so only write what is different. A variant can't be of another variant.
- **Attributes**: any of the [bonuses](#bonuses).

## Enchanting

Enchanting is how gear gets special: a scroll gives a chestpiece, boots, gloves, a ring or a weapon an enchantment, at the enchanting table. Each piece has only one. A new one replaces it, and the old one is lost. It never fails. Helmets, leggings and tools can't be enchanted. A good [blacksmith or jeweler](progression.md#secondary-skills) sometimes makes gear or rings that already have one.

| Scroll | For | What it does | Made from 2 wood and |
|---|---|---|---|
| Ward | Chestpieces | +2 defense | 1 sapphire, 3 iron ingots |
| Thorns | Chestpieces | Attackers take 3 damage | 1 onyx, 10 cactus |
| Swiftness | Boots | 10% faster walking | 1 emerald, 3 sunpetal |
| Leaping | Boots | 25% higher jumps | 1 ruby, 10 gel |
| Cloudstep | Boots | One more jump in the air | 1 diamond, 3 [butterflies](fishing.md#the-bug-net) |
| Thrift | Gloves | 1 more point of the [skill](progression.md#skills) Thrift | 1 topaz, 20 wooden arrows |
| Meditation | Gloves | 1 more point of the skill Meditation | 1 diamond, 3 paleroot |
| Wrath | Rings | +2 damage with any weapon | 1 ruby, 5 coal |
| Vitality | Rings | +20 maximum health | 1 emerald, 2 emberbloom |
| Prospecting | Rings | Ores up to 10 tiles away glow | 1 topaz, 10 copper ore |
| Embers | Weapons | Hits have a 30% chance to give [burning](#status-effects) for 3 seconds | Only found |
| Siphon | Weapons | 10 mana for each enemy that a hit defeats | Only found |

The table is made at the crafting table from 10 wood, 5 amethyst and 2 iron ingots. A right click on it opens two windows: the recipes of the scrolls, and below them one with a slot for the gear, one for the scroll and a line that says what will happen. What is left in the slots goes back to the player when that window closes. The scrolls that can't be made are in the chests of the underground (8% for each) and the underworld (15%), and the quartz guardian leaves each with a chance of 10%.

- Three rings can have the same enchantment, and it then counts three times. That is on purpose: the player decides what is best. Only Prospecting doesn't add up, because it is a reach.
- Those of armor and rings work while they are worn, and those of weapons for the attacks with them, also if another one is in the hand when the shot hits. Siphon doesn't count critters, nor enemies that burn to death or die from thorns.
- The jump of Cloudstep is as high as the one off the ground, and needs a new press of the jump key. It also works while falling, without a jump before, and comes back on landing, in water and on a rope. It breaks the fall: only what comes after it counts. With these boots a fall only hurts from three times the height of a jump on instead of two (`Player.MinFallHeight`), or the way down from a double jump would.
- The point of a skill is a gift: it works without having learned the skill or reached its level, goes over its maximum, and doesn't count for the tree.
- The name of enchanted gear is violet in its details, and so is its number in the slots.
- Enchanted gear is never used up as an ingredient, nor [smelted](items-and-crafting.md#smelting-crafted-items).

What gear is enchanted with is in its `InventoryItem`, not in the `Item`, which all of the same kind share. So code that moves items has to pass on `Enchantment` with the item and the quantity, or it is lost. It is saved with the name in `Enchantment`.

- **New enchantment**: add it to `Enchantment`, and to `EnchantmentRules` with its slot and any of the [bonuses](#bonuses) or a `Skill`. Then add its scroll to `Items.json`, with its name in `Enchantment`, and to `Items.cs`, and give it a recipe with the `Station` "Enchanting Table", a drop or a place in the chests.
- **Sprites**: `Tools/GenerateEnchantingSprites.ps1` draws the table and the scrolls. A new one needs a line in `$scrolls`.

## Bonuses

Items (`Items.json`), item sets (`ItemSets.json`), [skills](progression.md#skills) (`SkillRules`), [enchantments](#enchanting) (`EnchantmentRules`) and [status effects](#status-effects) (`StatusEffectRules`) share the same bonuses, in the class `Bonuses`. Each kind works in any of them:

| Property | What it does | Together |
|---|---|---|
| `Defense` | Each hit hurts the player less | Adds up |
| `DefenseFactor` | Multiplies the whole defense of the player, rounded down: 0.5 is half | Multiplies |
| `AttackerDamage` | Each mob that hits the player gets this damage back, before its defense is taken from it | Adds up |
| `Damage` | More damage to any mob, before its defense is taken from it | Adds up |
| `BonusDamage` | More damage to a family of mobs, like `{ "Slime": 5 }`, before their defense is taken from it. The families are in `MobFamily`, and the `Family` of each mob in `Mobs.json` | Adds up |
| `FamilyDefense` | Less damage from a family of mobs, like `{ "Skeleton": 6 }`, also from what they throw, besides the defense. A hit always does at least 1 | Adds up |
| `MeleeDamage`, `RangedDamage`, `MagicDamage` | The same as `Damage`, but only with weapons of that style (`Item.Style`) | Adds up |
| `MeleeDamageFactor`, `RangedDamageFactor`, `MagicDamageFactor` | Multiplies the whole damage with weapons of that style, after everything that is added | Multiplies |
| `BurnChance` | How likely each hit of a weapon is to give [burning](#status-effects) for 3 seconds, from 0 to 1 | Adds up |
| `ManaPerKill` | Mana for each enemy that a hit of a weapon defeats | Adds up |
| `AmmoSaving` | How likely a shot is to not use up its ammunition, from 0 to 1 | Adds up |
| `Mana` | The player can have more [mana](#magic) | Adds up |
| `ManaRegeneration` | More mana comes back each second | Adds up |
| `Health` | The player can have more health. It has to come back first, and what is over the maximum is lost with the bonus | Adds up |
| `Regeneration` | More health comes back each second, on top of the 2 that do after 5 seconds without a hit | Adds up |
| `Speed` | More tiles walked each second, before `SpeedFactor` | Adds up |
| `SpeedFactor` | Multiplies the walking speed: 1.1 is 10% faster | Multiplies |
| `JumpHeightFactor` | Multiplies the height of jumps | Multiplies |
| `AirJumps` | How many more times the player can jump before landing | Adds up |
| `StopsLava` | Lava does nothing to the player | |
| `OreGlowRadius` | The ores up to this many tiles away glow | The longest |
| `RevealsEnemies` | Enemies give off a red light (`Mob.EnemyGlow`). Not the critters | |
| `SpawnRateFactor` | Multiplies how often enemies appear, on top of the [difficulty](mobs.md#difficulty). Not how many there can be, nor the critters | Multiplies |
| `FishingPower` | Added to the power of the [bait](fishing.md#fishing), up to 100 together | Adds up |
| `BaitSaving` | How likely what bites is to leave the bait, from 0 to 1 | Adds up |
| `DoubleCatchChance` | How likely a caught fish is to come with another of its kind, from 0 to 1 | Adds up |
| `PotionDuration` | How much longer the effects of potions last, 0.1 for 10% | Adds up |
| `PotionStrength` | How much more health and mana potions restore at once, 0.1 for 10% | Adds up |
| `DoubleBrewChance` | How likely brewing is to give another potion for free, from 0 to 1 | Adds up |
| `IngotSaving` | How likely each ingot is to be left over at the anvil, from 0 to 1 | Adds up |
| `ToolSpeed` | How much faster pickaxes, hammers and shears work, 0.1 for 10% | Adds up |
| `MasterworkChance` | How likely gear from the anvil is to come out with an enchantment, from 0 to 1 | Adds up |
| `QuartzSaving` | How likely each quartz is to be left over at the jewelcrafting station, from 0 to 1 | Adds up |
| `DoubleCutChance` | How likely cutting a gemstone is to give another one for free, from 0 to 1 | Adds up |
| `EnchantedRingChance` | How likely a ring that is made is to come out with an enchantment, from 0 to 1 | Adds up |
| `MealDuration` | How much longer the effects of meals last, 0.1 for 10% | Adds up |
| `FishSaving` | How likely each fish is to be left over at the campfire, from 0 to 1 | Adds up |
| `DoubleMealChance` | How likely cooking is to give another meal for free, from 0 to 1 | Adds up |

What is worn gives its bonuses while it is worn, a set while it is complete, and a weapon while it is in the hand. Those of ammunition only count for its own hits, so it can only have `BonusDamage`. A shot keeps the bonuses that the player had when shooting. An item with a bonus that would do nothing, like a material, is reported when the game starts, and so are unknown properties.

- **New kind of bonus**: add a property to `Bonuses`, say in `Bonuses.Combine` what several do together, describe it in `BonusDetails`, and use it where it matters from `Player.ActiveBonuses`. Then it works everywhere, and shows in the details of the items and in the stats of the player. The tests fail if it is not combined or described.

## Walking

The player gains speed little by little, so a short press of a key is a small step, and slides a little after letting go. Turning around brakes at the same time. Full speed (`Player.WalkSpeed`) is almost 14 tiles per second, and takes a third of a second to reach (`Player.SecondsToFullSpeed`). It is kept low on purpose, to leave room for items that make the player faster, with the bonuses `Speed` and `SpeedFactor`. These also raise how fast speed is gained, so the time to full speed stays the same.

## Grappling hooks

A grappling hook gets the player back up, or across a pit of lava. It works as long as it is carried, in any slot, and the one with the longest reach is used (`Item.HookReach`). Each is made at the anvil from 8 ingots:

| Hook | Reach in tiles |
|---|---|
| Copper | 15 |
| Bronze | 20 |
| Iron | 25 |
| Void | 30 |

- **Q** shoots it at the cursor. It holds on to the first block or platform in its way, and comes back if there is none within its reach. Q again lets go. While the cursor carries an item and the hook isn't out, Q puts that item back instead (`PlayerActions.UseHookKey`).
- **Swinging**: in the air the player swings from the hook like a pendulum. The chain only pulls, so it hangs loose when the player is closer. A and D push a little, which adds up when done in time with the swing. After letting go the speed stays until landing, so the right moment carries the player across, and too late means swinging back.
- **W** pulls the player to the hook, and stops when it is let go. At the hook the player hangs still.
- **Spacebar** lets go too. In the middle of a swing that is all it does, and the speed stays like with Q. At the hook the player also jumps off it, high enough for a ledge up to two blocks over the hook.
- **On the ground** the chain follows the player, up to its reach, where it stops them. A jump lets go of it. To swing, jump first and then shoot, or jump while the hook is still on its way.
- While the chain is tight it breaks falls, and gives back the jump of [Cloudstep](#enchanting).
- It lets go when its block is mined, and is gone after a teleport or a death. The chain itself goes through blocks. It is not saved.

`GrapplingHook` has the flight and the pull of the chain, and `Player` the keys and the movement.

- **New hook**: add an item to `Items.json` with its `HookReach`, a `TextureName` that points to the right and a `ChainTextureName`, and its id to `Items.cs`, and give it a recipe.
- **Sprites**: `Tools/GenerateGrapplingHookSprites.ps1` draws the hooks, their chains and the icons. A new metal needs a line in `$metals`.

## Ranged weapons

The slingshot and the bows shoot at the cursor, and use up one piece of ammunition each time, except the ice bow. A weapon takes any ammunition whose `AmmoType` is its `RequiredAmmoType` (1 is pebbles, 2 is arrows). With more than one kind at hand it uses the first one in the action bar, then in the inventory. The damage and knockback of the ammunition are added to those of the weapon:

| Weapon | Ammunition | Damage |
|---|---|---|
| Slingshot | Pebble | 5 |
| Wooden Bow | Wooden Arrow | 6 + 2 |
| Wooden Bow | Fire Arrow | 6 + 6 |
| Wooden Bow | Void Arrow | 6 + 9 |
| Void Bow | Wooden Arrow | 12 + 2 |
| Void Bow | Fire Arrow | 12 + 6 |
| Void Bow | Void Arrow | 12 + 9 |
| Ice Bow | none | 9 |

Each fire arrow that hits a mob has a 50% chance to set it on fire for 3 seconds (see [Burning](#status-effects)).

Void arrows are made at the crafting table, 5 from a [void wood](blocks.md#wood) and a stone. A shot of the wooden bow with one deals 25% more damage than with a fire arrow, and has a 5% chance to give the mob [void flames](#status-effects) for 3 seconds. They leave a trail of dark particles on their path, and give no light.

The void bow is made at the crafting table from 10 void wood. It deals double the damage of the wooden one, and every arrow it shoots gets the effect of the void arrow: the trail and the 5% chance of void flames, but not its damage. The arrow keeps its own effect, so a fire arrow can give both fires. With void arrows the chance stays at 5%.

The ice bow makes its own arrows of ice, so it needs none and leaves those of the player alone. It deals 50% more damage than the wooden bow without its arrow, and each hit has a 5% chance to [freeze](#status-effects) the mob for 3 seconds. Its arrows break on blocks. It can't be made: any enemy defeated in the [tundra forest](biomes.md#tundra-forest) leaves it with a chance of 0.5%.

Ammunition with `SticksToBlocks`, like the arrows, stays in the block it hits for 30 seconds (`Projectile.StuckTime`). The player takes it back by coming near it (see [Picking up items](items-and-crafting.md#picking-up-items)); if the block is removed, it falls to the ground as an item. Stuck ammunition isn't saved. Ammunition that is also a light source, like the fire arrow, lights its surroundings in flight, while stuck, and in the hand (see [Light sources](items-and-crafting.md#light-sources)).

- **New ammunition**: add an item with `"IsAmmo": true`, its `AmmoType` and its `WeaponDamage` to `Items.json`. Its texture must point right; the game turns it to where it flies. `HitDebuff` gives a status effect to the mobs it hits, like `{ "Type": "Burning", "Seconds": 3, "Chance": 0.5 }`. `Chance` is 1 when left out, and only effects with `DamagePerSecond` or a `SpeedFactor` do something to mobs.
- **New weapon**: give it a `RequiredAmmoType` like the bows in `Items.json`. With a `HitDebuff` or a `Trail` of its own, every piece of ammunition it shoots gets them (`Projectile.Weapon`): the debuff on top of that of the ammunition, unless it is the same, and the trail instead of it. Without `RequiresAmmo` it shoots for free, and its own `TextureName` is what flies, like that of the spells.
- **Trails**: anything that flies as a `Projectile`, also spells and what mobs throw, leaves particles on its path if its item has a `Trail`, like `{ "Colors": [ "Black", "Indigo" ], "Width": 8, "Seconds": 0.7, "Spacing": 1.5 }`: names of colors, how thick it is in pixels, how long the particles last, and the pixels of the path for each of them. They are as bright as the light where they are. `ProjectileManager.Moved` tells the path, and `TrailManager` shows the particles.
- **Sprites**: `Tools/GenerateBowSprites.ps1` draws the bows, the arrows and their icons.
- **Sounds**: `ProjectileManager.Shot` is raised by every shot of the player, and `Hit` when a projectile hits a block, a mob or the player. `SoundManager.GetShotSound` and `GetImpactSound` say what is heard. Everything that shoots arrows sounds like a bow, arrows are heard where they hit, and each [spell](#magic) has a sound of its own for both; the other weapons and projectiles have no sound of their own yet.

## Magic

Tomes are books that cast a spell at the cursor for as long as the button is held. They need no ammunition and are not used up, but each spell takes mana, the blue bar next to the health. Without enough of it nothing happens. The player has 100 mana (`Player.BaseMana`), and 4 come back each second (`Player.ManaRegenerationRate`), also in a fight. A [mana potion](#potions) gives 50 at once. Mana isn't saved: the player enters a world, and respawns, with all of it.

| Tome | Damage | Mana | Every | Its hits |
|---|---|---|---|---|
| Arcane | 11 | 6 | 0.5 s | |
| Fire | 10 | 9 | 0.6 s | 50% chance of [burning](#status-effects) for 3 seconds |
| Ice | 9 | 8 | 0.6 s | [Frozen](#status-effects) for 3 seconds |

The bolts fly straight, up to 60 tiles, light their surroundings and leave a trail. They are a `Projectile` like arrows, whose `Style` says which bonuses and [skills](progression.md#skills) count.

The tomes are made at the crafting table from 10 wood, 5 gel and what gives the spell: 2 paleroot for arcane, 5 coal for fire and 10 ice for ice.

- **New spell**: add a book to `Items.json` with `"IsTool": true`, `"IsWeapon": true`, `"IsRangedWeapon": true`, `"ToolAction": 6` and a `ManaCost`, and its id to `Items.cs`. The rest is that of the spell: `TextureName` is what flies, and must point right, `RangedVelocity` and `RangedDistance` how it does, and `HitDebuff` and `Trail` work as for [ammunition](#ranged-weapons). `LightColorName` and `LightIntensity` are its light; without `IsLightSource`, or the book would shine in the hand.
- **Sprites**: `Tools/GenerateTomeSprites.ps1` draws the tomes and the spells.
- **Sounds**: `Tools/GenerateSpellSounds.ps1` makes one for casting each spell and one for its hit. `SoundManager.GetShotSound` and `GetImpactSound` pick them by the tome, so add a new one to both.

## Bombs

A click throws the bomb in the hand towards the cursor, and uses it up. It bounces, rolls and falls when there is nothing under it. The first thing it touches, also a wall, starts its fuse, and it explodes 3 seconds later; the wick gets shorter meanwhile and gives a bit of light. The sticky bomb stays on the first surface it touches instead, also a wall or a ceiling, and only falls if that is removed. Both fly past mobs, and bombs that were thrown aren't saved.

An explosion starts with a force (`Power`), which goes out in straight lines and loses the `Hardness` of each block it goes through, or 20 for each tile of air (`Blast`). What it still gets to breaks. So the harder the block, the smaller the crater, a crater where two materials meet is lopsided, and a hard wall protects what is behind it. How far a bomb digs, from its center:

| Block | Hardness | Tiles |
|---|---|---|
| Air | | 7.5 |
| Dirt, sand, wooden blocks | 30 | 5 |
| Stone, ice, sandstone | 50 | 3 |
| Granite, stone bricks | 70 | 2 |
| Void stone | 100 | 1.5 |
| Void granite | 140 | 1 |

What breaks drops its items as if it was mined, with the grass and moss at once. Three things withstand it, although they still take their part of the force: ores that need a better pickaxe than the bronze one (`MiningPower`), so void ore; chests with something inside; and the background.

It also hurts mobs and the player, up to 60 next to it and less where less of the force gets, and throws them away. Defense helps, and so does a wall in between.

Bombs are made at the anvil, 3 from an iron ingot, a [coal](items-and-crafting.md#stations) and 2 gel. One more gel makes one sticky, by hand.

### Bombs that create

The water, dirt and stone bombs are thrown the same way, but break and hurt nothing: they fill the free space around them, the closest tiles first (`Map.Fill`). In the open that is a mound smaller than the crater of a bomb in dirt. They go around walls and not through them, up to 12 tiles away in a tunnel. Placed items stay, and no block is put where someone stands. Dirt and stone that don't fit drop as items; water that doesn't is lost.

Each gives more than it costs, and is made by hand from a bomb:

| Bomb | Besides the bomb | Creates |
|---|---|---|
| Water | 1 water bucket, which comes back empty | 20 tiles of water |
| Dirt | 15 dirt | 20 dirt |
| Stone | 15 stone | 20 stone |

One more gel makes a dirt or a stone bomb sticky, by hand. Those stay on walls and ceilings like the sticky bomb, and build out from there.

- **New bomb that creates**: write what and how much in its `Explosive`, like `{ "Power": 110, "Creates": "Dirt", "Amount": 20 }`, with the name of a solid block of `TileType` or `Water`. `Power` is then only how big the explosion looks. It needs its own `Particles/Explosion<block>.png`, a line in `$ramps` in the script.
- **New bomb**: add an item with an `Explosive` to `Items.json`, like `{ "Power": 150, "Damage": 60, "MiningPower": 40, "Fuse": 3, "Sticks": true }`, and its id to `Items.cs`. Its texture has the 6 frames that the script draws, with the sparks in a second row. `LightColorName` and `LightIntensity` are those of the burning wick; without `IsLightSource`, or it would also shine in the hand.
- **Sprites and sound**: `Tools/GenerateBombSprites.ps1` draws the bombs, their icons and the explosion (`ExplosionManager`), and `Tools/GenerateExplosionSound.ps1` makes the sound.

## Glowsticks

A click throws a glowstick like a bomb: it bounces, rolls and falls, but doesn't explode. It shines from the moment it is thrown, also underwater, where [torches go out](items-and-crafting.md#light-sources), and disappears after 5 minutes (`Seconds`). It can't be picked up again, gives no light in the hand, and like bombs it isn't saved. The sticky ones stay on the first surface they touch and only fall if that is removed.

They are made by hand, 3 from a glass bottle, a fungus and what gives the color: copper ore for red, cactus for green and paleroot for blue. One more gel makes one sticky.

`Bomb` and `Glowstick` share how they fly in `Throwable`, and `BombManager` has all that were thrown.

- **New glowstick**: add an item with a `Glow` to `Items.json`, like `{ "Seconds": 300, "Sticks": true }`, and its id to `Items.cs`. `LightColorName` and `LightIntensity` are its light; without `IsLightSource`, or it would shine in the hand forever. Its texture lies flat, with the stick in the middle.
- **Sprites**: `Tools/GenerateGlowstickSprites.ps1` draws the glowsticks and their icons.

## Potions

Potions are brewed at the alchemy table from [wild plants](plants.md#wild-plants), a glass bottle and something else. The alchemy table (10 wood, 5 glass and 5 stone) and the bottles (2 from one glass) are made at the crafting table.

| Potion | Ingredients | What it does |
|---|---|---|
| Healing | 2 sunpetal, 1 gel | +40 health |
| Mana | 1 sunpetal, 1 paleroot | +50 [mana](#magic) |
| Swiftness | 2 sunpetal, 1 cactus | 25% faster walking for 2 minutes |
| Ironskin | 2 paleroot, 1 iron ore | +4 defense for 3 minutes |
| Glow | 2 paleroot, 1 fungus | The player gives off light for 4 minutes |
| Spelunker | 2 paleroot, 1 copper ore | Ores up to 20 tiles away glow faintly for 3 minutes, also inside the rock |
| Hunter | 2 paleroot, 1 [firefly](fishing.md#fishing) | Enemies glow red for 3 minutes, also in the dark. Critters don't |
| Wanderlust | 2 paleroot, 1 amethyst | Takes the player to a [random place](#teleporting) of the world |
| Return | 2 sunpetal, 1 quartz | Takes the player back to the [spawn point](#teleporting) |
| Nightmare | 2 paleroot, 3 [nightmare essence](events.md#nightmare-essence) | Brings a [nightmare](events.md#nightmare) at the next dusk |
| Greater healing | 1 emberbloom, 2 sunpetal | +80 health. Needs level 8 |
| Lava ward | 2 emberbloom, 1 paleroot | Lava does nothing for 30 seconds. Needs level 10 |

Left click drinks the selected one, wherever the cursor is, once per click. Right click on one in the inventory, the action bar or a chest drinks it from there. After a potion that heals, no other can be drunk for 30 seconds (`Potion.HealingCooldown`), and at full health they are kept. Those of mana have no such wait, and are kept while it is full. The bottle is used up.

Brewing gives experience in [alchemy](progression.md#secondary-skills), whose skills make potions last longer and restore more, and sometimes give two at once.

The potions made with [fish](fishing.md#what-fish-are-good-for) are the angler, thorns, calm and clarity potions. Meals work the same way.

- **New potion**: add it to `Items` and `Items.json` with a `Potion`, like `{ "Heals": 40 }`, `{ "Mana": 50 }` or `{ "Effect": "Swiftness", "Seconds": 120 }` or `{ "Teleports": "Random" }` or `{ "Brings": "Nightmare" }`, and its recipe to `Recipes.json`, with an `Experience` if it should teach more than 20.
- **Sprites**: `Tools/GeneratePotionSprites.ps1` draws the potions, the bottle, the alchemy table and the icon of the cooldown.

### Teleporting

The wanderlust potion and the potion of return can be brewed, and are also in the chests of every depth, from the workshop to the underworld, with the chances in `Data/ChestLoot.json`. Only new worlds have them there, because chests are filled when the world is made.

- **Random place**: anywhere in the world with flat ground and room to stand, also deep below and where the player has never been. It is never in water or lava, on a cactus or a pressure plate, nor in a [dungeon](biomes.md#the-dungeon), which is sealed: without an iron pickaxe there would be no way out. What lives there is not checked. Most of the world is not loaded, so `TeleportFinder` reads random chunks from the save until one has a place. If it finds none, the potion is kept.
- **Spawn point**: where the player starts and appears after dying (`Map.SpawnPoint`).
- **Arriving**: the blocks around are loaded before the player is seen there, and the screen fades in once the place is lit (`Game.ShowArrival`, also after dying). Use it for anything else that puts the player far away, or nothing shows there until they move.
- **What comes along**: companions fly after the player, and so does a boss. Other mobs stay behind, and what was flying to the player falls to the ground.
- **New destination**: add it to `TeleportDestination`, find the place in `PlayerActions.TryDrink`, and describe it in `ItemDetails`.

## Status effects

Status effects help or hinder the player for a while. They are shown above the health bar as icons with the time left: green boxes for the good ones and red for the harmful ones, the debuffs. Getting one again starts its time over, but doesn't make it stronger. Different ones add up. They are not saved, and end when the player respawns. Mobs can have them too (`Entity.AddEffect`), but only their light, their `Tint`, their `SpeedFactor` and their `DamagePerSecond` do something to them.

- **Frozen**: the player turns blue, walks at half speed and jumps half as high, which is still enough to get onto a block. The hits of the ice slime give it for 4 seconds, and those of the frozen zombie for 3. The spells of the ice tome, and sometimes the arrows of the ice bow, give it to mobs, which also turn blue and move at half speed, but jump as high as always.
- **Broken armor**: the player has half the defense, rounded down, also of that from sets and potions. The hits of the sand slime and the quartz guardian give it for 8 seconds, and those of the fungal brute for 4. The hit that gives it still counts the whole defense. `Tools/GenerateBrokenArmorSprites.ps1` draws its icon.
- **Burning**: who has it, the player or a mob, is covered in flames that give light, and loses 4 health per second. Armor doesn't help, but unlike a hit it doesn't stop other hits from hurting. [Lava](weather-and-liquids.md#lava) always gives it, for as long as it is touched and 3 seconds more; while in it, only the lava itself hurts. Fire arrows and the fire tome give it to mobs. It goes out, and can't start, when the middle of the body is under water or while rain falls on the body: a roof or a wall behind keeps the rain off, and snow doesn't count. Lava still hurts in the rain, and the lava ward potion keeps lava from giving it. `FlameManager` draws the flames, which fade in and out at random places of the body, more of them on larger ones, and `Tools/GenerateBurningSprites.ps1` their sprites and the icon.
- **Void flames**: the same as burning, but purple, and they take 8 health per second. Water and rain put them out too. Void arrows, and any arrow from the void bow, give them to mobs. Who also burns loses health to both.
- **Poisoned**: loses 2 health per second, whatever the armor, but never the last point of health (`LeavesAlive`), and turns green. Water doesn't help. The [hornets and the vine spiders](biomes.md#dark-forest) give it to the player for 5 seconds with each hit. `Tools/GenerateDarkForestMobSprites.ps1` draws its icon.
- **Shocked**: walks at 40% of the speed, jumps half as high and turns pale blue. The [stitched monster](events.md#stitched-monster) gives it. Who is wet, in water or in the rain, always gets it, whatever the chance (`IsElectric`).
- **Dreamless**: no enemies appear. From being near a [dreamcatcher](events.md#nightmare-essence).
- **Swiftness, Ironskin, Glow, Spelunker, Hunter and Lava ward**: from [potions](#potions).
- **Well fed, Hearty and Feasted**: from [meals](fishing.md#what-fish-are-good-for), only one at a time. **Angling, Thorns, Calm and Clarity**: from the potions made with fish.
- **Warm**: more health comes back each second. From being near a [campfire](items-and-crafting.md#campfire).
- **Ores that glow**: those with `"IsOre": true` in `Tiles.json`. `OreGlow` has how bright they are, and the light fades over the last 5 tiles.
- **Healing cooldown**: no potion that heals can be drunk.
- **New effect**: add it to `StatusEffect`, and what it does to `StatusEffectRules`: any of the [bonuses](#bonuses), or something that only status effects do, like `DamagePerSecond`. With `Flames`, the name of a texture in `Particles/`, it is a fire: it shows those flames, and goes out when wet. Then give it with a `Potion` in `Items.json`, with `HitDebuff` in `Mobs.json` or on ammunition, tomes and melee weapons in `Items.json`, or with `Entity.AddEffect`.

## Death

When the health of the player runs out, they vanish in a puff of smoke like the mobs, and the world stands still for 3 seconds (`DeathPause`) under the message "You died", and the [experience](progression.md#levels) towards the next level is lost. Then the player appears at the [spawn point](#teleporting) with full health and mana, and without status effects. Nothing that is carried is lost.

- **While dead**: `Game` runs no steps, so nothing moves. The windows close, and only the pause menu can be opened, which also stops the countdown.
- **Leaving the world**: the experience is taken at the moment of death, and leaving before the 3 seconds are over saves the player at the spawn point, so neither can be avoided. There is no autosave while dead.
