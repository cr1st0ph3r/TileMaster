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

        /// <summary>How much more damage the attacks of the player do to the mobs of some families, or null.</summary>
        public Dictionary<MobFamily, int> BonusDamage { get; init; }

        /// <summary>Multiplies how fast the player walks.</summary>
        public float SpeedFactor { get; init; } = 1f;

        /// <summary>Multiplies how high the player jumps.</summary>
        public float JumpHeightFactor { get; init; } = 1f;

        /// <summary>Whether lava does nothing to the player.</summary>
        public bool StopsLava { get; init; }

        /// <summary>How many tiles around the player the ores glow, see <see cref="OreGlow"/>. 0 for not at all.</summary>
        public int OreGlowRadius { get; init; }

        /// <summary>The part of the damage of an attack that only this mob gets, see <see cref="BonusDamage"/>.</summary>
        public int GetBonusDamage(Mob mob) =>
            mob.Family is MobFamily family && BonusDamage != null ? BonusDamage.GetValueOrDefault(family) : 0;

        /// <summary>What several do together. Amounts add up, factors multiply, and only the longest reach counts.</summary>
        public static Bonuses Combine(IEnumerable<Bonuses> sources)
        {
            var all = sources.ToList();
            return new Bonuses
            {
                Defense = all.Sum(b => b.Defense),
                DefenseFactor = all.Aggregate(1f, (factor, b) => factor * b.DefenseFactor),
                AttackerDamage = all.Sum(b => b.AttackerDamage),
                BonusDamage = all.Where(b => b.BonusDamage != null).SelectMany(b => b.BonusDamage)
                    .GroupBy(bonus => bonus.Key, bonus => bonus.Value).ToDictionary(family => family.Key, family => family.Sum()),
                SpeedFactor = all.Aggregate(1f, (factor, b) => factor * b.SpeedFactor),
                JumpHeightFactor = all.Aggregate(1f, (factor, b) => factor * b.JumpHeightFactor),
                StopsLava = all.Any(b => b.StopsLava),
                OreGlowRadius = all.Select(b => b.OreGlowRadius).DefaultIfEmpty().Max()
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
