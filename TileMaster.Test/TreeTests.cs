using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class TreeTests
    {
        private const int GroundY = 45;
        private const int MiddleX = 48;

        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap(3, 2);
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, GroundY, TileType.DirtWithGrass);
            return map;
        }

        private static void Set(Map.Map map, int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        private static int Count(Map.Map map, TileType type) =>
            map.Chunks.Sum(c => c.Tiles.Count(t => t.TileId == (int)type));

        public static IEnumerable<object[]> Shapes() => Enum.GetValues<TreeShape>().Select(s => new object[] { s });

        [Theory]
        [MemberData(nameof(Shapes))]
        public void Blueprint_IsOneConnectedPiece_AboveGround(TreeShape shape)
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var tree = TreeBlueprint.Create(shape, new Random(seed));
                var all = new HashSet<Point>(tree.Wood);
                Assert.False(all.Overlaps(tree.Leaves));
                all.UnionWith(tree.Leaves);

                Assert.Contains(new Point(0, 0), tree.Wood);
                Assert.NotEmpty(tree.Leaves);
                Assert.All(all, p => Assert.True(p.Y <= 0));
                Assert.All(tree.Leaves, p => Assert.True(p.Y <= -TreeBlueprint.Clearance));
                // Mushrooms are lower: they have to fit in the caves
                if (shape == TreeShape.Mushroom) Assert.InRange(tree.Height, 5, 14);
                else if (shape == TreeShape.Giant) Assert.InRange(tree.Height, 40, TreeBlueprint.MaxGiantHeight);
                else Assert.InRange(tree.Height, 8, 30);

                var reached = new HashSet<Point> { new Point(0, 0) };
                var queue = new Queue<Point>(reached);
                while (queue.Count > 0)
                {
                    var p = queue.Dequeue();
                    foreach (var n in new[] { new Point(p.X + 1, p.Y), new Point(p.X - 1, p.Y), new Point(p.X, p.Y + 1), new Point(p.X, p.Y - 1) })
                        if (all.Contains(n) && reached.Add(n)) queue.Enqueue(n);
                }
                Assert.True(reached.Count == all.Count, $"{shape} seed {seed}: {all.Count - reached.Count} loose tiles");
            }
        }

        [Fact]
        public void GrowTree_PlantsOnTheGroundBesideThePlayer()
        {
            var map = CreateMap();
            var tile = map.GetTileAt(MiddleX, GroundY - 3);

            Assert.True(FeatureGenerator.GrowTree(map, tile.ChunkId, tile.GlobalId, new Random(1)));

            Assert.Equal((int)TileType.TreeTrunk, map.GetTileAt(MiddleX + 3, GroundY - 1).TileId);
            Assert.True(Count(map, TileType.TreeLeaf) > 0);
            Assert.Equal(map.TilesWide, Count(map, TileType.DirtWithGrass));
        }

        [Fact]
        public void GrowTree_FailsWithoutSoilOrRoom()
        {
            var map = CreateMap();
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, GroundY - 7, TileType.Stone);
            Assert.False(FeatureGenerator.PlantTree(map, MiddleX, GroundY - 1, new Random(1)));

            for (int x = 0; x < map.TilesWide; x++)
            {
                Set(map, x, GroundY - 7, TileType.Air);
                Set(map, x, GroundY, TileType.Stone);
            }
            Assert.False(FeatureGenerator.PlantTree(map, MiddleX, GroundY - 1, new Random(1)));
            Assert.Equal(0, Count(map, TileType.TreeTrunk));
        }

        [Fact]
        public void PlantTree_DoesNotGrowInsideAnotherTrunk()
        {
            var map = CreateMap();
            Assert.True(FeatureGenerator.PlantTree(map, MiddleX, GroundY - 1, new Random(1)));
            Assert.False(FeatureGenerator.PlantTree(map, MiddleX, GroundY - 1, new Random(2)));
        }

        [Fact]
        public void PlantTrees_CoversTheSurface_ButKeepsTheSpawnClear()
        {
            var map = TestHelper.CreateTestMap(12, 2);
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, GroundY, TileType.DirtWithGrass);

            int planted = WorldDecorator.PlantTrees(map, new Random(3));

            Assert.InRange(planted, 5, map.TilesWide / 9);
            for (int x = map.TilesWide / 2 - 2; x <= map.TilesWide / 2 + 2; x++)
                for (int y = 0; y < GroundY; y++) Assert.Equal((int)TileType.Air, map.GetTileAt(x, y).TileId);
        }

        [Fact]
        public void Trees_DoNotBlockMovement()
        {
            var map = CreateMap();
            Assert.True(FeatureGenerator.PlantTree(map, MiddleX, GroundY - 1, new Random(1)));

            var tree = map.Chunks.SelectMany(c => c.Tiles)
                .Where(t => t.TileId == (int)TileType.TreeLeaf || t.TileId == (int)TileType.TreeTrunk).ToList();
            Assert.NotEmpty(tree);
            Assert.All(tree, t => Assert.False(t.IsSolid || t.IsOccupied));
        }

        [Fact]
        public void Autotile_RemovingATile_UpdatesItsSurroundings()
        {
            var map = CreateMap();
            for (int x = 10; x <= 12; x++)
                for (int y = 10; y <= 12; y++) Set(map, x, y, TileType.TreeLeaf);
            map.UpdateModifiedTiles();
            Assert.Equal(0, TreeAutotile.ComputeLeafKey(map, 11, 11));
            var before = map.GetTileAt(11, 11).SourceRectangle;

            map.SetTileAsAir(map.GetTileAt(11, 10));
            map.UpdateModifiedTiles();

            Assert.Equal(1, TreeAutotile.ComputeLeafKey(map, 11, 11)); // open above
            Assert.NotEqual(before, map.GetTileAt(11, 11).SourceRectangle);
        }

        [Fact]
        public void Autotile_WoodTouchingLeaves_HasLeavesBehindIt_UntilRemoved()
        {
            var map = CreateMap();
            Set(map, 10, 11, TileType.TreeTrunk);
            Set(map, 10, 10, TileType.TreeLeaf);
            map.UpdateModifiedTiles();
            var wood = map.GetTileAt(10, 11);
            Assert.NotNull(wood.UnderlaySourceRectangle);

            map.SetTileAsAir(wood);
            map.UpdateModifiedTiles();
            Assert.Null(wood.UnderlaySourceRectangle);
        }
    }
}
