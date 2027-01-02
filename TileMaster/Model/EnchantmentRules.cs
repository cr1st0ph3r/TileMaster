using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What an enchantment does. Its bonuses are active while the gear that has it is worn or, for weapons, while it is in the hand.</summary>
    /// <param name="name">What the player sees.</param>
    /// <param name="slot">Where the gear that can have it is worn, or null for weapons.</param>
    public sealed class EnchantmentRules(string name, EquipmentType? slot) : Bonuses
    {
        public string Name { get; } = name;

        public EquipmentType? Slot { get; } = slot;

        /// <summary>The skill it gives one more point of, or null. The point is not one of those of the player: the skill doesn't have to be learned, and it can go over its most points.</summary>
        public Skill? Skill { get; private init; }

        private static readonly Dictionary<Enchantment, EnchantmentRules> Rules = new Dictionary<Enchantment, EnchantmentRules>
        {
            [Enchantment.Ward] = new EnchantmentRules("Ward", EquipmentType.Chest) { Defense = 2 },
            [Enchantment.Thorns] = new EnchantmentRules("Thorns", EquipmentType.Chest) { AttackerDamage = 3 },
            [Enchantment.Swiftness] = new EnchantmentRules("Swiftness", EquipmentType.Feet) { SpeedFactor = 1.1f },
            [Enchantment.Leaping] = new EnchantmentRules("Leaping", EquipmentType.Feet) { JumpHeightFactor = 1.25f },
            [Enchantment.Cloudstep] = new EnchantmentRules("Cloudstep", EquipmentType.Feet) { AirJumps = 1 },
            [Enchantment.Thrift] = new EnchantmentRules("Thrift", EquipmentType.Hands) { Skill = Entity.Enums.Skill.Thrift },
            [Enchantment.Meditation] = new EnchantmentRules("Meditation", EquipmentType.Hands) { Skill = Entity.Enums.Skill.Meditation },
            [Enchantment.Embers] = new EnchantmentRules("Embers", null) { BurnChance = 0.3f },
            [Enchantment.Siphon] = new EnchantmentRules("Siphon", null) { ManaPerKill = 10 },
            // Three rings can be worn, also with the same one
            [Enchantment.Wrath] = new EnchantmentRules("Wrath", EquipmentType.Accessory) { Damage = 2 },
            [Enchantment.Vitality] = new EnchantmentRules("Vitality", EquipmentType.Accessory) { Health = 20 },
            [Enchantment.Prospecting] = new EnchantmentRules("Prospecting", EquipmentType.Accessory) { OreGlowRadius = 10 }
        };

        public static EnchantmentRules For(Enchantment enchantment) => Rules[enchantment];

        /// <summary>Whether an item can have it.</summary>
        public bool Fits(Item item) => Slot == null ? item.IsWeapon && item.EquipmentType == null : item.EquipmentType == Slot;

        /// <summary>The enchantments that an item can have.</summary>
        public static IReadOnlyList<Enchantment> GetFitting(Item item) => Rules.Where(rule => rule.Value.Fits(item)).Select(rule => rule.Key).ToList();

        /// <summary>Whether there is any enchantment for an item.</summary>
        public static bool CanEnchant(Item item) => Rules.Values.Any(rules => rules.Fits(item));
    }
}
