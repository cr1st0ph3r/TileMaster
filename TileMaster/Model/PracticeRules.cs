using System;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>
    /// How the player gets better at the secondary skills, like fishing: by doing them. Each has a level of its own, whose points
    /// can only be spent in its tree, so they never compete with those for fighting.
    /// </summary>
    public static class PracticeRules
    {
        /// <summary>Gives as many points as a tree takes, so all of it can be learned.</summary>
        public const int MaxLevel = 12;

        /// <summary>How much more each level takes than the one before.</summary>
        private const int ExperiencePerLevel = 40;

        /// <summary>Whether a tree is learned by practice, and not with the points of the level of the player.</summary>
        public static bool IsSecondary(SkillTree tree) => tree >= SkillTree.Fishing;

        /// <summary>The secondary skill that making something at a station teaches, or null for none.</summary>
        /// <param name="station">Name of its item, or null for what is made by hand.</param>
        public static SkillTree? GetTree(string station) => station switch
        {
            "Alchemy Table" => SkillTree.Alchemy,
            "Anvil" => SkillTree.Blacksmithing,
            "Jewelcrafting Station" => SkillTree.Jewelcrafting,
            "Campfire" => SkillTree.Cooking,
            _ => null
        };

        /// <summary>What the player has to do to get better at a secondary skill.</summary>
        public static string GetPractice(SkillTree tree) => tree switch
        {
            SkillTree.Fishing => "Learned by catching fish and other things",
            SkillTree.Alchemy => "Learned by brewing potions at the alchemy table",
            SkillTree.Blacksmithing => "Learned by making things at the anvil",
            SkillTree.Jewelcrafting => "Learned by cutting gemstones and making rings",
            SkillTree.Cooking => "Learned by cooking meals at a campfire",
            _ => throw new ArgumentOutOfRangeException(nameof(tree))
        };

        /// <summary>What it takes to get from a level to the next one.</summary>
        public static int GetExperienceToNext(int level) => ExperiencePerLevel * level;

        /// <summary>All that it takes to get to a level from the first one.</summary>
        public static int GetTotalExperience(int level) => ExperiencePerLevel * level * (level - 1) / 2;

        /// <summary>The level that some experience is enough for, from 1 to <see cref="MaxLevel"/>.</summary>
        public static int GetLevel(int totalExperience)
        {
            int level = 1;
            while (level < MaxLevel && totalExperience >= GetTotalExperience(level + 1)) level++;
            return level;
        }

        /// <summary>The experience without what is over that of the last level.</summary>
        public static int Clamp(int totalExperience) => Math.Clamp(totalExperience, 0, GetTotalExperience(MaxLevel));
    }
}
