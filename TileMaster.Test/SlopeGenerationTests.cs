using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;
using TileMaster.Util;
using Xunit;

namespace TileMaster.Test
{
    public class SlopeGenerationTests
    {
        /// <summary>Builds a map whose surface in each column is given by a function.</summary>
        private static Map.Map CreateMap(int widthChunks, int heightChunks, Func<int, int> surface)
        {
            var map = TestHelper.CreateTestMap(widthChunks, heightChunks);
            for (int x = 0; x < Global.MapWidth; x++)
            {
                for (int y = surface(x); y < Global.MapHeight; y++)
                {
                    map.SetTile(map.GetTileAt(x, y), (int)(y == surface(x) ? TileType.DirtWithGrass : TileType.Dirt));
                    map.GetBackgroundTileAt(x, y).TileId = (int)TileType.Dirt;
                    map.ModifiedTiles.Clear();
                }
            }
            return map;
        }

        private static List<CollisionTile> Slopes(Map.Map map) =>
            map.Chunks.SelectMany(c => c.Tiles).Where(t => t.IsSlope).OrderBy(t => t.X).ToList();

        /// <summary>Runs with many seeds, because which stretches are smooth is random. Returns every distinct slope made.</summary>
        private static List<(int X, int Y, int Rotation)> SlopesOverManySeeds(Func<int, int> surface, Action<Map.Map>? prepare = null)
        {
            var found = new HashSet<(int, int, int)>();
            for (int seed = 0; seed < 12; seed++)
            {
                var map = CreateMap(2, 1, surface);
                prepare?.Invoke(map);
                WorldDecorator.AddSlopes(map, new Random(seed));
                foreach (var t in Slopes(map)) found.Add((t.X, t.Y, t.SlopeRotation));
            }
            return found.OrderBy(t => t).ToList();
        }

        [Fact]
        public void Steps_BecomeSlopesFacingTheRightWay()
        {
            // a hill: up at 20 and 23, down at 40
            var slopes = SlopesOverManySeeds(x => x < 20 ? 20 : x < 23 ? 19 : x < 40 ? 18 : 19);

            Assert.Equal(new[] { (20, 19, 0), (23, 18, 0), (39, 18, 1) }, slopes);
        }

        [Fact]
        public void CliffsAndNarrowBumps_StayBlocky()
        {
            Assert.Empty(SlopesOverManySeeds(x => x < 30 ? 20 : 18)); // two tiles high
            Assert.Empty(SlopesOverManySeeds(x => x == 30 ? 19 : 20)); // one tile wide
        }

        [Fact]
        public void BumpTwoTilesWide_IsNotASpike()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                var map = CreateMap(2, 1, x => x == 30 || x == 31 ? 19 : 20);
                WorldDecorator.AddSlopes(map, new Random(seed));
                Assert.True(Slopes(map).Count <= 1);
            }
        }

        [Fact]
        public void BlocksUnderAndNextToTrunks_StayFull()
        {
            static int Surface(int x) => x < 30 ? 20 : 19;
            foreach (var (x, y) in new[] { (30, 18), (29, 19) })
            {
                Assert.Empty(SlopesOverManySeeds(Surface, map => map.SetTile(map.GetTileAt(x, y), (int)TileType.TreeTrunk)));
            }
        }

        [Fact]
        public void Slopes_HaveNoWallBehind()
        {
            var map = CreateMap(8, 1, x => 25 - x / 20);
            Assert.True(WorldDecorator.AddSlopes(map, new Random(1)) > 0);

            Assert.All(Slopes(map), t => Assert.Equal((int)TileType.Air, map.GetBackgroundTileAt(t.X, t.Y).TileId));
        }

        [Fact]
        public void GeneratedWorlds_MixSlopesAndSteps()
        {
            var random = new Random(3);
            for (int world = 0; world < 3; world++)
            {
                int seed = random.Next(100000000);
                TestHelper.CreateTestMap(48, 1);
                Global.MapHeight = 24 * Global.ChunkSize;
                var terrain = MapGenerator.GenerateBackgroundMap(seed);
                var surface = Enumerable.Range(0, Global.MapWidth)
                    .Select(x => Enumerable.Range(0, Global.MapHeight).First(y => terrain[x, y] != (int)TileType.Air)).ToArray();

                // only the shape of the surface matters, so leave most of the depth out
                int top = surface.Min() - 5;
                int depth = (surface.Max() - top) / Global.ChunkSize + 1;
                var map = CreateMap(48, depth, x => surface[x] - top);

                int steps = Enumerable.Range(1, surface.Length - 1).Count(x => Math.Abs(surface[x] - surface[x - 1]) == 1);
                int slopes = WorldDecorator.AddSlopes(map, new Random(seed));

                Assert.Equal(slopes, Slopes(map).Count);
                Assert.InRange(slopes / (float)steps, 0.2f, 0.75f);
            }
        }
    }
}
