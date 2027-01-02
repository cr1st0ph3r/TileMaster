using System.Collections.Generic;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What every enemy defeated in a biome can leave besides its own drops, also those that appear in other places too. Critters leave none of it.</summary>
    public static class BiomeDropRules
    {
        public static IReadOnlyDictionary<Biome, MobDrop> All { get; } = new Dictionary<Biome, MobDrop>
        {
            [Biome.TundraForest] = new MobDrop { Item = "Ice Bow", ItemId = (int)Items.IceBow, Chance = 0.005 }
        };
    }
}
