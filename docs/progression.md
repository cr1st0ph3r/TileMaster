# Progression

Ages, levels, skills, achievements and the almanac.

## Ages

The player goes through ages by working better metals. Mobs only drop the ores of the ages up to theirs:

| Age | Reached by making | Mobs also drop |
|---|---|---|
| Copper | The start | Copper ore |
| Bronze | Anything of bronze at the anvil | Tin ore |
| Iron | Anything of iron or of the metal of the void at the anvil, or the steel sword | Iron ore |

Only making an item counts, not smelting ingots nor finding it. Making something of iron first skips the Bronze Age, and unlocks its drops too. Slimes and bats have a 5% chance of leaving each ore, zombies and evil snowmen 8%, and miner zombies, which leave up to 3, 25% for copper and tin and 40% for iron. A banner and a sound announce each new age.

The age is in `Player.Age` and is saved with the player, so each world has its own. In saves from before there were ages, it is that of the gear the player carries and wears (`Player.GuessAge`).

- **Items**: `Age` in `Items.json` is the age that making the item brings, and mobs don't drop the item before it, whatever their `Drops` say. Leave it out for items that don't belong to any.
- **New age**: add it to the `Age` enum, in order, and set it on its ore and its gear. Then add the ore to the `Drops` of the mobs.
- **Sound**: `Tools/GenerateAgeSound.ps1` makes it.

## Levels

