using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>When and where a mob appears on its own. See <see cref="Manager.MobManager"/>.</summary>
    public class MobSpawnRule
    {
        /// <summary>Chance to try to spawn one, each second.</summary>
        public float Chance { get; set; }

        /// <summary>
        /// The brightest spot where it can appear, from 0 to 1. The surface is about 0.48 at night, and 0.5 while
        /// it rains during the day, so 0.5 allows the surface at both and dark caves at any time, but not places lit by torches.
        /// </summary>
        public float MaxLight { get; set; } = 1f;

        /// <summary>The only layer where it can appear, or null for all of them.</summary>
        public Layer? Layer { get; set; }

        /// <summary>The highest layer where it can appear, or null for all of them. It also appears in those below.</summary>
        public Layer? TopLayer { get; set; }

        /// <summary>The only biome where it can appear, or null for anywhere. The fungal one, the geodes and the underworld are only in the caves, the void is in both, and the others only on the surface layer.
        /// Mobs without one don't appear in the void, nor in the underworld.</summary>
        public Biome? Biome { get; set; }

        /// <summary>The level the player needs before it appears on its own, or 0 for any. Those that a boss or a command calls come anyway.</summary>
        public int MinPlayerLevel { get; set; }

        /// <summary>Whether it only appears while it rains where the player is, with or without fog. Snow doesn't count.</summary>
        public bool NeedsRain { get; set; }

        /// <summary>The only part of the day in which it appears, or null for any. Critters are gone once it ends, as soon as they are off the screen. For enemies see <see cref="ReferenceMob.RetreatsAtDusk"/>.</summary>
        public SpawnTime? Time { get; set; }

        /// <summary>The only event of the world during which it appears, or null for any time. Those that should go when it ends need <see cref="ReferenceMob.RetreatsAtDawn"/>.</summary>
        public WorldEvent? Event { get; set; }

        /// <summary>
        /// Whether <see cref="Biome"/> is about the place where the player is, instead of the one where the mob appears. For biomes
        /// that are hardly bigger than the screen.
        /// </summary>
        public bool UsesPlayerBiome { get; set; }

        /// <summary>
        /// It doesn't appear while this many enemies are alive, of any kind. Below <see cref="Manager.MobManager.MaxEnemies"/>,
        /// it leaves room for the others. Critters don't use it, see <see cref="Manager.MobManager.MaxCritters"/>.
        /// </summary>
        public int MaxEnemies { get; set; } = Manager.MobManager.MaxEnemies;

        /// <summary>It doesn't appear while this many of the same kind are alive, or 0 for no limit of its own. The same on every difficulty.</summary>
        public int MaxOfKind { get; set; }

        /// <summary>
        /// How many of them, from 0 to 1, appear hanging from a ceiling or a branch. Only for mobs that fly, and for those that hang on a thread. While they hang
        /// they have a limit of their own, see <see cref="Manager.MobManager.MaxRoosting"/>.
        /// </summary>
        public float RoostChance { get; set; }
    }
}
