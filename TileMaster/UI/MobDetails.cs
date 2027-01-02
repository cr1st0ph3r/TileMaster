using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>What the almanac tells about a mob, taken from Mobs.json and the difficulty. The values are those of level 1.</summary>
    /// <param name="Stats">One line each.</param>
    public record MobDetails(IReadOnlyList<string> Stats, IReadOnlyList<MobDetails.Drop> Drops)
    {
        /// <param name="Name">The item and how many at once, e.g. "Pebble (1-3)".</param>
        /// <param name="Chance">E.g. "25%". Above 100%, the rest is the chance to leave it twice: "100% +50%".</param>
        /// <param name="NeededAge">The age the player has to reach before the mob leaves it, or null if it already does.</param>
        public record Drop(Item Item, string Name, string Chance, Age? NeededAge);

        /// <param name="age">That of the player.</param>
        public static MobDetails For(ReferenceMob mob, IReadOnlyList<Item> items, Difficulty difficulty, Age age)
        {
            var rules = DifficultyRules.Of(difficulty);
            return new MobDetails(GetStats(mob, items, rules), GetDrops(mob, items, rules, age));
        }

        private static List<string> GetStats(ReferenceMob mob, IReadOnlyList<Item> items, DifficultyRules rules)
        {
            var stats = new List<string>
            {
                $"Health {mob.Health}, attack {rules.GetDamage(mob.AttackPower)}, defense {mob.Defense}",
                $"Found: {DescribePlace(mob, items)}"
            };
            if (mob.HitDebuff != null) stats.Add(DescribeDebuff(mob.HitDebuff));
            foreach (var thrown in mob.AllThrows)
            {
                string verb = thrown.Spell != null ? "Casts" : thrown.AmmoType != AmmoType.None ? "Shoots" : "Throws";
                stats.Add($"{verb}: {thrown.Name} ({rules.GetDamage(thrown.Damage)} damage)");
                if (thrown.Spell != null && items[thrown.SpellId].HitDebuff is HitDebuff debuff) stats.Add(DescribeDebuff(debuff));
            }
            if (mob.Swing != null) stats.Add($"Swings a sword that reaches {mob.Swing.Reach.ToString("0.#", CultureInfo.InvariantCulture)} tiles");
            if (mob.Charge != null) stats.Add($"Charges ({rules.GetDamage(mob.Charge.Damage)} damage), but walls stun it");
            if (mob.Rage != null) stats.Add($"Faster below {ToPercent(mob.Rage.BelowHealth)} health");
            if (mob.Summon != null) stats.Add($"Calls{(mob.Summon.OnlyEnraged ? " then" : "")}: {string.Join(", ", mob.Summon.Mobs)}");
            if (mob.Flies) stats.Add("Flies");
            if (mob.ImmuneToLava) stats.Add("Immune to lava and fire");
            if (mob.ImmuneToContactDamage) stats.Add("Immune to cacti");
            if (mob.DoorDamage > 0 && rules.BreaksDoors) stats.Add("Breaks doors");
            if (mob.HangsOnThread) stats.Add("Hangs on a thread, and drops on who walks underneath");
            if (mob.Regeneration > 0) stats.Add($"Heals {mob.Regeneration.ToString("0.#", CultureInfo.InvariantCulture)} health per second when left alone");
            if (mob.RetreatsAtDawn) stats.Add("Leaves the surface at dawn");
            if (mob.RetreatsAtDusk) stats.Add("Leaves the surface at dusk");
            return stats;
        }

        private static string DescribeDebuff(HitDebuff debuff)
        {
            string chance = debuff.Chance < 1 ? $"{ToPercent(debuff.Chance)} chance of " : "";
            return $"Hits: {chance}{ItemDetails.ToWords(debuff.Type.ToString())} for {debuff.Seconds.ToString("0.#", CultureInfo.InvariantCulture)} s";
        }

        /// <summary>Where it is found, also for the bosses, which the player has to wake or to call.</summary>
        public static string DescribePlace(ReferenceMob mob, IReadOnlyList<Item> items)
        {
            if (items.FirstOrDefault(item => item.Boss == mob.Name) is Item throne) return $"asleep on a {throne.Name.ToLowerInvariant()}";
            if (items.FirstOrDefault(item => item.SummonsBoss == mob.Name) is Item lure) return $"called with a {lure.Name.ToLowerInvariant()}";
            return DescribePlace(mob.Spawn);
        }

        /// <summary>Where and when it appears on its own.</summary>
        public static string DescribePlace(MobSpawnRule spawn)
        {
            // In the dark, or by night: what MaxLight allows, see MobSpawnRule
            const float Dark = 0.5f;
            if (spawn == null) return "never on its own";

            string place = (spawn.Biome, spawn.Layer ?? spawn.TopLayer) switch
            {
                (Biome.Forest, _) => "in the forest",
                (Biome.DarkForest, _) => "in the dark forest",
                (Biome.Desert, _) => "in the desert",
                (Biome.TundraForest, _) => "in the tundra forest",
                (Biome.Fungal, _) => "in fungal caves",
                (Biome.Void, _) => "in the void",
                (Biome.Geode, _) => "in geodes",
                (Biome.Underworld, _) => "in the underworld",
                (Biome.Dungeon, _) => "in the dungeon",
                (_, Layer.Surface) => spawn.Layer != null ? "on the surface" : "on the surface and in caves",
                (_, Layer.Caverns) => "in caves",
                (_, Layer.Underground or Layer.Underworld) => "deep underground",
                _ => "anywhere"
            };
            if (spawn.Event is WorldEvent worldEvent) return $"{place}, during a {worldEvent.ToString().ToLowerInvariant()}";
            if (spawn.NeedsRain) return $"{place}, while it rains";
            if (spawn.Time != null) place += spawn.Time == SpawnTime.Day ? ", by day" : ", by night";
            return spawn.MaxLight <= Dark ? $"{place}, in the dark" : place;
        }

        private static List<Drop> GetDrops(ReferenceMob mob, IReadOnlyList<Item> items, DifficultyRules rules, Age age)
        {
            var drops = new List<Drop>();
            foreach (var drop in mob.Drops)
            {
                var item = items[drop.ItemId];
                string amount = drop.Max == 1 ? "" : drop.Min == drop.Max ? $" ({drop.Min})" : $" ({drop.Min}-{drop.Max})";
                drops.Add(new Drop(item, item.Name + amount, DescribeChance(rules.GetLootChance(drop.Chance)), item.Age > age ? item.Age : null));
            }
            // Those that carry it always leave it, on any difficulty
            if (mob.HeldItem != null)
            {
                var held = items[mob.HeldItem.ItemId];
                drops.Add(new Drop(held, $"{held.Name} (in its hand)", DescribeChance(mob.HeldItem.Chance), null));
            }
            return drops;
        }

        private static string DescribeChance(double chance) => chance > 1 ? $"100% +{ToPercent(chance - 1)}" : ToPercent(chance);

        private static string ToPercent(double chance) => (chance * 100).ToString("0.##", CultureInfo.InvariantCulture) + "%";
    }
}
