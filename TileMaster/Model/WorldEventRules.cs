using System.Collections.Generic;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>When an event of the world happens, and what it changes. All of them start at dusk and end at dawn.</summary>
    public class WorldEventRules
    {
        /// <summary>The chance that it starts, each dusk.</summary>
        public double Chance { get; init; }

        /// <summary>The level the player needs before it can happen.</summary>
        public int MinPlayerLevel { get; init; } = 1;

        /// <summary>Multiplies how often enemies appear while it lasts. Not how many there can be at once.</summary>
        public float SpawnRateFactor { get; init; } = 1f;

        /// <summary>What every enemy defeated while it lasts can leave besides its own drops, or null. Those that have the item among their own only leave that.</summary>
        public MobDrop EnemyDrop { get; init; }

        /// <summary>What the player is told when it starts: a title, and a smaller line below.</summary>
        public string Title { get; init; }
        public string Subtitle { get; init; }

        /// <summary>What the player is told when it ends.</summary>
        public string EndMessage { get; init; }

        /// <summary>The rules of every event, in the order in which they get their chance. Only one happens at a time.</summary>
        public static IReadOnlyDictionary<WorldEvent, WorldEventRules> All { get; } = new Dictionary<WorldEvent, WorldEventRules>
        {
            [WorldEvent.Nightmare] = new WorldEventRules
            {
                Chance = 0.1,
                MinPlayerLevel = 10,
                SpawnRateFactor = 2f,
                EnemyDrop = new MobDrop { Item = "Nightmare Essence", ItemId = (int)Items.NightmareEssence, Chance = 0.1 },
                Title = "A nightmare begins",
                Subtitle = "Something cackles in the dark. It will not end before dawn",
                EndMessage = "The nightmare is over"
            }
        };
    }
}
