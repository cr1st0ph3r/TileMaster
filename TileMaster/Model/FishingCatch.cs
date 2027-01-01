using Newtonsoft.Json;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>Something that can be fished, and the water it is in. Defined in Fishing.json. Whether it is a fish is in its item, see <see cref="Entity.Item.IsFish"/>.</summary>
    public class FishingCatch
    {
        /// <summary>Name in Items.json.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Item { get; set; }

        /// <summary>Id of <see cref="Item"/>, found by <see cref="Data.DataLoader"/>.</summary>
        [JsonIgnore]
        public int ItemId { get; set; }

        /// <summary>How likely it is, compared to the others that can be caught at the same place.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Weight { get; set; }

        /// <summary>The only biome it is in. Without one it is everywhere but in the void, the underworld and the dungeon, which only have their own.</summary>
        public Biome? Biome { get; set; }

        /// <summary>The highest and the lowest layer it is in.</summary>
        public Layer TopLayer { get; set; } = Layer.Sky;
        public Layer BottomLayer { get; set; } = Layer.Underworld;

        /// <summary>The least water it needs, in full tiles.</summary>
        public int MinWater { get; set; }

        /// <summary>The least <see cref="Entity.Item.BaitPower"/> that attracts it.</summary>
        public int MinBait { get; set; }

        /// <summary>How much it teaches the player about fishing, see <see cref="PracticeRules"/>.</summary>
        public int Experience { get; set; } = 10;

        /// <param name="biome">That of the water, or null where nothing tells of one.</param>
        public bool LivesIn(Biome? biome, Layer layer)
        {
            if (layer < TopLayer || layer > BottomLayer) return false;
            return Biome != null ? biome == Biome || Map.BiomeFinder.GetSharedLife(biome, layer) == Biome : biome is not (Entity.Enums.Biome.Void or Entity.Enums.Biome.Underworld or Entity.Enums.Biome.Dungeon);
        }
    }
}
