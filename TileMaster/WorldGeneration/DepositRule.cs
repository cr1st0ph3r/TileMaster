using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration
{
    public enum DepositShape
    {
        /// <summary>A rounded patch, wider than tall.</summary>
        Blob,
        /// <summary>A short, thin and winding streak.</summary>
        Vein
    }

    /// <summary>Describes how a block is scattered inside others.</summary>
    public sealed record DepositRule
    {
        public required TileType Tile { get; init; }
        /// <summary>Only these blocks are replaced, so deposits never fill caves.</summary>
        public required TileType[] Replaces { get; init; }
        /// <summary>Used in place of <see cref="Tile"/> where it replaces sand, so rocks match the desert around them.</summary>
        public TileType? TileInSand { get; init; }
        /// <summary>Where deposits are centered. Several layers can be combined with |.</summary>
        public required WorldLayer Layers { get; init; }
        public DepositShape Shape { get; init; } = DepositShape.Blob;
        /// <summary>Average number of deposits in every 100x100 tiles of the layers.</summary>
        public required float Density { get; init; }
        /// <summary>Radius in tiles; most deposits are closer to the smallest. For veins this is half their thickness.</summary>
        public required float MinRadius { get; init; }
        public required float MaxRadius { get; init; }
        /// <summary>Length in tiles, only for veins.</summary>
        public int MinLength { get; init; } = 4;
        public int MaxLength { get; init; } = 14;
    }
}
