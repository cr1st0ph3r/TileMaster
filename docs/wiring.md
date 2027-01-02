# Wiring and traps

Wires, the pliers that lay them, the plates, levers and chests that send signals, and the doors and traps that react to them.

## Wires

A wire joins what is in two places, however far apart, in front of blocks or behind them. It runs through the ground as well as through the air, and stays when the block in its tile is mined or placed. There are ten colors, and a tile can have all of them: wires of the same color connect at the four sides of a tile, and those of different colors never touch, so they can cross.

Nobody sees the wires without [pliers](#pliers). With them anywhere in the inventory, the action bar or at the cursor, every wire on the screen is drawn over the world, also in the dark and inside the ground. That makes them the way to find the traps of the [caves and the dungeon](#traps-in-the-world) before stepping on them.

`WiringManager`, which belongs to the `Map`, lays, cuts and follows the wires. Each tile keeps its colors as the bits of `CollisionTile.Wires`, one for each `WireColor`, and they are saved at the end of each chunk; worlds from before have none. `WireRenderer` draws them.

- **New color**: add it at the end of `WireColor`, which has room for 16, and its look to `WireRenderer`.

## Pliers

Made at the anvil from iron and wood. While the player has them, a button at the left of the action bar shows the color in use and how much wire is left (`WirePicker`). A click on it opens the ten colors to choose from.

The left button lays wire of that color, one for each tile, taken from anywhere in the inventory. The right button cuts it and gives it back; the other colors in the tile stay. Both can be held and dragged. Where there is no wire of that color, the right button does what it always does, like opening doors and pulling levers. The pliers work as far as the other tools. Twenty pieces of wire are made from a copper ingot at the anvil.

## Pressure plates

A pressure plate sends a signal when someone steps on it: the player, an enemy or a critter. It does it once, when it goes down, and again only after everyone got off it. Who jumps over it doesn't press it.

It lies on the flat top of a solid block, and drops when that block is mined or made into a slope. It is made from stone bricks at the crafting table.

## Levers

A right-click pulls a lever to its other side, which sends a signal each time, whatever side it is on. It is placed like a torch: on the floor, at the side of a block or on a background wall. It is made from a stone brick and wood at the crafting table. Only the player can use it.

Its side is kept in `CollisionTile.IsLeverPulled`, and saved after the wires of each chunk. `WiringManager.Pull` flips it.

## Wired chests

A chest with a wire behind any of its tiles sends a signal each time it is opened (`WiringManager.OpenChest`). Closing it sends none, and neither does a right-click while a chest is already open. So it can open a door, or guard itself with a trap. `Game` plays the sounds of the lid, `Sound.ChestOpen` and `Sound.ChestClose`, for every chest. Chests without wires are just chests, and signals do nothing to them. Some of those of new worlds are [trapped](#trapped-chests).

## Wired doors

A signal that reaches any tile of a [door](blocks.md#doors) opens it if it is closed, and closes it if it is open. Several wires to the same door count as one. It stays open if someone is in the way, and stays as it is while a part of it isn't loaded. It can still be opened by hand.

A door doesn't know which side a lever is on, so two levers can share one. A pressure plate at each side lets who walks through open it with the first and close it with the second. Enemies step on plates too, so a door that should keep them out is better with a lever.

### Secret doors

The secret door looks like dungeon brick, also on the map. Only signals move it, and no light gets through while it is closed. It is as tough as the brick: it needs an iron pickaxe, withstands bombs, and the zombies don't touch it. The light that shows other caves through their walls doesn't show the room behind it, until the door opens or there is another way in (`TileShadeManager.FindSecretRooms`). That is for rooms of up to 150 open tiles, and light inside them works as always. New [dungeons](biomes.md#secret-rooms) have some. There is no recipe, but who mines one can place it at home.

- **New secret door**: an item like any other [door](blocks.md#doors), with `"IsSecret": true`, and `RequiredToolPower` if not any pickaxe should take it down. The map shows all of them as dungeon brick (`ExploredMap.Reveal`).

## Signals

A signal goes through the wires of every color in the tile it starts from, all at once (`WiringManager.Signal`). Everything on the way reacts, once for each signal even if several wires lead there. It doesn't get to the parts of the world that aren't loaded, far from the player.

- **New trap or device**: give its tile to `WiringManager.IsTrap` and say what a signal does to it in `WiringManager.Activate`. One that is a placed item, like a door, is found in `WiringManager.Signal` instead, once for all its tiles, and goes in `WiringManager.IsDevice`, which shows where it is connected. What needs the rest of the game, like projectiles, goes through an event that `Game.ResetWorld` connects, like `DartShot`.
- **New trigger**: call `WiringManager.Signal` with its tile. One that is stepped on only has to be added to `WiringManager.IsPlate`.
- **Sprites**: `Tools/GenerateWiringSprites.ps1` draws everything of this page.

## Traps

| Trap | What it does |
|---|---|
| Dart trap | Shoots a dart out of each of its four sides that is open, every two seconds at most |
| Piercing dart trap | The same, with darts that go through everyone for half the damage |
| Boulder trap | Lets go of a boulder, once |
| Explosive trap | Blows up 0.7 seconds after the signal, once |

Traps hurt everyone, also enemies, who can be lured into them. Explosive traps kill, see below. For the player the damage of the others depends on the [difficulty](mobs.md#difficulty) like the attacks of mobs, so on peaceful they don't hurt. The defense of who is hit is taken from it. What dies by a trap leaves its items, but gives no experience and doesn't count for the almanac (`Mob.TakeTrapDamage`).

**Darts** fly straight for up to 40 tiles and break on what they hit. They do 20 damage in the caverns and above, 30 in the underground and 40 in the underworld (`WiringManager.GetDartDamage`); `ProjectileManager` has them. Those of the piercing dart trap do half of that, but go on through enemies, critters and the player until they hit a block, and hurt each of them once (`Projectile.Pierces`).

**Boulders** (`Boulder`) are almost two blocks wide. The trap needs that much room below, or it keeps its boulder. Where it lands it rolls towards the player, bounces off walls and crumbles when it gets slow. It does twice the damage of a dart, but hurts everyone only once (`WiringManager.GetBoulderDamage`).

**Explosive traps** hiss when they get the signal, which leaves a moment to run, or to mine them. They explode like a [bomb](equipment-and-combat.md#bombs), a bit stronger (`BombManager.TrapExplosive`): blocks and plates around them break, except for dungeon brick, and walls protect who is behind them. In the open they reach 8 tiles.

Whoever the blast reaches dies, whatever their health and defense, on every difficulty but peaceful, where it doesn't hurt the player (`BombManager.IsDeadlyTo`). Only the whole [void armor](equipment-and-combat.md#equipment) protects from that: it leaves up to 90 damage, which depends on the distance, the defense and the difficulty. Another set does the same with `"BlastProof": true` in `ItemSets.json`. Enemies and critters die too, but bosses only take the damage. The bombs that the player throws are not deadly like this. `BombManager` has both the boulders and the explosions. Neither a falling boulder nor a burning fuse is saved.

Traps are mined like any other block. Dart traps are made at the anvil from stone bricks and iron, piercing ones with twice the iron, boulder traps at the crafting table from stone and a rope, and explosive ones there from bombs and stone bricks. They have no slopes and can't be placed in the background.

## Traps in the world

New worlds have pressure plates on the floor of the caves, from the caverns down, and in most rooms of [the dungeon](biomes.md#the-dungeon) except for the hall of the skeleton king. Half of them are wired to a dart trap in the wall at one side or in the ceiling above, and the others to a boulder in the ceiling or an explosive trap, which is in a wall close by or under the floor. Where a kind doesn't fit there is another one. `TrapGenerator` sets them after everything else is finished, because nothing may change the ground they need. Each trap has a color that touches no other wire, so a plate never sets off the trap of another. Piercing dart traps are never there, they can only be crafted.

The plates are as gray as stone and can be seen by who looks where they walk. They can be jumped over, or mined and kept, and so can the traps. Worlds made before they were added have none.

The levers of the [secret rooms](biomes.md#secret-rooms) are wired before the traps, which keep away from their wires.

### Trapped chests

About one in three of the chests from the caverns down, in the buildings of the caves, the dungeon and its secret rooms, is wired to a trap next to who opens it (`TrapGenerator.TrapChests`). Most of them are explosive: in a wall close by, under the floor, or in the floor itself beside the chest where that is too hard, like in the dungeon. The others are a dart trap or a boulder. The chest survives with what it has, because explosions don't break chests with something inside.

Pliers show the wire. Cutting it makes the chest safe, and so does mining the trap. A different block in the floor or the wall gives it away too. Worlds made before this have none.

- **How many there are**: `TilesPerTrap`, `RoomChance` and `ChestChance` in `TrapGenerator`.
- **Which ones there are**: `Kinds` and `ChestKinds` in `TrapGenerator`, and where each goes in `FindPlaces`.
- **Where they can be**: `CaveGround`, `DungeonGround` and `ChestGround`, for both the floor of the plate or the chest and the wall around the trap.
