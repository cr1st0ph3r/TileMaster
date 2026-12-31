using System.Collections.Generic;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

// Tests share static state (the reference data, the current world), so they must not run in parallel.
[assembly: Xunit.CollectionBehavior(DisableTestParallelization = true)]

namespace TileMaster.Test
{
    public static class TestHelper
    {
        private static bool _initialized = false;

        public static void Initialize()
        {
            if (_initialized) return;

            // set up global paths for test environment
            // assuming we are running from TileMaster.Test/bin/Debug/net10.0
            // we need to point to TileMaster/Data
            // however, for simplicity in this environment, let's assume the current directory works
            // or the user has set up the project to copy these files.
            
            // initialize global state
            Global.ReferenceTiles = DataLoader.LoadTilesTypes(null);
            Global.ReferenceItems = DataLoader.LoadItems(null);
            Global.ItemSets = DataLoader.LoadItemSets(Global.ReferenceItems);
            Global.LootTiers = DataLoader.LoadLootTiers(Global.ReferenceItems);
            Global.FishingCatches = DataLoader.LoadFishingCatches(Global.ReferenceItems);
            Global.AtlasMap = DataLoader.LoadTileMap();

            _initialized = true;
        }

        /// <summary>Hits a tile with a tool until it gives something.</summary>
        public static List<Item> Mine(Map.Map map, Tile tile, Item tool)
        {
            for (int blows = 0; blows < 100; blows++)
            {
                var dropped = map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, tool);
                if (dropped.Count > 0) return dropped;
            }
            return new List<Item>();
        }

        /// <summary>Gives a map the background of a generated world of the same size.</summary>
        public static void CopyWalls(WorldGeneration.WorldGenContext world, Map.Map map)
        {
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++) map.GetBackgroundTileAt(x, y).TileId = world.Walls[x, y];
        }

        /// <summary>A map of air, with all its chunks.</summary>
        /// <param name="groundLevel">If null, the one of a real world, which is below the end of a map this small.</param>
        public static Map.Map CreateTestMap(int widthChunks = 2, int heightChunks = 2, int? groundLevel = null)
        {
            Initialize();

            var map = new Map.Map();
            map.SetSize(widthChunks, heightChunks);
            if (groundLevel.HasValue) map.GroundLevel = groundLevel.Value;
            
            // initialize chunks
            map.Chunks = new Chunk[widthChunks * heightChunks];
            for (int i = 0; i < map.Chunks.Length; i++)
            {
                map.Chunks[i] = new Chunk();
                map.Chunks[i].Tiles = new CollisionTile[Global.ChunkSize * Global.ChunkSize];
                map.Chunks[i].BackgroundTiles = new BackgroundTile[Global.ChunkSize * Global.ChunkSize];
                
                // Fill with air by default
                for (int j = 0; j < map.Chunks[i].Tiles.Length; j++)
                {
                    int x = (i % widthChunks) * Global.ChunkSize + (j % Global.ChunkSize);
                    int y = (i / widthChunks) * Global.ChunkSize + (j / Global.ChunkSize);
                    
                    var airRef = Global.ReferenceTiles[0]; // Assuming 0 is Air
                    map.Chunks[i].Tiles[j] = new CollisionTile(airRef, x, y, j, y * (widthChunks * Global.ChunkSize) + x);
                    map.Chunks[i].Tiles[j].ChunkId = i + 1; // 1-based
                    map.Chunks[i].Tiles[j].IsOccupied = false; // Air is NOT occupied
                    
                    var bgAirRef = Global.ReferenceTiles[0];
                    map.Chunks[i].BackgroundTiles[j] = new BackgroundTile {
                        X = x,
                        Y = y,
                        GlobalId = y * (widthChunks * Global.ChunkSize) + x,
                        TileId = 0,
                        IsOccupied = false,
                        ChunkId = i + 1 // 1-based
                    };
                }
            }
            
            return map;
        }
    }
}
