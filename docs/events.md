# Events

What now and then happens to the whole world for a night, like the nightmare.

## How events work

Each dusk, at 18:00, every event that the player has the level for gets its chance (`WorldEventRules.Chance`, `MinPlayerLevel`). Only one happens at a time, and it lasts until dawn, at 06:00. Who reaches the level at night waits for the next dusk.

`WorldEventManager` (`map.events`) starts and ends them, and the rest of the game asks it for the `Current` one. It never uses `Game`: `Started` and `Ended` tell it to show the banner and the messages. The event is saved with the world (`WorldData.Event`), so leaving the world doesn't end it, and loading at night never starts another. Dying doesn't end it either.

An event can also be sure to come: `Plan` lets it start at the next dusk, whatever the chance and the level say, like the [nightmare potion](#nightmare-essence) does. That is saved too (`WorldData.PlannedEvent`).

- **Testing**: `set event nightmare` starts one, only at night, so use `set time night` first. `set event none` ends it. The command needs neither luck nor the level.
- **New event**: add it at the end of the enum `WorldEvent`, because its number is in the saves, and give it its rules in `WorldEventRules.All`. What it changes for enemies is there too. Anything else asks `map.events.Current`. For enemies that only come with it, use `Event` in their `Spawn` rule in `Mobs.json`, and `RetreatsAtDawn` to let them leave when it ends. `EnemyDrop` is what any enemy can leave while it lasts.

## Nightmare

From level 10 on, each dusk has a 10% chance to begin a nightmare. While it lasts, enemies appear twice as often (`SpawnRateFactor`), on the surface and in the caves. This is on top of the difficulty and the bonuses of the player. How many can be alive at once stays the same, so those that are defeated are replaced sooner. Critters don't change. Enemies leave what they always do, and sometimes [nightmare essence](#nightmare-essence).

The moon shows it too: it is twice as large, with burning eyes and a grin full of teeth, and glows red (`NightmareMoon`, drawn by `SkyRenderer`). Like any moon, clouds hide it.

### Witch

The witch (id 48) only appears during nightmares, on the surface of any biome but the void, at most 2 at once. She is a bit stronger than the zombie, with 40 health, 18 attack and 2 defense, and hits harder. Every 2.6 seconds she casts one of three bolts, picked by chance, which are those of the [tomes](equipment-and-combat.md#magic):

| Bolt | Damage | Besides |
|---|---|---|
| Fire | 18 | Can set the player on fire |
| Ice | 16 | Freezes the player |
| Arcane | 20 | The fastest |

She never lands. She sweeps from side to side over the player (`Broom`), about 12 tiles up and never less than 10 above the ground or water (`MinAltitude`), so it takes a bow or a spell to reach her. She climbs before she gets to a hill. Only a ceiling can keep her lower. She casts nothing through blocks, so a roof keeps the player safe. She leaves at dawn, like the zombies, or once the sky clears. She often leaves nightmare essence, now and then a mana potion, and rarely one of her tomes.

- **Sprites**: `Tools/GenerateWitchSprites.ps1` draws her.

### Stitched monster

The stitched monster (id 49), after the one of Frankenstein, also only appears during nightmares, on the surface of any biome but the void, and there is never more than one. He is slow, but has 150 health, 28 attack and 6 defense, and hardly anything pushes him back.

- **Charge**: every 6 seconds he lowers his head and runs at the player. Jump over him, or let him run into a wall, which stuns him for 2 seconds.
- **Rage**: below half of his health his eyes burn, the bolts in his neck spark, and he is half as fast again.
- **Shock**: each hit has a 50% chance to [shock](equipment-and-combat.md#status-effects) the player for 1.5 seconds. Who is wet, in water or in the rain, always gets it.
- **Doors**: on the [difficulties](mobs.md#difficulty) where enemies break doors, he is the quickest at it.

He leaves at dawn, like the witch. He always leaves nightmare essence.

- **Sprites**: `Tools/GenerateStitchedMonsterSprites.ps1` draws him, the icons of the shock and the essence, and the dreamcatcher.

### Nightmare essence

Every enemy defeated during a nightmare has a 10% chance to leave a nightmare essence (`WorldEventRules.EnemyDrop`), also in the caves. The witch has 30%, and the stitched monster always leaves 2 to 4: those that have it among their own `Drops` don't get the other chance. Like all drops it depends on the difficulty. There is no other way to get it. It is good for:

- **Nightmare potion**: 3 essence, 2 paleroot and a glass bottle, at the alchemy table. Who drinks it brings a nightmare at the next dusk, at any level. At night that is the dusk of the day after. While one is on its way, no other can be drunk.
- **Dreamcatcher**: 8 essence, 5 wood and 3 rope, at the crafting table. It is placed like a lantern. While the player is within 20 tiles of it (`Map.DreamcatcherRange`), also behind a wall, and for 2 seconds after leaving, they have the status effect Dreamless, and no enemies appear. Those that are already there stay, critters still come, and so do bosses that are called. It works on every night and in caves too.
