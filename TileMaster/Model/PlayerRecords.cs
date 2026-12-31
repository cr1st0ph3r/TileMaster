using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What the player has done in a world, for the <see cref="Achievement"/>s and the <see cref="MobAlmanac"/>. Saved with the player as it is.</summary>
    public class PlayerRecords
    {
        /// <summary>How many mobs of each kind the player defeated, by <see cref="ReferenceMob.Id"/>.</summary>
        public Dictionary<int, int> Defeated { get; set; } = new Dictionary<int, int>();

        /// <summary>The ids of the items made at a station or by hand.</summary>
        public HashSet<int> Crafted { get; set; } = new HashSet<int>();

        public HashSet<Biome> VisitedBiomes { get; set; } = new HashSet<Biome>();

        public int PotionsDrunk { get; set; }

        /// <summary><see cref="Achievement.Id"/> of those that were unlocked. They stay so, whatever the player does later.</summary>
        public HashSet<string> Achievements { get; set; } = new HashSet<string>();

        public void AddDefeat(int mobId) => Defeated[mobId] = Defeated.GetValueOrDefault(mobId) + 1;

        /// <summary>How many of these kinds of mobs were defeated at least once.</summary>
        public int CountKinds(IEnumerable<ReferenceMob> mobs) => mobs.Count(mob => Defeated.ContainsKey(mob.Id));

        /// <summary>How many of these mobs were defeated in total.</summary>
        public int CountDefeated(IEnumerable<ReferenceMob> mobs) => mobs.Sum(mob => Defeated.GetValueOrDefault(mob.Id));
    }
}
