using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What a skill does. Its bonuses are those of one point, and each point spent on it gives them again.</summary>
    /// <param name="name">What the player sees.</param>
    /// <param name="tree">The tree it is in.</param>
    /// <param name="icon">Name of the file of its icon, see <see cref="UI.ItemIcons"/>.</param>
    public sealed class SkillRules(string name, SkillTree tree, string icon) : Bonuses
    {
        /// <summary>The level from which points can be spent on the main skills. Those of the levels before it are kept until then.</summary>
        public const int UnlockLevel = 3;

        public string Name { get; } = name;

        public SkillTree Tree { get; } = tree;

        public string Icon { get; } = icon;

        /// <summary>The most points that can be spent on it.</summary>
        public int MaxPoints { get; private init; }

        /// <summary>The points that must have been spent in its tree before it can be learned.</summary>
        public int RequiredPoints { get; private init; }

        // In each tree from the top down, as they are shown
        private static readonly Dictionary<Skill, SkillRules> Rules = new Dictionary<Skill, SkillRules>
        {
            [Skill.SharpEdge] = new SkillRules("Sharp Edge", SkillTree.Melee, "UIWoodenSword") { MaxPoints = 5, MeleeDamage = 1 },
            [Skill.ThickSkin] = new SkillRules("Thick Skin", SkillTree.Melee, "UIIronChestplate") { MaxPoints = 3, RequiredPoints = 3, Defense = 1 },
            [Skill.BattleFury] = new SkillRules("Battle Fury", SkillTree.Melee, "UISteelSword") { MaxPoints = 3, RequiredPoints = 6, MeleeDamageFactor = 1.1f },

            [Skill.SteadyAim] = new SkillRules("Steady Aim", SkillTree.Ranged, "UIWoodenBow") { MaxPoints = 5, RangedDamage = 1 },
            [Skill.Thrift] = new SkillRules("Thrift", SkillTree.Ranged, "UIWoodenArrow") { MaxPoints = 3, RequiredPoints = 3, AmmoSaving = 0.1f },
            [Skill.Deadeye] = new SkillRules("Deadeye", SkillTree.Ranged, "UIFireArrow") { MaxPoints = 3, RequiredPoints = 6, RangedDamageFactor = 1.1f },

            [Skill.ArcanePower] = new SkillRules("Arcane Power", SkillTree.Magic, "UIArcaneTome") { MaxPoints = 5, MagicDamage = 1 },
            [Skill.Meditation] = new SkillRules("Meditation", SkillTree.Magic, "UIManaPotion") { MaxPoints = 3, RequiredPoints = 3, Mana = 20, ManaRegeneration = 1 },
            [Skill.SpellMastery] = new SkillRules("Spell Mastery", SkillTree.Magic, "UIFireTome") { MaxPoints = 3, RequiredPoints = 6, MagicDamageFactor = 1.1f },

            [Skill.TemptingLure] = new SkillRules("Tempting Lure", SkillTree.Fishing, "UIFishingRod") { MaxPoints = 5, FishingPower = 5 },
            [Skill.LightNibble] = new SkillRules("Light Nibble", SkillTree.Fishing, "UIWorm") { MaxPoints = 3, RequiredPoints = 3, BaitSaving = 0.15f },
            [Skill.DoubleCatch] = new SkillRules("Double Catch", SkillTree.Fishing, "UIGoldenCarp") { MaxPoints = 3, RequiredPoints = 6, DoubleCatchChance = 0.1f }
        };

        public static SkillRules For(Skill skill) => Rules[skill];

        /// <summary>The skills of a tree, from the top down.</summary>
        public static IEnumerable<Skill> GetTree(SkillTree tree) => Rules.Where(rule => rule.Value.Tree == tree).Select(rule => rule.Key);

        /// <summary>The points that a level has given so far: one for each level after the first.</summary>
        public static int GetPoints(int level) => level - 1;
    }
}
