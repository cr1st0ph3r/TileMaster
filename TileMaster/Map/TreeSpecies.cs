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

        /// <summary>The green trees, in any of their shapes, and the palms.</summary>
        public static readonly TreeSpecies Common = new TreeSpecies(TileType.TreeTrunk, TileType.TreeLeaf, TileType.Sapling);

        /// <summary>The pines covered in snow, which the common trees become on snow. They share the sapling, the wood and the seeds.</summary>
        public static readonly TreeSpecies SnowyPine = new TreeSpecies(TileType.TreeTrunk, TileType.SnowyPineLeaf, TileType.Sapling);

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

        private static readonly TreeSpecies[] All = Ipes.Prepend(Common).ToArray(); // without the snowy pine, whose sapling is the common one

        /// <summary>The species that a sapling grows into, or null if the tile is not a sapling.</summary>
        public static TreeSpecies FromSapling(int tileId)
        {
            foreach (var species in All)
            {
                if (tileId == (int)species.Sapling) return species;
            }
            return null;
        }

        public static bool IsTrunk(int? tileId) => tileId == (int)TileType.TreeTrunk || tileId == (int)TileType.IpeTrunk;

        /// <summary>Whether a tile is part of a crown: leaves or blossoms.</summary>
        public static bool IsLeaf(int? tileId) =>
            tileId == (int)TileType.TreeLeaf || tileId == (int)TileType.SnowyPineLeaf ||
            (tileId >= (int)TileType.YellowIpeBlossom && tileId <= (int)TileType.WhiteIpeBlossom);

        public static bool IsSapling(int? tileId) => tileId.HasValue && FromSapling(tileId.Value) != null;

        /// <summary>Whether the sapling can be planted on a block. Only the common trees have kinds that grow on sand and on snow.</summary>
        public bool GrowsOn(int soilId) =>
            soilId == (int)TileType.DirtWithGrass || (this == Common && (soilId == (int)TileType.Sand || soilId == (int)TileType.Snow));
    }
}
