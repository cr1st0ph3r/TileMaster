using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;

namespace TileMaster.UI
{
    /// <summary>What the player is told about their own stats.</summary>
    public static class PlayerStats
    {
        /// <summary>One line each. The defense is always there, and the others only when something the player wears, holds or drank changes them.</summary>
        public static IReadOnlyList<string> For(Player player)
        {
            var stats = new List<string> { DescribeDefense(player) };
            stats.AddRange(BonusDetails.Describe(player.ActiveBonuses).Select(BonusDetails.ToLine));
            return stats;
        }

        /// <summary>The total and, when it comes from more than one place, what the items, the sets and the status effects give.</summary>
        private static string DescribeDefense(Player player)
        {
            var parts = new[] { player.ItemDefense, player.SetDefense, player.EffectDefense }.Where(part => part != 0).ToList();
            return parts.Count > 1 ? $"{player.Defense} ({string.Join(" + ", parts)}) defense" : $"{player.Defense} defense";
        }
    }
}
