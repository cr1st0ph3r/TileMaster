using System.Linq;
using TileMaster.Entity.Enums;

namespace TileMaster.Map
{
    /// <summary>
    /// The tiles that a kind of tree is made of, and the sapling it grows from. The seed is the item that places the sapling.
    /// </summary>
    public class TreeSpecies
    {
        public TileType Trunk { get; }
        public TileType Leaf { get; }
        public TileType Sapling { get; }

        private TreeSpecies(TileType trunk, TileType leaf, TileType sapling)
        {
            Trunk = trunk;
            Leaf = leaf;
            Sapling = sapling;
        }

        /// <summary>The green trees, in any of their shapes but the palm.</summary>
        public static readonly TreeSpecies Common = new TreeSpecies(TileType.TreeTrunk, TileType.TreeLeaf, TileType.Sapling);

        /// <summary>The pines covered in snow, which the common trees become on snow. They share the sapling and the seeds.</summary>
        public static readonly TreeSpecies SnowyPine = new TreeSpecies(TileType.BorealTrunk, TileType.SnowyPineLeaf, TileType.Sapling);

        /// <summary>The palms, which the common trees become on sand. They share the sapling, the leaves and the seeds.</summary>
        public static readonly TreeSpecies Palm = new TreeSpecies(TileType.PalmTrunk, TileType.TreeLeaf, TileType.Sapling);

        /// <summary>The dead trees of the void, which the common trees become on its ground. They share the sapling and the seeds.</summary>
        public static readonly TreeSpecies Void = new TreeSpecies(TileType.VoidTrunk, TileType.VoidLeaf, TileType.Sapling);

        /// <summary>
        /// The ipes, trees of the genus Handroanthus, which lose their leaves to bloom: H. albus (yellow),
        /// H. heptaphyllus (pink), H. impetiginosus (purple) and H. roseoalbus (white). They only grow on grass.
        /// </summary>
        public static readonly TreeSpecies[] Ipes =
        {
            new TreeSpecies(TileType.IpeTrunk, TileType.YellowIpeBlossom, TileType.YellowIpeSapling),
            new TreeSpecies(TileType.IpeTrunk, TileType.PinkIpeBlossom, TileType.PinkIpeSapling),
            new TreeSpecies(TileType.IpeTrunk, TileType.PurpleIpeBlossom, TileType.PurpleIpeSapling),
            new TreeSpecies(TileType.IpeTrunk, TileType.WhiteIpeBlossom, TileType.WhiteIpeSapling)
        };

        /// <summary>The giant mushrooms of the fungal biome, whose caps count as leaves. They only grow on fungal grass, from the fungus they give.</summary>
        public static readonly TreeSpecies Fungal = new TreeSpecies(TileType.FungalTrunk, TileType.FungalCap, TileType.FungalSapling);

        private static readonly TreeSpecies[] All = Ipes.Prepend(Common).Append(Fungal).ToArray(); // those with their own sapling

        /// <summary>The species that a sapling grows into, or null if the tile is not a sapling.</summary>
        public static TreeSpecies FromSapling(int tileId)
        {
            foreach (var species in All)
            {
                if (tileId == (int)species.Sapling) return species;
            }
            return null;
        }

        public static bool IsTrunk(int? tileId) => 
            tileId == (int)TileType.TreeTrunk || tileId == (int)TileType.BorealTrunk || tileId == (int)TileType.PalmTrunk ||
            tileId == (int)TileType.IpeTrunk || tileId == (int)TileType.FungalTrunk || tileId == (int)TileType.VoidTrunk;

        /// <summary>Whether a tile is part of a crown: leaves, blossoms or the cap of a mushroom.</summary>
        public static bool IsLeaf(int? tileId) =>
            tileId == (int)TileType.TreeLeaf || tileId == (int)TileType.SnowyPineLeaf || tileId == (int)TileType.FungalCap ||
            tileId == (int)TileType.VoidLeaf ||
            (tileId >= (int)TileType.YellowIpeBlossom && tileId <= (int)TileType.WhiteIpeBlossom);

        public static bool IsSapling(int? tileId) => tileId.HasValue && FromSapling(tileId.Value) != null;

        /// <summary>Whether the foot of a grown tree can stand on a block, including the bare soil that grass left.</summary>
        public bool StandsOn(int soilId) => this == Fungal
            ? (TileType)soilId is TileType.Mud or TileType.FungalGrass
            : (TileType)soilId is TileType.Dirt or TileType.DirtWithGrass or TileType.Sand or TileType.Snow or TileType.VoidDirt or TileType.VoidGrass;

        /// <summary>Whether the sapling can be planted on a block. Only the common trees have kinds that grow on sand, on snow and in the void.</summary>
        public bool GrowsOn(int soilId) => this == Fungal
            ? soilId == (int)TileType.FungalGrass
            : soilId == (int)TileType.DirtWithGrass || (this == Common && (TileType)soilId is TileType.Sand or TileType.Snow or TileType.VoidGrass);
    }
}
