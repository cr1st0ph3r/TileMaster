using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Model
{
    /// <summary>What the chests of the structures of new worlds have, from a layer down to that of the next tier. Defined in ChestLoot.json.</summary>
    public class LootTier
    {
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>The first layer with this loot, from the top.</summary>
        [JsonProperty(Required = Required.Always)]
        public Layer Layer { get; set; }

        /// <summary>The best of the chest: it always has exactly one of these, all of them as likely.</summary>
        public List<MobDrop> OneOf { get; set; } = new List<MobDrop>();

        /// <summary>Each of these has its own chance to be in the chest.</summary>
        public List<MobDrop> Items { get; set; } = new List<MobDrop>();

        /// <summary>The tier of a layer: the deepest one that starts there or above, or the first one over all of them.</summary>
        /// <param name="tiers">From the top to the bottom.</param>
        public static LootTier Find(IReadOnlyList<LootTier> tiers, Layer layer) => tiers.LastOrDefault(tier => tier.Layer <= layer) ?? tiers[0];

        /// <summary>Chooses what a chest has.</summary>
        public List<InventoryItem> Roll(Random random)
        {
            var loot = new List<MobDrop>();
            if (OneOf.Count > 0) loot.Add(OneOf[random.Next(OneOf.Count)]);
            loot.AddRange(Items.Where(item => random.NextDouble() < item.Chance));
            return loot.ConvertAll(item => new InventoryItem(Global.ReferenceItems[item.ItemId], random.Next(item.Min, item.Max + 1)));
        }
    }
}
