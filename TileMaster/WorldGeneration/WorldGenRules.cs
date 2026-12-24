using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration
{
    /// <summary>
    /// Which blocks are scattered where. To add a block to the world, add it to <see cref="TileType"/> and Tiles.json,
    /// and then a rule here. Rules run in order, so later ones can replace what earlier ones placed.
    /// </summary>
    public static class WorldGenRules
    {
        /// <summary>Placed before the caves, which cut through them.</summary>
        public static readonly DepositRule[] Patches =
        {
            // rocks showing on the surface; the layer is thin, so this is around one every 80 tiles
            new() { Tile = TileType.Stone, Replaces = new[] { TileType.Dirt, TileType.Sand }, TileInSand = TileType.Sandstone, Layers = WorldLayer.Surface, Density = 12f, MinRadius = 3, MaxRadius = 13 },
            new() { Tile = TileType.Stone, Replaces = new[] { TileType.Dirt, TileType.Sand }, TileInSand = TileType.Sandstone, Layers = WorldLayer.Dirt, Density = 7f, MinRadius = 2, MaxRadius = 13 },

            // dirt gets rarer with depth
            new() { Tile = TileType.Dirt, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Rock, Density = 4f, MinRadius = 3, MaxRadius = 24 },
            new() { Tile = TileType.Dirt, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Deep, Density = 2f, MinRadius = 3, MaxRadius = 14 },
        };

        /// <summary>Placed after the caves, so none are lost to them.</summary>
        public static readonly DepositRule[] Ores =
        {
            new() { Tile = TileType.Granite, Replaces = new[] { TileType.Stone, TileType.Dirt }, Layers = WorldLayer.Rock, Shape = DepositShape.Vein, Density = 0.5f, MinRadius = 1.5f, MaxRadius = 3.5f },
            new() { Tile = TileType.Granite, Replaces = new[] { TileType.Stone, TileType.Dirt }, Layers = WorldLayer.Deep, Shape = DepositShape.Vein, Density = 1f, MinRadius = 1.5f, MaxRadius = 4f },

            // more common than granite, but in thinner veins. Only in stone, which its texture shows around the nuggets
            new() { Tile = TileType.IronOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Rock | WorldLayer.Deep, Shape = DepositShape.Vein, Density = 1.5f, MinRadius = 1f, MaxRadius = 2.5f },
        };
    }
}
