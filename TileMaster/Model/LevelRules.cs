using System;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What levels do to the player and the mobs, and how they are gained. All the numbers of the levels are here.</summary>
    public static class LevelRules
    {
        /// <summary>The last level of the player. Mobs can go beyond it on hard.</summary>
        public const int MaxLevel = 30;

        /// <summary>Health the player gains with each level. Less than the mobs gain, so better gear is what keeps the player ahead.</summary>
        public const int PlayerHealthPerLevel = 3;

        /// <summary>What each level after the first adds to a mob, as a part of its values in Mobs.json. Not to its defense, which would make weak weapons useless.</summary>
        public const float MobHealthPerLevel = 0.08f;
        public const float MobAttackPerLevel = 0.05f;

        /// <summary>How far from the level of the player mobs can be, before the limits of the layer.</summary>
        public const int MobLevelSpread = 1;

        /// <summary>Mobs up to this many levels below the player still give all their experience.</summary>
        private const int FullExperienceGap = 2;
        /// <summary>The part that is lost for each level further below, and what is always left.</summary>
        private const float ExperienceLossPerLevel = 0.2f;
        private const float MinExperienceFactor = 0.1f;

        /// <summary>The experience it takes to go from a level to the next.</summary>
        public static int GetExperienceToNext(int level) => 100 * level;

        /// <summary>The levels that mobs can have in a layer, without what the difficulty adds. The deeper, the more dangerous, whatever the level of the player.</summary>
        public static (int Min, int Max) GetMobLevels(Layer layer) => layer switch
        {
            Layer.Sky or Layer.Surface => (1, 8),
            Layer.Caverns => (5, 15),
            _ => (10, MaxLevel),
        };

        /// <summary>The level of a new enemy: close to that of the player, within the limits of the layer, and then what the difficulty adds.</summary>
        public static int PickMobLevel(int playerLevel, Layer layer, DifficultyRules difficulty, Random random)
        {
            var (min, max) = GetMobLevels(layer);
            int level = Math.Clamp(playerLevel + random.Next(-MobLevelSpread, MobLevelSpread + 1), min, max);
            return level + random.Next(difficulty.MinExtraLevels, difficulty.MaxExtraLevels + 1);
        }

        public static int GetMobHealth(int health, int level) => Scale(health, MobHealthPerLevel, level);

        public static int GetMobAttack(int attackPower, int level) => Scale(attackPower, MobAttackPerLevel, level);

        private static int Scale(int value, float perLevel, int level) => (int)MathF.Round(value * (1f + perLevel * (level - 1)), MidpointRounding.AwayFromZero);

        /// <summary>What defeating a mob gives: its health and attack together, and less if it is far below the player. Critters give nothing.</summary>
        public static int GetExperience(Mob mob, int playerLevel)
        {
            if (mob.MobType != MobType.Enemy) return 0;

            int gap = playerLevel - mob.Level - FullExperienceGap;
            float factor = Math.Clamp(1f - ExperienceLossPerLevel * gap, MinExperienceFactor, 1f);
            return Math.Max(1, (int)MathF.Round((mob.MaxHealth + mob.AttackPower) * factor));
        }

        /// <summary>The level to start with in saves made before there were levels, by how far the player had come.</summary>
        public static int GuessLevel(Age age) => age switch
        {
            Age.Copper => 1,
            Age.Bronze => 5,
            _ => 10,
        };
    }
}
