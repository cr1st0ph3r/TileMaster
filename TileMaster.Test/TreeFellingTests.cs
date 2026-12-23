using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class TreeFellingTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private readonly Map.Map _map = CreateMap();

        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap(3, 2);
            for (int x = 0; x < Global.MapWidth; x++) map.SetTile(map.GetTileAt(x, GroundY), (int)TileType.DirtWithGrass);
            return map;
        }

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private static List<Entity.Item> Mine(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            return map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock);
        }

        private static HashSet<Point> Find(Map.Map map, params TileType[] types) => map.Chunks.SelectMany(c => c.Tiles)
            .Where(t => types.Contains((TileType)t.TileId)).Select(t => new Point(t.X, t.Y)).ToHashSet();

        private static HashSet<Point> TreeTiles(Map.Map map) => Find(map, TileType.TreeTrunk, TileType.TreeLeaf);

        public static IEnumerable<object[]> Shapes() => Enum.GetValues<TreeShape>().Select(s => new object[] { s });

        [Theory]
        [MemberData(nameof(Shapes))]
        public void MiningTheBase_BringsDownTheWholeTree(TreeShape shape)
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var map = CreateMap();
                var tree = TreeBlueprint.Create(shape, new Random(seed));
                Assert.True(FeatureGenerator.TryPlant(map, X, GroundY - 1, tree));
                int wood = Find(map, TileType.TreeTrunk).Count;

                int logs = 0;
                for (int column = 0; column < tree.TrunkWidth; column++)
                {
                    // a wide trunk stands until both halves are cut
                    Assert.Contains(new Point(X + column, GroundY - 1), TreeTiles(map));
                    logs += Mine(map, X + column, GroundY - 1).Count(i => i.Name == "Wood");
                }

                Assert.True(TreeTiles(map).Count == 0, $"seed {seed}: {TreeTiles(map).Count} tiles left");
                logs += map.UpdateModifiedTiles().Where(f => f.Item.Name == "Wood").Sum(f => f.Quantity);
                Assert.InRange(logs, wood, wood * 3);
            }
        }

        [Theory]
        [MemberData(nameof(Shapes))]
        public void MiningTheGroundUnderIt_BringsDownTheTree(TreeShape shape)
        {
            var tree = TreeBlueprint.Create(shape, new Random(5));
            Assert.True(FeatureGenerator.TryPlant(_map, X, GroundY - 1, tree));

            for (int column = 0; column < tree.TrunkWidth; column++)
            {
                Mine(_map, X + column, GroundY); // only takes the grass off
                Assert.NotEmpty(TreeTiles(_map));
                Mine(_map, X + column, GroundY);
            }

            Assert.Empty(TreeTiles(_map));
        }

        [Fact]
        public void MiningHigherUp_LeavesTheTrunkBelow()
        {
            for (int y = GroundY - 8; y < GroundY; y++) Set(X, y, TileType.TreeTrunk);
            Set(X, GroundY - 9, TileType.TreeLeaf);

            Mine(_map, X, GroundY - 4);

            Assert.Equal(Enumerable.Range(1, 3).Select(i => new Point(X, GroundY - i)).ToHashSet(), TreeTiles(_map));
        }

        [Fact]
        public void TreesThatTouch_FallOneAtATime()
        {
            // Two trunks whose branches meet in the middle, under one long crown
            const int Left = X - 5, Right = X + 5;
            for (int y = GroundY - 8; y < GroundY; y++)
            {
                Set(Left, y, TileType.TreeTrunk);
                Set(Right, y, TileType.TreeTrunk);
            }
            for (int x = Left + 1; x < Right; x++) Set(x, GroundY - 5, TileType.TreeTrunk);
            for (int x = Left - 2; x <= Right + 2; x++) Set(x, GroundY - 9, TileType.TreeLeaf);

            Mine(_map, Left, GroundY - 1);

            var rest = TreeTiles(_map);
            Assert.All(rest, p => Assert.True(p.X >= X));
            for (int y = GroundY - 8; y < GroundY; y++) Assert.Contains(new Point(Right, y), rest);
            Assert.Contains(new Point(Right + 2, GroundY - 9), rest);
        }

        [Fact]
        public void FellingInAWood_NeverLeavesWoodInTheAir()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var map = CreateMap();
                var random = new Random(seed);
                var feet = new[] { X - 20, X - 10, X, X + 10, X + 20 }.Where(x => FeatureGenerator.PlantTree(map, x, GroundY - 1, random)).ToList();

                foreach (int foot in feet)
                {
                    var others = feet.Where(x => x > foot).ToList();
                    for (int x = foot; x <= foot + 1; x++)
                    {
                        if (map.GetTileAt(x, GroundY - 1).TileId == (int)TileType.TreeTrunk) Mine(map, x, GroundY - 1);
                    }

                    foreach (int other in others)
                        Assert.Equal((int)TileType.TreeTrunk, map.GetTileAt(other, GroundY - 1).TileId);

                    var wood = Find(map, TileType.TreeTrunk);
                    var reached = wood.Where(p => p.Y == GroundY - 1).ToHashSet();
                    var queue = new Queue<Point>(reached);
                    while (queue.Count > 0)
                    {
                        var p = queue.Dequeue();
                        foreach (var side in new[] { new Point(p.X, p.Y - 1), new Point(p.X, p.Y + 1), new Point(p.X - 1, p.Y), new Point(p.X + 1, p.Y) })
                        {
                            if (wood.Contains(side) && reached.Add(side)) queue.Enqueue(side);
                        }
                    }
                    Assert.True(reached.Count == wood.Count, $"seed {seed}, foot {foot}: {wood.Count - reached.Count} tiles in the air");
                }
                Assert.Empty(TreeTiles(map));
            }
        }

        [Fact]
        public void Trunks_SometimesDropOneSeed()
        {
            int seeds = 0;
            for (int i = 0; i < 2000; i++)
            {
                Set(X, 10, TileType.TreeTrunk);
                var drops = Mine(_map, X, 10);
                Assert.InRange(drops.Count(d => d.Name == "Wood"), 1, 3);
                Assert.InRange(drops.Count(d => d.Name == "Tree Seed"), 0, 1);
                seeds += drops.Count(d => d.Name == "Tree Seed");
            }
            Assert.InRange(seeds, 120, 290); // 10%, far beyond what chance would explain
        }

        [Fact]
        public void TorchOnAFelledTree_FallsToo()
        {
            for (int y = GroundY - 8; y < GroundY; y++) Set(X, y, TileType.TreeTrunk);
            var side = _map.GetTileAt(X + 1, GroundY - 5);
            Assert.True(_map.PlaceItem(side.ChunkId, side.GlobalId, Global.ReferenceItems[(int)Items.Torch]));
            _map.UpdateModifiedTiles();

            Mine(_map, X, GroundY - 1);

            Assert.Single(_map.UpdateModifiedTiles(), f => f.Item.Name == "Torch");
            Assert.Empty(_map.UpdateModifiedTiles());
        }
    }
}
