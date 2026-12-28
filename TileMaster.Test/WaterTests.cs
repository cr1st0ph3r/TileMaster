using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class WaterTests
    {
        private const int Full = WaterManager.Full;

        /// <summary>A map with a stone box, open at the top, whose inside is the given columns and rows.</summary>
        private static Map.Map CreateBox(int left, int right, int top, int bottom)
        {
            var map = TestHelper.CreateTestMap();
            for (int y = top; y <= bottom + 1; y++)
            {
                Put(map, left - 1, y, TileType.Stone);
                Put(map, right + 1, y, TileType.Stone);
            }
            for (int x = left; x <= right; x++) Put(map, x, bottom + 1, TileType.Stone);
            return map;
        }

        private static void Put(Map.Map map, int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        private static int WaterAt(Map.Map map, int x, int y) => map.GetTileAt(x, y).Water;

        private static long Total(Map.Map map) => map.Chunks.Sum(chunk => chunk?.Tiles.Sum(tile => (long)tile.Water) ?? 0);

        /// <summary>Runs until all water is at rest.</summary>
        private static void Settle(Map.Map map)
        {
            for (int i = 0; i < 20000 && map.water.AwakeCount > 0; i++) map.water.Step();
            Assert.Equal(0, map.water.AwakeCount);
        }

        [Fact]
        public void Water_FallsAndBecomesLevel()
        {
            // across the border of two chunks
            var map = CreateBox(28, 37, 20, 29);
            for (int y = 10; y < 15; y++) Put(map, 30, y, TileType.Water);
            long total = Total(map);

            Settle(map);

            Assert.Equal(5L * Full, total);
            Assert.Equal(total, Total(map));
            for (int x = 28; x <= 37; x++) Assert.InRange(WaterAt(map, x, 29), Full / 2 - 10, Full / 2 + 10);
        }

        [Fact]
        public void FallingWater_MovesOneTilePerStep()
        {
            var map = TestHelper.CreateTestMap();
            Put(map, 5, 5, TileType.Water);

            map.water.Step();

            Assert.Equal(0, WaterAt(map, 5, 5));
            Assert.Equal(Full, WaterAt(map, 5, 6));
        }

        [Fact]
        public void LittleWaterOnTheGround_DriesUp()
        {
            var map = CreateBox(5, 25, 20, 24);
            map.water.SetWater(map.GetTileAt(10, 24), WaterManager.MinDepth - 1);

            Settle(map);

            Assert.Equal(0, Total(map));
        }

        [Fact]
        public void RemovingAWall_LetsWaterOut()
        {
            var map = CreateBox(5, 8, 20, 24);
            for (int x = 5; x <= 8; x++) for (int y = 21; y <= 24; y++) Put(map, x, y, TileType.Water);
            Settle(map);
            Assert.Equal(16L * Full, Total(map));

            map.SetTileAsAir(map.GetTileAt(9, 22));
            Settle(map);

            Assert.Equal(0, WaterAt(map, 6, 21));
            Assert.InRange(WaterAt(map, 6, 22), 0, WaterManager.MinDepth * 2);
            Assert.Equal(Full, WaterAt(map, 6, 23));
        }

        [Fact]
        public void PlacingABlock_ReplacesTheWater()
        {
            var map = CreateBox(5, 8, 20, 24);
            Put(map, 5, 24, TileType.Water);
            Put(map, 5, 24, TileType.Stone);

            Assert.Equal(0, WaterAt(map, 5, 24));
        }

        [Theory]
        [InlineData(0, true)]  // "/" is open to the left
        [InlineData(1, false)] // "\" is closed there
        [InlineData(2, false)]
        [InlineData(3, true)]
        public void Slopes_AreClosedOnTheSidesTheyFill(int rotation, bool open)
        {
            var map = CreateBox(5, 6, 20, 24);
            Put(map, 6, 24, TileType.Dirt);
            Put(map, 6, 23, TileType.Stone);
            Assert.True(Map.Map.SetSlope(map.GetTileAt(6, 24), rotation));
            Put(map, 5, 24, TileType.Water);

            Settle(map);

            Assert.Equal(open, WaterAt(map, 6, 24) > 0);
        }

        [Fact]
        public void Grass_DoesNotGrowUnderWater()
        {
            var map = CreateBox(5, 8, 20, 24);
            for (int x = 4; x <= 9; x++) Put(map, x, 25, TileType.DirtWithGrass);
            for (int x = 5; x <= 8; x++) Put(map, x, 24, TileType.Water);
            map.grass.TallGrassChance = 1;

            map.grass.GrowGrass(1);

            Assert.Equal((int)TileType.Dirt, map.GetTileAt(6, 25).TileId);
            Assert.Equal((int)TileType.Air, map.GetTileAt(6, 24).TileId);
            Assert.Equal(Full, WaterAt(map, 6, 24));
        }

        [Fact]
        public void IsUnderwater_FollowsTheSurface()
        {
            var map = CreateBox(5, 5, 20, 24);
            map.water.SetWater(map.GetTileAt(5, 24), Full / 2);
            float x = 5.5f * Global.TileSize;

            Assert.False(map.IsUnderwater(new Vector2(x, 24.4f * Global.TileSize)));
            Assert.True(map.IsUnderwater(new Vector2(x, 24.6f * Global.TileSize)));
            Assert.False(map.IsUnderwater(new Vector2(x, 25.5f * Global.TileSize)));
        }

        [Fact]
        public void WaterBesideAnUnloadedChunk_WaitsForItToLoad()
        {
            var map = CreateBox(28, 37, 20, 29);
            var right = map.Chunks[1];
            map.Chunks[1] = null;
            for (int x = 28; x <= 31; x++) Put(map, x, 29, TileType.Water);
            Settle(map);
            Assert.Equal(4L * Full, Total(map));

            map.Chunks[1] = right;
            map.water.WakeChunk(1);
            Settle(map);

            Assert.True(WaterAt(map, 36, 29) > 0);
            Assert.Equal(4L * Full, Total(map));
        }

        /// <summary>Copies a generated world into a map, as the game does.</summary>
        internal static Map.Map CreateMap(WorldGenContext world)
        {
            var map = TestHelper.CreateTestMap(world.Width / Global.ChunkSize, world.Height / Global.ChunkSize);
            for (int x = 0; x < world.Width; x++)
            {
                for (int y = 0; y < world.Height; y++)
                {
                    int index = map.GlobalToChunkIndex(x, y), local = Map.Map.GlobalToLocalIndex(x, y);
                    map.Chunks[index].Tiles[local] = new CollisionTile(Global.ReferenceTiles[world.Tiles[x, y]], x, y, local, y * world.Width + x)
                    {
                        ChunkId = index + 1,
                        Water = world.Water[x, y],
                        IsLava = world.Lava[x, y]
                    };
                }
            }
            return map;
        }

        [Theory]
        [InlineData(4321)]
        [InlineData(555)]
        public void GeneratedWorld_HasLakesThatStayAtRest(int seed)
        {
            var world = WorldGenerator.Generate(
                new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                WorldGenerator.CreateDefaultPasses());
            int onSurface = 0, inCaves = 0;
            for (int x = 0; x < world.Width; x++)
            {
                for (int y = 0; y < world.Height; y++)
                {
                    if (world.Water[x, y] == 0 || world.Lava[x, y]) continue;
                    Assert.Equal((int)TileType.Air, world.Tiles[x, y]);
                    if (y < world.Surface[x]) onSurface++;
                    else inCaves++;
                }
            }
            Assert.True(onSurface > 500, $"{onSurface} tiles of surface lakes");
            Assert.True(inCaves > 2000, $"{inCaves} tiles of cave lakes");

            var map = CreateMap(world);
            Assert.True(WorldDecorator.AddSlopes(map, new Random(seed)) > 0);
            Assert.True(WorldDecorator.AddCaveSlopes(map, new Random(seed)) > 0);
            Assert.Contains(map.Chunks.SelectMany(chunk => chunk.Tiles), tile => tile.IsSlope && tile.SlopeRotation >= 2 && tile.Water > 0);
            // stone as well, because lava next to water would turn into it
            var before = map.Chunks.SelectMany(chunk => chunk.Tiles.Select(tile => (tile.Water, tile.IsLava, tile.TileId))).ToArray();
            for (int i = 0; i < map.Chunks.Length; i++) map.water.WakeChunk(i);
            Assert.True(map.water.AwakeCount > 0);

            map.water.Step();

            Assert.Equal(before, map.Chunks.SelectMany(chunk => chunk.Tiles.Select(tile => (tile.Water, tile.IsLava, tile.TileId))));
            Assert.Equal(0, map.water.AwakeCount);
        }
    }
}
