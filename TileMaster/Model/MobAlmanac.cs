using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>
    /// What the player knows about the enemies. It follows from how many of each kind they defeated, see <see cref="PlayerRecords.Defeated"/>,
    /// so nothing else is saved.
    /// </summary>
    public static class MobAlmanac
    {
        /// <summary>How many of a common kind the player has to defeat to know everything about it.</summary>
        public const int DefeatsNeeded = 50;
        /// <summary>The same for a boss, which is a fight of its own.</summary>
        public const int BossDefeatsNeeded = 1;

        public static int GetDefeatsNeeded(ReferenceMob mob) => GetDefeatsNeeded(mob.IsBoss);

        public static int GetDefeatsNeeded(bool isBoss) => isBoss ? BossDefeatsNeeded : DefeatsNeeded;

        /// <summary>Every kind of enemy, in the order of the almanac: that of their ids, with the bosses at the end. Critters are not in it.</summary>
        public static IEnumerable<ReferenceMob> Entries => Global.ReferenceMobs.Where(mob => mob.MobType == MobType.Enemy).OrderBy(mob => mob.IsBoss);

        public static int GetDefeats(Player player, ReferenceMob mob) => player.Records.Defeated.GetValueOrDefault(mob.Id);

        /// <summary>Whether the player knows everything about it.</summary>
        public static bool IsUnlocked(Player player, ReferenceMob mob) => GetDefeats(player, mob) >= GetDefeatsNeeded(mob);
    }
}
