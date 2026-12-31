using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>The numbers of fishing: how often something bites, and what. The rod doesn't matter, only the bait and the water.</summary>
    public static class FishingRules
    {
        /// <summary>Nothing bites in less water than this, in full tiles, so a few buckets make no lake.</summary>
        public const int MinWater = 15;

        /// <summary>From this much water on, more of it makes no difference.</summary>
        public const int MaxWater = 200;

        /// <summary>The part of the chance that is left in the smallest water.</summary>
        private const float SmallWaterFactor = 0.4f;

        /// <summary>The chance of the weakest bait that something bites, each time that it is tried.</summary>
        private const float BaseChance = 0.35f;

        /// <summary>Seconds between the times that something may bite.</summary>
        public const float MinWait = 3f;
        public const float MaxWait = 6f;

        /// <summary>Seconds to pull the line in before what bit is gone.</summary>
        public const float BiteSeconds = 1.2f;

        /// <summary>How often it is something else than a fish.</summary>
        public const float OtherChance = 0.1f;

        /// <summary>The chance that something bites, each time that it is tried.</summary>
        /// <param name="baitPower">See <see cref="Entity.Item.BaitPower"/>.</param>
        /// <param name="water">In full tiles.</param>
        public static float GetBiteChance(int baitPower, int water)
        {
            if (water < MinWater) return 0f;

            float size = Math.Min(1f, (water - MinWater) / (float)(MaxWater - MinWater));
            return Math.Min(1f, BaseChance + baitPower / 100f) * (SmallWaterFactor + (1f - SmallWaterFactor) * size);
        }

        /// <summary>Whether any fish lives at a place, for some bait and in enough water.</summary>
        public static bool HasFish(IEnumerable<FishingCatch> catches, Biome? biome, Layer layer) =>
            catches.Any(c => IsFish(c) && c.LivesIn(biome, layer));

        /// <summary>Chooses what bites: mostly a fish, and now and then something else.</summary>
        /// <returns>Null if there is nothing for that bait in that water.</returns>
        public static FishingCatch Pick(IEnumerable<FishingCatch> catches, Biome? biome, Layer layer, int water, int baitPower, Random random)
        {
            var possible = catches.Where(c => c.LivesIn(biome, layer) && water >= c.MinWater && baitPower >= c.MinBait).ToList();
            bool isFish = random.NextDouble() >= OtherChance;
            var kind = possible.FindAll(c => IsFish(c) == isFish);
            // Where there is only one of the two kinds
            if (kind.Count == 0) kind = possible;
            if (kind.Count == 0) return null;

            double left = random.NextDouble() * kind.Sum(c => c.Weight);
            foreach (var candidate in kind)
            {
                left -= candidate.Weight;
                if (left < 0) return candidate;
            }
            return kind[^1];
        }

        private static bool IsFish(FishingCatch candidate) => Global.ReferenceItems[candidate.ItemId].IsFish;
    }
}
