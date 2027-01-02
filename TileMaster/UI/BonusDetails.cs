using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>What the player is told about <see cref="Bonuses"/>, wherever they come from.</summary>
    public static class BonusDetails
    {
        /// <summary>One phrase for each kind of bonus, e.g. "+5 damage against slimes". The amount of defense is left out, because each place shows it its own way.</summary>
        public static IEnumerable<string> Describe(Bonuses bonuses)
        {
            if (bonuses.Damage != 0) yield return $"{bonuses.Damage:+0;-0} damage";
            if (bonuses.MeleeDamage != 0) yield return $"{bonuses.MeleeDamage:+0;-0} melee damage";
            if (GetChange(bonuses.MeleeDamageFactor) is int melee and not 0) yield return $"{melee:+0;-0}% melee damage";
            if (bonuses.RangedDamage != 0) yield return $"{bonuses.RangedDamage:+0;-0} ranged damage";
            if (GetChange(bonuses.RangedDamageFactor) is int ranged and not 0) yield return $"{ranged:+0;-0}% ranged damage";
            if (bonuses.MagicDamage != 0) yield return $"{bonuses.MagicDamage:+0;-0} magic damage";
            if (GetChange(bonuses.MagicDamageFactor) is int magic and not 0) yield return $"{magic:+0;-0}% magic damage";
            if (bonuses.BonusDamage != null)
            {
                foreach (var (family, damage) in bonuses.BonusDamage) yield return $"{damage:+0;-0} damage against {family.ToString().ToLowerInvariant()}s";
            }
            if (bonuses.FamilyDefense != null)
            {
                foreach (var (family, less) in bonuses.FamilyDefense) yield return $"{-less:+0;-0} damage from {family.ToString().ToLowerInvariant()}s";
            }
            if (bonuses.BurnChance > 0) yield return $"{MathF.Round(bonuses.BurnChance * 100f)}% chance to set enemies on fire for {Bonuses.BurnSeconds} s";
            if (bonuses.ManaPerKill != 0) yield return $"{bonuses.ManaPerKill:+0;-0} mana for each defeated enemy";
            if (bonuses.AttackerDamage > 0) yield return $"attackers take {bonuses.AttackerDamage} damage";
            if (GetChange(bonuses.DefenseFactor) is int defense and not 0) yield return $"{defense:+0;-0}% defense";
            if (bonuses.Health != 0) yield return $"{bonuses.Health:+0;-0} maximum health";
            if (bonuses.Regeneration != 0) yield return $"{bonuses.Regeneration:+0;-0} health per second";
            if (bonuses.Mana != 0) yield return $"{bonuses.Mana:+0;-0} mana";
            if (bonuses.ManaRegeneration != 0) yield return $"{bonuses.ManaRegeneration:+0;-0} mana per second";
            if (bonuses.AmmoSaving > 0) yield return $"{MathF.Round(bonuses.AmmoSaving * 100f)}% chance to save ammunition";
            if (bonuses.Speed != 0) yield return $"{bonuses.Speed:+0;-0} walking speed";
            if (GetChange(bonuses.SpeedFactor) is int speed and not 0) yield return $"{speed:+0;-0}% walking speed";
            if (GetChange(bonuses.JumpHeightFactor) is int jump and not 0) yield return $"{jump:+0;-0}% jump height";
            if (bonuses.AirJumps > 0) yield return bonuses.AirJumps == 1 ? "one more jump in the air" : $"{bonuses.AirJumps} more jumps in the air";
            if (bonuses.StopsLava) yield return "immune to lava";
            if (bonuses.OreGlowRadius > 0) yield return $"ores glow up to {bonuses.OreGlowRadius} tiles away";
            if (bonuses.RevealsEnemies) yield return "enemies glow";
            if (GetChange(bonuses.SpawnRateFactor) is int spawnRate and not 0) yield return $"{spawnRate:+0;-0}% enemy spawn rate";
            if (bonuses.FishingPower != 0) yield return $"{bonuses.FishingPower:+0;-0} bait power";
            if (bonuses.BaitSaving > 0) yield return $"{MathF.Round(bonuses.BaitSaving * 100f)}% chance to keep the bait";
            if (bonuses.DoubleCatchChance > 0) yield return $"{MathF.Round(bonuses.DoubleCatchChance * 100f)}% chance to catch two fish";
            if (bonuses.PotionDuration != 0) yield return $"potions last {MathF.Round(bonuses.PotionDuration * 100f)}% longer";
            if (bonuses.PotionStrength != 0) yield return $"potions restore {MathF.Round(bonuses.PotionStrength * 100f)}% more";
            if (bonuses.DoubleBrewChance > 0) yield return $"{MathF.Round(bonuses.DoubleBrewChance * 100f)}% chance to brew two potions";
            if (bonuses.IngotSaving > 0) yield return $"{MathF.Round(bonuses.IngotSaving * 100f)}% chance to save each ingot";
            if (bonuses.ToolSpeed != 0) yield return $"tools work {MathF.Round(bonuses.ToolSpeed * 100f)}% faster";
            if (bonuses.MasterworkChance > 0) yield return $"{MathF.Round(bonuses.MasterworkChance * 100f)}% chance of enchanted gear";
            if (bonuses.QuartzSaving > 0) yield return $"{MathF.Round(bonuses.QuartzSaving * 100f)}% chance to save each quartz";
            if (bonuses.DoubleCutChance > 0) yield return $"{MathF.Round(bonuses.DoubleCutChance * 100f)}% chance to cut two gemstones";
            if (bonuses.EnchantedRingChance > 0) yield return $"{MathF.Round(bonuses.EnchantedRingChance * 100f)}% chance of enchanted rings";
            if (bonuses.MealDuration != 0) yield return $"meals last {MathF.Round(bonuses.MealDuration * 100f)}% longer";
            if (bonuses.FishSaving > 0) yield return $"{MathF.Round(bonuses.FishSaving * 100f)}% chance to save each cooked fish";
            if (bonuses.DoubleMealChance > 0) yield return $"{MathF.Round(bonuses.DoubleMealChance * 100f)}% chance to cook two meals";
        }

        /// <summary>The name of an enchantment and what it does, e.g. "Ward: +2 defense".</summary>
        public static string Describe(Enchantment enchantment)
        {
            var rules = EnchantmentRules.For(enchantment);
            var phrases = new List<string>();
            if (rules.Defense != 0) phrases.Add($"{rules.Defense:+0;-0} defense");
            phrases.AddRange(Describe((Bonuses)rules));
            if (rules.Skill is Skill skill)
            {
                var skillRules = SkillRules.For(skill);
                phrases.Add($"+1 point of the skill {skillRules.Name} ({string.Join(", ", SkillWindow.Describe(skillRules)).ToLowerInvariant()})");
            }
            return $"{rules.Name}: {string.Join(", ", phrases)}";
        }

        /// <summary>A phrase as a line of its own.</summary>
        public static string ToLine(string phrase) => char.ToUpperInvariant(phrase[0]) + phrase.Substring(1);

        /// <summary>In percent.</summary>
        private static int GetChange(float factor) => (int)MathF.Round((factor - 1f) * 100f);
    }
}