The player starts at level 1 and gains experience by defeating enemies, up to level 30. Each level gives 3 health and a [skill point](#skills). The level is at the left of the health bar, with the experience towards the next one in a line below, and in the stats under the inventory.

Enemies have levels too, which the player is not shown. A new one is at most 1 level away from the player, but always within the range of its layer, so the surface gets safer with time and going deep early is dangerous:

| Layer | Levels |
|---|---|
| Sky and surface | 1 to 8 |
| Caverns | 5 to 15 |
| Underground and underworld | 10 to 30 |

On hard they are 1 to 3 levels higher than that. The values in `Mobs.json` are those of level 1. Each level after it adds 8% of the health and 5% of the attack, but no defense, which would make weak weapons useless. That is more than the player gains, so better gear is what keeps the player ahead. Critters have no levels.

- **Experience**: an enemy gives as much as its health and its attack together, with its level. From more than 2 levels below the player it gives 20% less for each one, down to 10%. The next level takes 100 for each level the player has. Enemies that only lava or cacti hurt give none, and neither do critters.
- **Dying**: the player loses all the experience towards the next level (`Player.LoseExperience`), but never a level, nor anything of the secondary skills. See [Death](equipment-and-combat.md#death).
- **Recipes**: some special ones need a level (`Level` in `Recipes.json`): the slime slayer 3, the cactus armor 5, the greater healing potion 8 and the lava ward potion 10. Metals need none, because going down for the ore is what makes them hard to get.
- **Saves**: the level is saved with the player. In saves from before there were levels, it is 1, 5 or 10 for the Copper, Bronze and Iron [Age](#ages).
- **Sound**: `Player.LevelReached` plays `level_up`, once even if several levels are gained together.
- **Balance**: all the numbers are in `LevelRules`, and what hard adds in `DifficultyRules`.
- **Testing**: the command `set level 10` changes the level of the player. `add mob` picks the level of the mobs as when they appear on their own.

## Skills

Each level after the first gives a skill point. From level 3 on (`SkillRules.UnlockLevel`) the K key, or the button at the top of the screen, opens the skills, where a click spends a point. Points from before are kept until then. The main skills have a tree for each way to fight, and further down it takes some points spent in the same tree:

| Needs | Melee | Ranged | Magic |
|---|---|---|---|
| | Sharp Edge (5): +1 damage | Steady Aim (5): +1 damage | Arcane Power (5): +1 damage |
| 3 points | Thick Skin (3): +1 defense | Thrift (3): 10% chance to save ammunition | Meditation (3): +20 mana, +1 mana per second |
| 6 points | Battle Fury (3): +10% damage | Deadeye (3): +10% damage | Spell Mastery (3): +10% damage |

In brackets is how many points each takes, and what follows is for each point. All together take 33, and level 30 gives 29, so nobody masters everything. Points can't be taken back. Gloves can be [enchanted](equipment-and-combat.md#enchanting) to give one more point of some skills, which the window shows apart.

### Secondary skills

The second page of the window has the secondary skills: a list with the level of each, and the tree of the selected one. For now they are [fishing](fishing.md), alchemy, which is brewing [potions](equipment-and-combat.md#potions), blacksmithing, making things at the [anvil](blocks.md#copper-tin-and-bronze), [jewelcrafting](items-and-crafting.md#jewelcrafting), and cooking [meals](fishing.md#what-fish-are-good-for) at a campfire. They get better by doing them: each has its own level, up to 12 (`PracticeRules`), and each level after the first gives a point for its own tree. They never take points from the main skills, and one player can master all of them. They don't need level 3: the window opens as soon as one of them was practised.

| Needs | Fishing | Alchemy | Blacksmithing | Jewelcrafting | Cooking |
|---|---|---|---|---|---|
| | Tempting Lure (5): +5 bait power | Slow Brew (5): effects of potions last 10% longer | Careful Hammer (5): 5% chance to save each ingot | Steady Hand (5): 6% chance to save each quartz | Slow Roast (5): effects of meals last 10% longer |
| 3 points | Light Nibble (3): 15% chance to keep the bait | Strong Remedies (3): potions restore 10% more health and mana | Sharp Tools (3): pickaxes, hammers and shears work 10% faster | Double Cut (3): 10% chance to cut two gemstones | Nothing Wasted (3): 10% chance to save each cooked fish |
| 6 points | Double Catch (3): 10% chance to catch two fish | Double Brew (3): 10% chance to brew two potions | Masterwork (3): 10% chance that gear comes out enchanted | Flawless Setting (3): 10% chance that a ring comes out enchanted | Second Helping (3): 10% chance to cook two meals |

Level 2 takes 40 experience, and each one after it 40 more than the one before. A common fish gives 10, rare ones up to 50, and what is no fish 5 (`Experience` in `Fishing.json`). A potion gives 20 when it is brewed, those with fish 30 or 40, and those with emberbloom 50 (`Experience` in `Recipes.json`). Meals are no potions: the skills of alchemy don't change them, nor those of cooking the potions. The anvil teaches by its ingots: 5 for each of copper, 8 for bronze, 10 for iron and 15 for the metal of the void. A gemstone gives 30, a diamond 70 and a ring 50. A cooked fish gives 20, a mushroom stew 50 and a golden roast 100.

Ingots are only saved at the anvil, quartz at the jewelcrafting station, and fish at the campfire. A masterwork has one of the [enchantments](equipment-and-combat.md#enchanting) for its kind, also those that are otherwise only found, so nothing happens to helmets, leggings and tools.

- **New skill**: add it to `Skill`, and to `SkillRules` in the order of its tree, with any of the [bonuses](equipment-and-combat.md#bonuses) for each point. A tree with more than three needs a higher `WindowLayout.SkillsHeight`.
- **New secondary skill**: add it to `SkillTree` after `Fishing`, give it skills that take 11 points together, and call `Player.Practise` where the player does it. For what is made at a station, add the station to `PracticeRules.GetTree` instead, and its recipes teach it. Say how it is learned in `PracticeRules.GetPractice`. Its level, its messages, the window, the saves and the command follow. The list has room for six.
- **Saves**: only the points spent on each skill are saved, by its name in `Skill`, and the experience of each secondary skill; those left follow from the level. Worlds from before there were skills have all of them left to spend.
- **Testing**: `set level` gives the points of that level. If it is too low for those already spent, they are all given back. `set fishing 5`, `set alchemy 5` and so on do the same for a secondary skill.

## Achievements

Achievements are things to accomplish, once in each world. They give nothing but the honor. ACHIEVEMENTS in the pause menu lists them all, with the progress of those that take several steps, and a box at the top right corner tells when one is unlocked.

| Achievement | Unlocked by |
|---|---|
| First Blood | Defeating an enemy |
| Bottoms Up | Drinking a potion |
| Gear Up | Wearing a piece of armor in every slot, of any material. Accessories don't count |
| Perfect Match | Wearing a complete [set of armor](equipment-and-combat.md#equipment) |
| Something Special | Getting a [magical item](equipment-and-combat.md#magical-items), also a rare one |
| Jack of All Trades | Making 25 different items by hand or at the crafting stations |
| Prospector | Carrying every kind of ore at once |
| Slime Time | Defeating one of each type of slime, without the [giant one](mobs.md#bosses) |
| Zombie Slayer | Defeating one of each type of zombie |
| Meltdown | Defeating an evil snowman |
| Regicide | Defeating the [skeleton king](mobs.md#bosses) |
| Monster Hunter | Defeating 100 enemies |
| Explorer | Visiting every biome, also the dark forest, the fungal caves, the void, the underworld, a geode and a [dungeon](biomes.md#the-dungeon) |
| Rock Bottom | Reaching the depths (`Layer.Underworld`), also outside the caverns of [the underworld](biomes.md#the-underworld) |
| Veteran | Reaching level 10 |
| Legend | Reaching level 30 |

Like for experience, enemies that only lava or cacti hurt don't count. An unlocked achievement stays so, also after taking off the armor. In worlds from before there were achievements, what the player has and their level count right away, but what they did before was not written down.

- **New achievement**: add it to `Achievement.All`, with its progress and its goal. `AchievementManager` compares them twice per second. New slimes, zombies, ores and biomes become part of the goals on their own, but not bosses.
- **What the player has done** is in `Player.Records` (`PlayerRecords`), which is saved with the player. Add there what a new achievement has to count.

## Almanac

The almanac tells all there is to know about the enemies. The L key, or the button at the top of the screen, opens it (`AlmanacWindow`). There is a card for each kind of enemy, with the bosses at the end and without critters. It starts as a shadow with how many were defeated, and its name is hidden until the first one. After defeating 50 of a kind (`MobAlmanac.DefeatsNeeded`), or a [boss](mobs.md#bosses) once (`BossDefeatsNeeded`), it is added to the almanac, and a box at the top right corner tells so. A click on its card then shows its description, health, attack, defense, where it appears, what else it can do, and everything it drops with the chances.

Everything comes from `Mobs.json` (`MobDetails`), so it is always up to date. The attack and the drop chances are those of the current [difficulty](mobs.md#difficulty). A chance like "100% +50%" is certain, with 50% to leave it twice. Drops of a later [age](#ages) say which one they need. The health and the attack are those of level 1, because the player is not shown the levels of enemies.

As for the achievements, enemies that only lava or cacti hurt don't count.

- **New enemy**: it gets its card on its own. Give it a `Description` in `Mobs.json`.
- **Saves**: it follows from `Player.Records.Defeated`, which also counted before there was an almanac. Enemies that were already defeated often enough are in it right away.
- **Testing**: the command `set defeated 2 50` sets how many zombies were defeated, and `set defeated all 50` does it for every mob.
