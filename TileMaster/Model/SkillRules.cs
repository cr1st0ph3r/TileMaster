using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What a skill does. Its bonuses are those of one point, and each point spent on it gives them again.</summary>
    /// <param name="name">What the player sees.</param>
    /// <param name="style">The tree it is in.</param>
    /// <param name="icon">Name of the file of its icon, see <see cref="UI.ItemIcons"/>.</param>
    public sealed class SkillRules(string name, CombatStyle style, string icon) : Bonuses
    {
        /// <summary>The level from which points can be spent. Those of the levels before it are kept until then.</summary>
        public const int UnlockLevel = 3;

        public string Name { get; } = name;

        public CombatStyle Style { get; } = style;

        public string Icon { get; } = icon;

        /// <summary>The most points that can be spent on it.</summary>
        public int MaxPoints { get; private init; }

        /// <summary>The points that must have been spent in its tree before it can be learned.</summary>
        public int RequiredPoints { get; private init; }

        // In each tree from the top down, as they are shown
        private static readonly Dictionary<Skill, SkillRules> Rules = new Dictionary<Skill, SkillRules>
        {
            [Skill.SharpEdge] = new SkillRules("Sharp Edge", CombatStyle.Melee, "UIWoodenSword") { MaxPoints = 5, MeleeDamage = 1 },
            [Skill.ThickSkin] = new SkillRules("Thick Skin", CombatStyle.Melee, "UIIronChestplate") { MaxPoints = 3, RequiredPoints = 3, Defense = 1 },
            [Skill.BattleFury] = new SkillRules("Battle Fury", CombatStyle.Melee, "UISteelSword") { MaxPoints = 3, RequiredPoints = 6, MeleeDamageFactor = 1.1f },

            [Skill.SteadyAim] = new SkillRules("Steady Aim", CombatStyle.Ranged, "UIWoodenBow") { MaxPoints = 5, RangedDamage = 1 },
            [Skill.Thrift] = new SkillRules("Thrift", CombatStyle.Ranged, "UIWoodenArrow") { MaxPoints = 3, RequiredPoints = 3, AmmoSaving = 0.1f },
            [Skill.Deadeye] = new SkillRules("Deadeye", CombatStyle.Ranged, "UIFireArrow") { MaxPoints = 3, RequiredPoints = 6, RangedDamageFactor = 1.1f },

            [Skill.ArcanePower] = new SkillRules("Arcane Power", CombatStyle.Magic, "UIArcaneTome") { MaxPoints = 5, MagicDamage = 1 },
            [Skill.Meditation] = new SkillRules("Meditation", CombatStyle.Magic, "UIManaPotion") { MaxPoints = 3, RequiredPoints = 3, Mana = 20, ManaRegeneration = 1 },
            [Skill.SpellMastery] = new SkillRules("Spell Mastery", CombatStyle.Magic, "UIFireTome") { MaxPoints = 3, RequiredPoints = 6, MagicDamageFactor = 1.1f }
        };

        public static SkillRules For(Skill skill) => Rules[skill];

        /// <summary>The skills of a tree, from the top down.</summary>
        public static IEnumerable<Skill> GetTree(CombatStyle style) => Rules.Where(rule => rule.Value.Style == style).Select(rule => rule.Key);

        /// <summary>The points that a level has given so far: one for each level after the first.</summary>
        public static int GetPoints(int level) => level - 1;
    }
}
