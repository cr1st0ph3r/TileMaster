using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>
    /// What something does for the player while it is active. Items, item sets and status effects all are one, so each kind of
    /// bonus works in any of them. To add a kind, add its property here and to <see cref="Combine"/>, describe it in
    /// <see cref="UI.BonusDetails"/>, and use it where it matters, from <see cref="Player.ActiveBonuses"/>.
    /// </summary>
    public class Bonuses
    {
        /// <summary>How much less each hit hurts the player.</summary>
        public int Defense { get; init; }

        /// <summary>Multiplies the whole defense of the player, wherever it comes from, see <see cref="Player.Defense"/>.</summary>
        public float DefenseFactor { get; init; } = 1f;

        /// <summary>What each mob that hits the player gets back, before its own defense is taken from it.</summary>
        public int AttackerDamage { get; init; }

        /// <summary>How much more damage the attacks of the player do, to any mob.</summary>
        public int Damage { get; init; }

        /// <summary>How much more damage the attacks of the player do to the mobs of some families, or null.</summary>
        public Dictionary<MobFamily, int> BonusDamage { get; init; }

        /// <summary>How much less the attacks of the mobs of some families hurt the player, on top of <see cref="Defense"/>, or null.</summary>
        public Dictionary<MobFamily, int> FamilyDefense { get; init; }

        /// <summary>How much more damage swords and the like do, on top of <see cref="Damage"/>.</summary>
        public int MeleeDamage { get; init; }

        /// <summary>Multiplies the whole damage of swords and the like.</summary>
        public float MeleeDamageFactor { get; init; } = 1f;

        /// <summary>How much more damage bows and the like do, on top of <see cref="Damage"/>.</summary>
        public int RangedDamage { get; init; }

        /// <summary>Multiplies the whole damage of bows and the like.</summary>
        public float RangedDamageFactor { get; init; } = 1f;

        /// <summary>How much more damage spells do, on top of <see cref="Damage"/>.</summary>
        public int MagicDamage { get; init; }

        /// <summary>Multiplies the whole damage of spells.</summary>
        public float MagicDamageFactor { get; init; } = 1f;

        /// <summary>How likely each hit of a weapon is to set the mob on fire for <see cref="BurnSeconds"/>, from 0 to 1.</summary>
        public float BurnChance { get; init; }

        /// <summary>How long <see cref="BurnChance"/> makes mobs burn.</summary>
        public const float BurnSeconds = 3f;

        /// <summary>How much mana comes back for each enemy that a hit of a weapon defeats.</summary>
        public int ManaPerKill { get; init; }

        /// <summary>How likely a shot is to not use up its ammunition, from 0 to 1.</summary>
        public float AmmoSaving { get; init; }

        /// <summary>How much more mana the player can have, see <see cref="Player.MaxMana"/>.</summary>
        public int Mana { get; init; }

        /// <summary>How much more mana comes back each second, see <see cref="Player.ManaRegenerationRate"/>.</summary>
        public int ManaRegeneration { get; init; }

        /// <summary>How much more health the player can have, see <see cref="Player.MaxHealth"/>.</summary>
        public int Health { get; init; }

        /// <summary>How much more health comes back each second, see <see cref="Player.RegenerationRate"/>.</summary>
        public int Regeneration { get; init; }

        /// <summary>How many more tiles the player walks each second, before <see cref="SpeedFactor"/>.</summary>
        public int Speed { get; init; }

        /// <summary>Multiplies how fast the player walks.</summary>
        public float SpeedFactor { get; init; } = 1f;

        /// <summary>Multiplies how high the player jumps.</summary>
        public float JumpHeightFactor { get; init; } = 1f;

        /// <summary>How many more times the player can jump before landing.</summary>
        public int AirJumps { get; init; }

        /// <summary>Whether lava does nothing to the player.</summary>
        public bool StopsLava { get; init; }

        /// <summary>How many tiles around the player the ores glow, see <see cref="OreGlow"/>. 0 for not at all.</summary>
        public int OreGlowRadius { get; init; }

        /// <summary>Whether enemies give off light, see <see cref="Mob.EnemyGlow"/>. Critters are not affected.</summary>
        public bool RevealsEnemies { get; init; }

        /// <summary>Multiplies how often enemies appear around the player. Critters are not affected.</summary>
        public float SpawnRateFactor { get; init; } = 1f;

        /// <summary>What is added to the <see cref="Item.BaitPower"/> of the bait, up to 100 together.</summary>
        public int FishingPower { get; init; }

        /// <summary>How likely what bites is to leave the bait, from 0 to 1.</summary>
        public float BaitSaving { get; init; }

        /// <summary>How likely a caught fish is to come with another of its kind, from 0 to 1.</summary>
        public float DoubleCatchChance { get; init; }

        /// <summary>How much longer the effects of potions last, as a part of their time. Not those of meals.</summary>
        public float PotionDuration { get; init; }

        /// <summary>How much more health and mana potions give at once, as a part of what they give.</summary>
        public float PotionStrength { get; init; }

        /// <summary>How likely brewing is to give another potion for free, from 0 to 1.</summary>
        public float DoubleBrewChance { get; init; }

        /// <summary>How likely each ingot is to be left over when something is made at the anvil, from 0 to 1.</summary>
        public float IngotSaving { get; init; }

        /// <summary>How much faster pickaxes, hammers and shears work, as a part of their speed.</summary>
        public float ToolSpeed { get; init; }

        /// <summary>How likely gear made at the anvil is to come out with an enchantment, from 0 to 1.</summary>
        public float MasterworkChance { get; init; }

        /// <summary>How likely each quartz, of any color, is to be left over at the jewelcrafting station, from 0 to 1.</summary>
        public float QuartzSaving { get; init; }

        /// <summary>How likely cutting a gemstone is to give another one for free, from 0 to 1.</summary>
        public float DoubleCutChance { get; init; }

        /// <summary>How likely a ring made at the jewelcrafting station is to come out with an enchantment, from 0 to 1.</summary>
        public float EnchantedRingChance { get; init; }

        /// <summary>How much longer the effects of meals last, as a part of their time. Not those of potions.</summary>
        public float MealDuration { get; init; }

        /// <summary>How likely each fish is to be left over at the campfire, from 0 to 1.</summary>
        public float FishSaving { get; init; }

        /// <summary>How likely cooking is to give another meal for free, from 0 to 1.</summary>
        public float DoubleMealChance { get; init; }

        /// <summary>What is added to the damage of an attack to this mob, see <see cref="Damage"/> and <see cref="BonusDamage"/>.</summary>
        public int GetBonusDamage(Mob mob) =>
            Damage + (mob.Family is MobFamily family && BonusDamage != null ? BonusDamage.GetValueOrDefault(family) : 0);

        /// <summary>What is taken from the damage of the attacks of this mob, see <see cref="FamilyDefense"/>.</summary>
        public int GetDefense(Mob mob) => mob.Family is MobFamily family && FamilyDefense != null ? FamilyDefense.GetValueOrDefault(family) : 0;

        private static Dictionary<MobFamily, int> Add(IEnumerable<Dictionary<MobFamily, int>> bonuses) => bonuses.Where(bonus => bonus != null).SelectMany(bonus => bonus)
            .GroupBy(bonus => bonus.Key, bonus => bonus.Value).ToDictionary(family => family.Key, family => family.Sum());

        /// <summary>What an attack of the player does to this mob, before its defense is taken from it.</summary>
        /// <param name="weaponDamage">The damage of the weapon, with that of its ammunition.</param>
        public int GetDamage(int weaponDamage, CombatStyle style, Mob mob)
        {
            var (added, factor) = style switch
            {
                CombatStyle.Melee => (MeleeDamage, MeleeDamageFactor),
                CombatStyle.Ranged => (RangedDamage, RangedDamageFactor),
                _ => (MagicDamage, MagicDamageFactor)
            };
            return (int)MathF.Round((weaponDamage + added + GetBonusDamage(mob)) * factor, MidpointRounding.AwayFromZero);
        }

        /// <summary>What several do together. Amounts add up, factors multiply, and only the longest reach counts.</summary>
        public static Bonuses Combine(IEnumerable<Bonuses> sources)
        {
            var all = sources.ToList();
            return new Bonuses
            {
                Defense = all.Sum(b => b.Defense),
                DefenseFactor = all.Aggregate(1f, (factor, b) => factor * b.DefenseFactor),
                AttackerDamage = all.Sum(b => b.AttackerDamage),
                Damage = all.Sum(b => b.Damage),
                BonusDamage = Add(all.Select(b => b.BonusDamage)),
                FamilyDefense = Add(all.Select(b => b.FamilyDefense)),
                MeleeDamage = all.Sum(b => b.MeleeDamage),
                MeleeDamageFactor = all.Aggregate(1f, (factor, b) => factor * b.MeleeDamageFactor),
                RangedDamage = all.Sum(b => b.RangedDamage),
                RangedDamageFactor = all.Aggregate(1f, (factor, b) => factor * b.RangedDamageFactor),
                MagicDamage = all.Sum(b => b.MagicDamage),
                MagicDamageFactor = all.Aggregate(1f, (factor, b) => factor * b.MagicDamageFactor),
                BurnChance = all.Sum(b => b.BurnChance),
                ManaPerKill = all.Sum(b => b.ManaPerKill),
                AmmoSaving = all.Sum(b => b.AmmoSaving),
                Mana = all.Sum(b => b.Mana),
                ManaRegeneration = all.Sum(b => b.ManaRegeneration),
                Health = all.Sum(b => b.Health),
                Regeneration = all.Sum(b => b.Regeneration),
                Speed = all.Sum(b => b.Speed),
                SpeedFactor = all.Aggregate(1f, (factor, b) => factor * b.SpeedFactor),
                JumpHeightFactor = all.Aggregate(1f, (factor, b) => factor * b.JumpHeightFactor),
                AirJumps = all.Sum(b => b.AirJumps),
                StopsLava = all.Any(b => b.StopsLava),
                OreGlowRadius = all.Select(b => b.OreGlowRadius).DefaultIfEmpty().Max(),
                RevealsEnemies = all.Any(b => b.RevealsEnemies),
                SpawnRateFactor = all.Aggregate(1f, (factor, b) => factor * b.SpawnRateFactor),
                FishingPower = all.Sum(b => b.FishingPower),
                BaitSaving = all.Sum(b => b.BaitSaving),
                DoubleCatchChance = all.Sum(b => b.DoubleCatchChance),
                PotionDuration = all.Sum(b => b.PotionDuration),
                PotionStrength = all.Sum(b => b.PotionStrength),
                DoubleBrewChance = all.Sum(b => b.DoubleBrewChance),
                IngotSaving = all.Sum(b => b.IngotSaving),
                ToolSpeed = all.Sum(b => b.ToolSpeed),
                MasterworkChance = all.Sum(b => b.MasterworkChance),
                QuartzSaving = all.Sum(b => b.QuartzSaving),
                DoubleCutChance = all.Sum(b => b.DoubleCutChance),
                EnchantedRingChance = all.Sum(b => b.EnchantedRingChance),
                MealDuration = all.Sum(b => b.MealDuration),
                FishSaving = all.Sum(b => b.FishSaving),
                DoubleMealChance = all.Sum(b => b.DoubleMealChance)
            };
        }

        /// <summary>The names of the kinds of bonus it gives. Slow, for checking the data when the game starts.</summary>
        public IReadOnlyList<string> GetKinds()
        {
            var none = new Bonuses();
            return typeof(Bonuses).GetProperties().Where(p => !Equals(p.GetValue(this), p.GetValue(none))).Select(p => p.Name).ToList();
        }
    }
}
