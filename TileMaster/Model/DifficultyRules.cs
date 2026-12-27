using System;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>
    /// What a difficulty does to the mobs. Everything multiplies the values in Mobs.json, which are those of <see cref="Difficulty.Normal"/>.
    /// </summary>
    public class DifficultyRules
    {
        /// <summary>For <see cref="MobSpawnRule.Chance"/>.</summary>
        public float SpawnChance { get; private init; } = 1f;

        /// <summary>For how many enemies can be alive at once. Without it the spawn chance would only change how fast that limit is reached.</summary>
        public float EnemyLimit { get; private init; } = 1f;

        /// <summary>For <see cref="ReferenceMob.AttackPower"/>. With 0 the mobs don't hit at all.</summary>
        public float Damage { get; private init; } = 1f;

        /// <summary>For <see cref="MobDrop.Chance"/>.</summary>
        public double LootChance { get; private init; } = 1;

        /// <summary>Whether mobs with <see cref="ReferenceMob.DoorDamage"/> break the closed doors in their way.</summary>
        public bool BreaksDoors { get; private init; }

        /// <summary>How many levels enemies are above those of <see cref="LevelRules.PickMobLevel"/>, at least and at most.</summary>
        public int MinExtraLevels { get; private init; }
        public int MaxExtraLevels { get; private init; }

        // Mobs still appear, because torches need the gel that only slimes leave
        private static readonly DifficultyRules Peaceful = new DifficultyRules { SpawnChance = 0.5f, EnemyLimit = 0.4f, Damage = 0f, LootChance = 0.5 };
        private static readonly DifficultyRules Easy = new DifficultyRules { SpawnChance = 0.75f, EnemyLimit = 0.8f, Damage = 0.5f, LootChance = 0.75 };
        private static readonly DifficultyRules Normal = new DifficultyRules();
        private static readonly DifficultyRules Hard = new DifficultyRules { SpawnChance = 1.5f, EnemyLimit = 1.6f, Damage = 1.5f, LootChance = 1.5, BreaksDoors = true, MinExtraLevels = 1, MaxExtraLevels = 3 };

        public static DifficultyRules Of(Difficulty difficulty) => difficulty switch
        {
            Difficulty.Peaceful => Peaceful,
            Difficulty.Easy => Easy,
            Difficulty.Hard => Hard,
            _ => Normal,
        };

        public int GetEnemyLimit(int normal) => Math.Max(1, (int)MathF.Round(normal * EnemyLimit));

        /// <returns>At least 1, unless the mob or the difficulty is harmless.</returns>
        public int GetDamage(int attackPower) =>
            attackPower <= 0 || Damage <= 0 ? 0 : Math.Max(1, (int)MathF.Round(attackPower * Damage, MidpointRounding.AwayFromZero));

        /// <returns>
        /// The chance of a drop. What is above 1 is the chance to leave it a second time. Drops that are certain never become uncertain.
        /// </returns>
        public double GetLootChance(double normal) => normal >= 1 ? Math.Max(1, normal * LootChance) : normal * LootChance;
    }
}
