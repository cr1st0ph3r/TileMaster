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

        /// <summary>
        /// Placed after the tundra and the void, which have none because all of their dirt is something else by then, and before the caves.
        /// The beds of the lakes under the open sky have more, see <see cref="Passes.LakeBedPass"/>.
        /// </summary>
        public static readonly DepositRule[] Soils =
        {
            new() { Tile = TileType.Clay, Replaces = new[] { TileType.Dirt }, Layers = WorldLayer.Surface, Density = 14f, MinRadius = 2, MaxRadius = 9 },
            new() { Tile = TileType.Mud, Replaces = new[] { TileType.Dirt }, Layers = WorldLayer.Surface, Density = 14f, MinRadius = 2, MaxRadius = 8 },
            new() { Tile = TileType.Clay, Replaces = new[] { TileType.Dirt }, Layers = WorldLayer.Dirt, Density = 6f, MinRadius = 2, MaxRadius = 9 },
            new() { Tile = TileType.Mud, Replaces = new[] { TileType.Dirt }, Layers = WorldLayer.Dirt, Density = 6f, MinRadius = 2, MaxRadius = 8 },

            // rarer in the rock, where clay is also found in the stone and mud only in what dirt there is
            new() { Tile = TileType.Clay, Replaces = new[] { TileType.Dirt, TileType.Stone }, Layers = WorldLayer.Rock, Density = 1f, MinRadius = 2, MaxRadius = 7 },
            new() { Tile = TileType.Mud, Replaces = new[] { TileType.Dirt }, Layers = WorldLayer.Rock, Density = 2f, MinRadius = 2, MaxRadius = 7 },
        };

        /// <summary>Placed after the caves, so none are lost to them.</summary>
        public static readonly DepositRule[] Ores =
        {
            new() { Tile = TileType.Granite, Replaces = new[] { TileType.Stone, TileType.Dirt }, Layers = WorldLayer.Rock, Shape = DepositShape.Vein, Density = 0.5f, MinRadius = 1.5f, MaxRadius = 3.5f },
            new() { Tile = TileType.Granite, Replaces = new[] { TileType.Stone, TileType.Dirt }, Layers = WorldLayer.Deep, Shape = DepositShape.Vein, Density = 1f, MinRadius = 1.5f, MaxRadius = 4f },

            // Metals are in thinner veins than granite, and only in stone, which their textures show around the nuggets. The better
            // the metal, the deeper it is: copper from the rocks in the dirt, then tin, and iron is only common in the depths
            new() { Tile = TileType.IronOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Rock, Shape = DepositShape.Vein, Density = 0.5f, MinRadius = 1f, MaxRadius = 2.5f },
            new() { Tile = TileType.IronOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Deep, Shape = DepositShape.Vein, Density = 1.5f, MinRadius = 1f, MaxRadius = 2.5f },
            // Little of the dirt layer is stone, so most of these come to nothing
            new() { Tile = TileType.CopperOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Dirt, Shape = DepositShape.Vein, Density = 8f, MinRadius = 1f, MaxRadius = 2.5f },
            new() { Tile = TileType.CopperOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Rock, Shape = DepositShape.Vein, Density = 2f, MinRadius = 1f, MaxRadius = 2.5f },
            new() { Tile = TileType.TinOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Rock, Shape = DepositShape.Vein, Density = 1.25f, MinRadius = 1f, MaxRadius = 2.5f },
            new() { Tile = TileType.TinOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Deep, Shape = DepositShape.Vein, Density = 0.5f, MinRadius = 1f, MaxRadius = 2.5f },

            // The void has its own granite and a single metal, which is only there. Its veins are common, as a small world has little of the void
            new() { Tile = TileType.VoidGranite, Replaces = new[] { TileType.VoidStone, TileType.VoidDirt }, Layers = WorldLayer.Rock, Shape = DepositShape.Vein, Density = 0.5f, MinRadius = 1.5f, MaxRadius = 3.5f },
            new() { Tile = TileType.VoidGranite, Replaces = new[] { TileType.VoidStone, TileType.VoidDirt }, Layers = WorldLayer.Deep, Shape = DepositShape.Vein, Density = 1f, MinRadius = 1.5f, MaxRadius = 4f },
            new() { Tile = TileType.VoidOre, Replaces = new[] { TileType.VoidStone }, Layers = WorldLayer.Rock, Shape = DepositShape.Vein, Density = 3f, MinRadius = 1f, MaxRadius = 2.5f },
            new() { Tile = TileType.VoidOre, Replaces = new[] { TileType.VoidStone }, Layers = WorldLayer.Deep, Shape = DepositShape.Vein, Density = 5f, MinRadius = 1f, MaxRadius = 2.5f },

            // Gemstones, in small veins in the stone of the lower part of the map
            new() { Tile = TileType.RubyOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Deep, Shape = DepositShape.Cluster, Density = 1.5f, MinTiles = 3, MaxTiles = 7 },
            new() { Tile = TileType.EmeraldOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Deep, Shape = DepositShape.Cluster, Density = 1.5f, MinTiles = 3, MaxTiles = 7 },
            new() { Tile = TileType.SapphireOre, Replaces = new[] { TileType.Stone }, Layers = WorldLayer.Deep, Shape = DepositShape.Cluster, Density = 1.5f, MinTiles = 3, MaxTiles = 7 },
        };
    }
}
