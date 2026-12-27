using TileMaster.Entity.Enums;
using TileMaster.Manager;

namespace TileMaster.Map
{
    /// <summary>
    /// A small plant that is collected for its product. Wild ones appear fully grown, see <see cref="PlantManager"/>. The seed is
    /// the item that places the sprout, which <see cref="SaplingManager"/> turns into a grown plant. What each gives is in Tiles.json.
    /// </summary>
    public class PlantSpecies
    {
        public TileType Grown { get; private init; }
        public TileType Sprout { get; private init; }

        /// <summary>Seconds a sprout takes to grow. Each one takes a random time in between.</summary>
        public double MinGrowTime { get; private init; }
        public double MaxGrowTime { get; private init; }

        /// <summary>Chance per tick that a wild one appears on each block where it can grow.</summary>
        public double SpawnChance { get; private init; }

        /// <summary>The same chance, but only once, when the world is made.</summary>
        public double WorldChance { get; private init; }

        /// <summary>Of the surface, on grass.</summary>
        public static readonly PlantSpecies Sunpetal = new PlantSpecies
        {
            Grown = TileType.Sunpetal, Sprout = TileType.SunpetalSprout,
            MinGrowTime = 300, MaxGrowTime = 600, SpawnChance = 0.0002, WorldChance = 0.03
        };

        /// <summary>Of the caves, on stone and dirt.</summary>
        public static readonly PlantSpecies Paleroot = new PlantSpecies
        {
            Grown = TileType.Paleroot, Sprout = TileType.PalerootSprout,
            MinGrowTime = 450, MaxGrowTime = 900, SpawnChance = 0.0001, WorldChance = 0.01
        };

        /// <summary>Of the fungal biome, on its grass.</summary>
        public static readonly PlantSpecies Emberbloom = new PlantSpecies
        {
            Grown = TileType.Emberbloom, Sprout = TileType.EmberbloomSprout,
            MinGrowTime = 600, MaxGrowTime = 1200, SpawnChance = 0.00005, WorldChance = 0.02
        };

        public static readonly PlantSpecies[] All = { Sunpetal, Paleroot, Emberbloom };

        /// <summary>The species that a sprout grows into, or null if the tile is not a sprout.</summary>
        public static PlantSpecies FromSprout(int tileId)
        {
            foreach (var species in All)
            {
                if ((int)species.Sprout == tileId) return species;
            }
            return null;
        }

        /// <summary>Whether a tile is one of these plants, grown or not.</summary>
        public static bool IsPlant(int? tileId)
        {
            foreach (var species in All)
            {
                if ((int)species.Sprout == tileId || (int)species.Grown == tileId) return true;
            }
            return false;
        }

        /// <summary>Whether it can be planted on a block.</summary>
        public bool GrowsOn(int soilId) =>
            this == Sunpetal ? soilId == (int)TileType.DirtWithGrass
            : this == Emberbloom ? soilId == (int)TileType.FungalGrass
            : (TileType)soilId is TileType.Stone or TileType.Dirt || MossManager.IsMoss(soilId);

        /// <summary>Whether wild ones appear in a layer of the world. The ones of the caves can be planted anywhere, but don't appear outside.</summary>
        public bool IsWildIn(Layer layer) => this != Paleroot || layer is Layer.Caverns or Layer.Underground;
    }
}
