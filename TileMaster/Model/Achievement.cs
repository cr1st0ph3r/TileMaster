using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>
    /// Something for the player to accomplish, once in each world. It is only for the honor: it gives nothing.
    /// See <see cref="Manager.AchievementManager"/>.
    /// </summary>
    /// <param name="Id">Written in the saves, so it must be unique and never change. The name can.</param>
    /// <param name="Description">What to do, for the player.</param>
    /// <param name="GetProgress">How far the player is now. It can go down again until the achievement is unlocked.</param>
    /// <param name="GetGoal">The progress that unlocks it. Those about every mob or ore of a kind follow the data files.</param>
    public record Achievement(string Id, string Name, string Description, Func<Player, int> GetProgress, Func<int> GetGoal)
    {
        /// <summary>In the order they are listed, more or less that in which they are unlocked.</summary>
        public static readonly IReadOnlyList<Achievement> All = new[]
        {
            new Achievement("FirstBlood", "First Blood", "Defeat an enemy",
                player => player.Records.CountDefeated(Enemies), () => 1),
            new Achievement("BottomsUp", "Bottoms Up", "Drink a potion",
                player => player.Records.PotionsDrunk, () => 1),
            new Achievement("GearUp", "Gear Up", "Wear a piece of armor in every slot",
                player => player.WornArmorPieces, () => Player.ArmorSlots),
            new Achievement("PerfectMatch", "Perfect Match", "Wear a complete set of armor",
                player => player.CompleteSets.Count(), () => 1),
            new Achievement("SomethingSpecial", "Something Special", "Get a magical item",
                player => player.OwnedItems.Count(item => item.Quality >= ItemQuality.Magical), () => 1),
            new Achievement("JackOfAllTrades", "Jack of All Trades", "Make 25 different items",
                player => player.Records.Crafted.Count, () => 25),
            new Achievement("Prospector", "Prospector", "Carry every kind of ore at once",
                player => player.OwnedItems.Where(IsOre).Distinct().Count(), () => Global.ReferenceItems.Count(IsOre)),
            new Achievement("SlimeTime", "Slime Time", "Defeat one of each type of slime",
                player => player.Records.CountKinds(OfFamily(MobFamily.Slime)), () => OfFamily(MobFamily.Slime).Count()),
            new Achievement("ZombieSlayer", "Zombie Slayer", "Defeat one of each type of zombie",
                player => player.Records.CountKinds(OfFamily(MobFamily.Zombie)), () => OfFamily(MobFamily.Zombie).Count()),
            new Achievement("Meltdown", "Meltdown", "Defeat an evil snowman",
                player => player.Records.Defeated.GetValueOrDefault((int)Mobs.EvilSnowman), () => 1),
            new Achievement("Regicide", "Regicide", "Defeat the skeleton king",
                player => player.Records.Defeated.GetValueOrDefault((int)Mobs.SkeletonKing), () => 1),
            new Achievement("MonsterHunter", "Monster Hunter", "Defeat 100 enemies",
                player => player.Records.CountDefeated(Enemies), () => 100),
            new Achievement("Explorer", "Explorer", "Visit every biome, also those in the caves",
                player => player.Records.VisitedBiomes.Count, () => Enum.GetValues<Biome>().Length),
            new Achievement("RockBottom", "Rock Bottom", "Reach the underworld",
                player => player.Layer == Layer.Underworld ? 1 : 0, () => 1),
            new Achievement("Veteran", "Veteran", "Reach level 10",
                player => player.Level, () => 10),
            new Achievement("Legend", "Legend", $"Reach level {LevelRules.MaxLevel}",
                player => player.Level, () => LevelRules.MaxLevel)
        };

        public bool IsUnlocked(Player player) => player.Records.Achievements.Contains(Id);

        /// <summary>Whether the player has done what it takes. Not without a goal, which means that the data has nothing of its kind.</summary>
        public bool IsAccomplished(Player player) => GetGoal() is > 0 and int goal && GetProgress(player) >= goal;

        /// <summary>How far the player is, e.g. "2/4". Empty for what is done in one go.</summary>
        public string GetProgressText(Player player)
        {
            int goal = GetGoal();
            if (goal <= 1) return string.Empty;
            // What was worn or carried may be gone by now
            return $"{(IsUnlocked(player) ? goal : Math.Min(GetProgress(player), goal))}/{goal}";
        }

        private static IEnumerable<ReferenceMob> Enemies => Global.ReferenceMobs.Where(mob => mob.MobType == MobType.Enemy);

        // Without the bosses, which are not just one more type
        private static IEnumerable<ReferenceMob> OfFamily(MobFamily family) => Global.ReferenceMobs.Where(mob => mob.Family == family && !mob.IsBoss);

        private static bool IsOre(Item item) => item.IsTile && Global.ReferenceTiles[item.TileId].IsOre;
    }
}
