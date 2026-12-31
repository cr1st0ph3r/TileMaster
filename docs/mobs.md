# Mobs

Enemies and critters: spawning, behavior, drops and difficulty.

## Mobs

Mobs are defined in `Data/Mobs.json` and owned by `MobManager`, which spawns, updates and removes them. A mob with a `Spawn` rule appears on its own: each second it has `Chance` of being placed just off-screen, on the ground, where the light is at most `MaxLight`. The zombie uses 0.5, which allows the surface at night and while it rains, and dark caves at any time, but not places lit by torches. `NeedsRain` limits a mob to the moments when it rains where the player is. At most `MobManager.MaxEnemies` are alive at once, and those that stay off-screen for too long are removed.

A `Spawn` rule can also have a `Layer`, the only one where the mob appears, and its own `MaxEnemies`, to stop appearing before the limit and leave room for others. Slimes use both: they appear on the surface at any time of the day, but only while fewer than 3 enemies are alive, so there is always room for zombies at night. Water is solid for them (`Hop`): they hop across its surface, and float up if it covers them. Lava is only for those with `ImmuneToLava`.

| Slime | Id | Health | Attack | Defense | Speed | Jump | Hops every | Chance |
|---|---|---|---|---|---|---|---|---|
| Blue (`Slime`) | 0 | 25 | 6 | 0 | 100 | 350 | 1.4 s | 6% |
| Green | 3 | 35 | 10 | 2 | 130 | 350 | 1.1 s | 4% |
| Red | 4 | 50 | 16 | 4 | 170 | 400 | 0.8 s | 2% |
| Purple | 5 | 80 | 22 | 6 | 140 | 460 | 1.6 s | 1% |
| Sand (desert only) | 6 | 40 | 12 | 3 | 120 | 380 | 1.5 s | 12% |
| Ice (tundra forest only) | 7 | 45 | 10 | 3 | 110 | 380 | 1.5 s | 12% |
| Fungal (fungal caves only) | 10 | 45 | 12 | 3 | 120 | 400 | 1.3 s | 12% |
| Quartz ([geodes](biomes.md#geodes) only) | 19 | 75 | 20 | 8 | 130 | 440 | 1.2 s | 12% |
| Void ([the void](biomes.md#the-void) only) | 16 | 160 | 34 | 10 | 170 | 460 | 1 s | 15% |
| Lava ([the underworld](biomes.md#the-underworld) only) | 23 | 80 | 20 | 6 | 160 | 460 | 1 s | 15% |

`TopLayer` is the highest layer where a mob appears; it also appears in those below. The miner zombie uses `Underground`, so it only appears below the caverns, down to the depths.

A `Spawn` rule can have a `Biome` too, the only one where the mob appears. `BiomeFinder` tells it from the place where the mob would appear. On the surface layer the most common block around it decides: dirt or grass is `Forest`, sand or sandstone is `Desert`, snow or ice is `TundraForest`. Air doesn't count, and where another block is the most common, there is no biome. These three are only on the surface layer. The blocks of the void are `Void`, on the surface and below it, and mobs without a `Biome` don't appear there. Only below the surface there is `Underworld`, of ash and basalt, where they don't appear either, `Fungal`, of mud and with at least 10 blocks of fungal grass around (`MinFungalGrass`), `Geode`, of quartz of any color, and `Dungeon`, which only a background of dungeon brick tells. Mobs without a `Biome` don't appear in the dungeon either, only the [skeletons](biomes.md#the-dungeon) do. In the caves the [background](blocks.md#background) right behind the place comes first (`WallReach`): if most of it is of one of these biomes, that is the biome, however much rock there is around. Otherwise the most common block decides, as on the surface. Only where neither tells of a biome are they plain caves. The sand, ice, fungal and quartz slimes, the frozen and fungal zombies, the fungal bat, the evil snowman and the quartz guardian use it. The fungal ones and those of the geodes have a `MaxLight` of 0.8, because the grass or the crystals of their caves shine.


For the quartz slime and the quartz guardian, what counts is the biome where the player is (`UsesPlayerBiome`), because little of a geode is off the screen. While the player is in one, they can also appear in the caves around it, from where they can't get in, and are removed like any mob that stays off the screen. `MaxOfKind` limits how many of a kind are alive at once: only one guardian is.

Mobs with `"MobType": 1` are critters: harmless, and only the player hurts them, enemies leave them alone. They use the same `Spawn` rules, except that `MaxEnemies` and the difficulty don't count for them: at most `MobManager.MaxCritters` are alive at once, besides the enemies, and they stay until the player goes away. A [bug net](fishing.md#the-bug-net) catches those with a `CaughtItem`, for bait. Where each appears is in the [table of bait](fishing.md#fishing). `MaxOfKind` keeps each kind to 2, so there is room for the others. The glowing snail lights the caverns because its `WornItem` is the fungus lamp, and the firefly wears itself.

Critters have no target. Those with the movements `Walk` and `Hop` stroll to one side, rest, and go on, and turn back where something is in the way (`Movement.Stroll`). `Flutter` is the one of butterflies, moths and fireflies: like `Fly`, but they start on the ground and stay within 4 tiles above it (`Flutter.MaxHeight`), where a net reaches. The `Time` of a `Spawn` rule is `Day`, while the sun shines and no clouds cover it, or `Night`. When it ends, the critters with it are removed as soon as they are off the screen.

The raincoat zombie (id 21) appears on the surface of the forest only while it [rains](weather-and-liquids.md#weather), with or without fog, day and night, besides the normal one. It is a bit faster and tougher, with 40 health, 16 attack and 2 defense, and sometimes leaves water bombs. When the rain ends it stays, and during the day it leaves once the sky clears.

The cave bat (id 14) appears on the surface at night and while it rains, like the zombie, and in dark caves at any time. On the surface it leaves at dawn, except those that hang from a ceiling of blocks. It is weak, with 15 health, 5 attack and no defense, but it is fast and passes over the player again and again. Half of them (`RoostChance`) appear hanging from a ceiling, or from a horizontal branch of a tree (`TreeAutotile.IsHorizontalBranch`). They stay there until the player is within 10 tiles (`Fly.WakeDistance`), something hurts them or the block or branch above is gone, and from then on they never stop flying. At most `MobManager.MaxRoosting` hang at once. They don't count as enemies for `MaxEnemies` until they wake, and are not removed for being off-screen.

The fungal bat (id 15) is its variant of the [fungal caves](biomes.md#fungal-caves), and only appears there. It is a bit slower but stronger, with 22 health, 8 attack and 1 defense, and half of the time it leaves a fungus. The strongest mob of those caves is the [fungal brute](biomes.md#fungal-caves) (id 31).

A mob that is hurt, also a critter, has a small health bar under it (`MobHealthBar`), which goes from green through yellow to red as it loses health. Mobs with all their health have none.

- **New enemy**: add it to `Mobs.json` with its hitbox size and a `Spawn` rule, and its sprites to `Content/Entities/<Name>`. Its `Description` is for the [almanac](progression.md#almanac). Enemies with `AttackPower` hurt the player on contact.
- **New slime color**: add it to `Tools/GenerateSlimeSprites.ps1`, which recolors the blue slime and enlarges the green one for the giant slime, and run it. Then add the mob to `Mobs.json` and its sprites to `Content.mgcb`.
- **Mob that lives in lava**: set `ImmuneToLava` in `Mobs.json`. Neither lava nor burning hurts it.
- **Bat sprites**: `Tools/GenerateCaveBatSprites.ps1` draws the bats, the fungal one with other colors and a mushroom on its head, and those of the void and the underworld with other colors.
- **Raincoat zombie sprites**: `Tools/GenerateRaincoatZombieSprites.ps1` draws a raincoat and boots over the zombie. Run it again if the zombie changes.
- **Skeleton sprites**: `Tools/GenerateSkeletonSprites.ps1` draws the armored one, the archer and its arrow, and the casters, which only differ in their colors. At its end are the king, made of the same pieces at twice the size, his throne, his sword and his crown. The head and the body are drawn letter by letter, and the limbs from the angles of their joints, so other poses only need other angles.
- **Snail sprites**: `Tools/GenerateSnailSprites.ps1` draws both snails, the same drawing with other colors. There is one frame: the game turns it to the side it is on, also on the diagonals of slopes, and swings it around outer corners (`Snail.Slopes.cs`).
- **Stuck mobs**: a mob that chases the player but gets nowhere for 3 seconds (`Movement.StuckTime`), like behind a high wall or right above the player, goes 4 to 8 tiles away and then chases again. Zombies that are breaking a door stay at it.
- **Flying**: mobs with the movement `Fly` never stop in mid-air. Their speed changes only little by little, so to turn back they first slow down, and swoop around. They bounce off blocks, water and lava, pass through platforms, and when a block is between them and the player they fly along it for a moment to look for a way around. They appear in the air, and with a `RoostChance` in their `Spawn` rule some of them hang from a ceiling instead. The sprite `<Name>` is the one hanging, and `Walk` the flapping.
- **Leaving at dawn**: mobs with `RetreatsAtDawn` that are on the surface layer at sunrise, or when the sky clears during the day, walk off the screen, and are removed as soon as they are out of sight.
- **Held items**: a mob with a `HeldItem` rule has `Chance` of spawning with that item in its hand, held at `HandX`, `HandY` of its sprite. Light sources light the way as the mob moves; 5% of the zombies carry a torch, which [goes out underwater](items-and-crafting.md#light-sources). The item is in `Mob.HeldItem`, and always drops when the mob is defeated.
- **Worn items**: `WornItem` is the `Name` of an item that all the mobs of a kind wear. A light source lights the way, like the helmet of the miner zombie. It has to be drawn in the sprite, and only drops if it is also in `Drops`.
- **Drops**: `Drops` lists what a mob can leave when it is defeated, like `{ "Item": "Pebble", "Chance": 0.5, "Min": 1, "Max": 3 }`. `Item` is a `Name` from `Items.json`. Each line has its own chance, so a mob can leave several items or none. `Chance`, `Min` and `Max` are 1 when left out. Mobs that leave or despawn drop nothing, and mistakes in the file are reported when the game starts. The enemies of a biome with its own grass also leave [its seed](plants.md#grass-seeds), but rarely.
- **Debuffs**: `HitDebuff` gives a debuff to the player with each hit, like `{ "Type": "Frozen", "Seconds": 4 }`, or only with some of them with a `Chance` below 1 (see [Status effects](equipment-and-combat.md#status-effects)).
- **Sounds**: `JumpSound`, `IdleSound`, `WalkSound`, `HurtSound`, `DeathSound` and `FallSound` are names from the enum `Sound`, all optional. The `WalkSound` is a longer one that goes on while the mob walks and waits while it stands (`SoundManager.UpdateWalks`); the bones of the skeletons rattle that way. Each mob plays its own, so a group is louder than one, and the volume in `SoundManager.Definitions` has to be low. The last hit plays the `DeathSound` instead of the `HurtSound`, or the `HurtSound` again for mobs without one.
- **Throwing**: `Throw` lets a mob throw something at the player from a distance, like the snowballs of the evil snowman and the shards of the quartz guardian. It needs a `Name`, `Damage`, `Speed`, `Interval`, and the `MinDistance` and `MaxDistance` to the player in tiles; `Knockback` and `Sound` are optional. So is `KeepDistance`, in tiles, for those that walk and would rather throw than touch the player: while they see the player they go away from one who is nearer, and stand still from there on (`Movement.KeepDistance`). Without it they keep coming. So are `StartY`, the height where it starts in pixels below the top of the mob, for those that don't raise an arm, and `AmmoType`, for those that shoot, like the arrows of the skeleton archer: it gives the sound of the hit, and the almanac then says that it shoots. What misses is gone, also arrows. `Spell` is the name of a tome, for those that cast: the bolt then looks, flies, shines and sounds like that of the player, and gives the same debuff, so it needs no sprite of its own. The damage and the speed are still those of the mob. The mob has to be on screen with no block between it and the player. It aims at where the player is when it lets go, so moving away dodges it. The level and the difficulty change the damage as they do for hits. The sprites `Throw` (one frame, with the arm up) and `<Name>` go with the others of the mob. Only mobs that walk stand still to throw.
- **Testing**: the command `add mob 2 cur` places a zombie at the cursor, `add mob 2 5 cur` five of them side by side (up to 50), `add mob 2 cur item` one that always carries its item, `add mob 14 cur roost` a bat hanging from the block or branch above the cursor, and `set time night` brings the night.

## Bosses

A mob with `IsBoss` is a boss. While it is alive (`MobManager.IsBossAlive`) no other enemy or critter appears on its own, only those that the boss calls. Those that were already there stay. The fight ends when the boss is defeated, or when the player is, which removes every mob. Running away doesn't end it: a boss that is off the screen for 5 seconds (`BossReturnTime`), or that is left too far behind, comes back on the screen, up to 10 tiles above the player or as close to that as it fits. If it fits nowhere, like around a narrow cave, it waits until it does. A boss is stuck when for 5 seconds (`BossStuckTime`) it neither gets anywhere nor touches the player, and walls or ceilings stop its hops (`Hop.HopsInVain`), like under a roof or in a pit. Dodging it in the open is not enough. Only bosses that hop notice it. It then reappears 10 tiles above where it was (`BossEscapeTiles`). If it doesn't fit there, or it falls back to where it was stuck, it comes back above the player instead. Bosses are not saved, so leaving the world also ends the fight. They don't count for the achievements about each type of a family.

The giant slime (id 22) is the first one: a green slime four times as large and with four times the health, 140, that jumps four times as high. Its attack, defense and speed are those of the green slime. Every 8 seconds, while it stands on the screen, it calls 2 or 3 blue, green, sand or ice slimes, which jump out of it. At most 4 of them are alive at once, 2 on peaceful and 3 on easy, also counting those of other bosses and those left by a defeated one. They stay when it is defeated. It doesn't appear on its own yet: use `add mob 22 cur`.

The skeleton king (id 30) sits on the bone throne in the great hall of every [dungeon](biomes.md#the-dungeon), and does nothing until the player uses the throne with the right button (`MobManager.Wake`). It has 600 health, 32 attack and 12 defense, is twice as tall as its guards, and attacks hardly push it (`KnockbackFactor`). It takes 1.5 seconds to get up, and hurts nobody until then.

- It walks at the player, jumps onto the balconies, and swings its sword, which reaches 3 tiles. The sword goes over its head first.
- Every 8 seconds it puts its head down and charges, for 40 damage, if the player is about as high as it is. It chose the side before, so a jump onto a balcony dodges it. The wall at the end stuns it for 2 seconds, when it neither moves nor hurts.
- Below half its health its eyes burn, it walks, charges and attacks 35% faster, and every 10 seconds it calls 1 or 2 armored skeletons or archers, at most 3 at once.

It never leaves its hall on foot: it is taller than the openings in the walls, and doesn't use those in the ceiling and the floor (`Walk.HasRoom`). If the player goes away, it comes back like any boss where it fits. If the player is defeated, it is on its throne again, and so it is after leaving the world. Once it is defeated the throne crumbles, so there is one king in each dungeon. It always leaves 5 to 10 iron ore and 2 or 3 mana potions, half of the time its greatsword, which is slow (0.6 seconds for 40 damage) but reaches further than any other sword, and a quarter of the time its [crown](equipment-and-combat.md#magical-items). One from `add mob 30 cur` has no throne.

- **New boss**: add it like any other enemy, with `"IsBoss": true`. Without a `Spawn` rule it never appears on its own, and it still comes back to the player.
- **Calling others**: `Summon` lets any mob call others, like `{ "Mobs": [ "Slime", "Ice Slime" ], "Interval": 8, "Min": 2, "Max": 3, "MaxAlive": 4 }`. `Mobs` are names from `Mobs.json`, but not of bosses. `MaxAlive` is lower on the easier difficulties, like the limit of enemies, but never higher. With `OnlyEnraged` it only calls once its `Rage` started.
- **Attacks with a warning**: `Swing` hits with a weapon from a distance, `Charge` runs at the player, and `Rage` makes a mob faster when it has little health left. Any mob that walks can have them, see `MobSwing`, `MobCharge` and `MobRage`. `MobManager.UpdateAttacks` decides what comes next, and `Mob.Action` is what it is doing. They need sprites of their own, listed in `ReferenceMob`.
- **Boss on a throne**: add an item with `"InteractionType": 5`, the name of the `Boss`, `"IsUnbreakable": true`, and the boss sitting on it as its `ActiveTextureName`. It is placed when the world is made, and needs nothing else in the save.

## Difficulty

The difficulty is chosen in the settings menu, is the same for every world, and takes effect right away. The values in `Mobs.json` are those of normal, and `DifficultyRules` multiplies them for the others:

| | Peaceful | Easy | Normal | Hard |
|---|---|---|---|---|
| Spawn chance | x0.5 | x0.75 | x1 | x1.5 |
| Enemies at once (slimes stop at) | 2 (1) | 4 (2) | 5 (3) | 8 (5) |
| Mob damage | none | x0.5 | x1 | x1.5 |
| Drop chance | x0.5 | x0.75 | x1 | x1.5 |
| Levels of enemies (see [Levels](progression.md#levels)) | +0 | +0 | +0 | +1 to 3 |
| Zombies break [doors](blocks.md#doors) | no | no | no | yes |

Drops that are certain, like gel from slimes, stay certain on every difficulty. A drop chance above 1 is a chance to leave the drop twice. On peaceful, mobs still appear, because torches need gel, but they don't hit or give debuffs. Lava, cacti and the items that mobs carry are the same on all of them.
