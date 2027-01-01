using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class GeodeTests
    {
        private static WorldGenContext Generate(int seed, int widthChunks = 48, int heightChunks = 24) => WorldGenerator.Generate(
            new WorldGenContext(seed, widthChunks * Global.ChunkSize, heightChunks * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
            WorldGenerator.CreateDefaultPasses());

        /// <summary>The air connected to a tile, water included.</summary>
        private static HashSet<(int X, int Y)> FindAir(WorldGenContext world, int x, int y)
        {
            var air = new HashSet<(int X, int Y)> { (x, y) };
            var queue = new Queue<(int X, int Y)>(air);
            while (queue.TryDequeue(out var tile))
            {
                foreach (var next in new[] { (X: tile.X + 1, tile.Y), (X: tile.X - 1, tile.Y), (tile.X, Y: tile.Y + 1), (tile.X, Y: tile.Y - 1) })
                {
                    if (world.Contains(next.X, next.Y) && world.Tiles[next.X, next.Y] == (int)TileType.Air && air.Add(next)) queue.Enqueue(next);
                }
            }
            return air;
        }

        /// <summary>The inside of a geode, from the water at its bottom.</summary>
        private static HashSet<(int X, int Y)> FindInside(WorldGenContext world, Geode geode)
        {
            int y = geode.Y + geode.RadiusY;
            while (world.Tiles[geode.X, y] != (int)TileType.Air) y--;
            return FindAir(world, geode.X, y);
        }

        [Theory]
        [InlineData(1, 48, 24)]
        [InlineData(4321, 48, 24)]
        [InlineData(73210455, 48, 24)]
        [InlineData(99999999, 48, 24)]
        [InlineData(7, 72, 32)]
        [InlineData(8, 96, 48)]
        public void NewWorlds_HaveAGeodeOfEachColor(int seed, int width, int height)
        {
            var world = Generate(seed, width, height);
            Assert.All(Geode.Colors, color => Assert.Contains(world.Geodes, geode => geode.Block == color));
            Assert.All(world.Geodes, geode =>
            {
                // The corners of a screen of 1920 x 1080, seen from its middle
                Assert.True(geode.Contains(geode.X + 60, geode.Y + 34) && geode.Contains(geode.X - 60, geode.Y - 34), $"{geode}");
                Assert.True(geode.Y - geode.RadiusY > world.RockLevel && geode.Y + geode.RadiusY < world.LavaLevel, $"{geode}");
            });
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        [InlineData(5)]
        public void Geodes_AreSealed_InAThickShellOfOneColor(int seed)
        {
            var world = Generate(seed);
            Assert.All(world.Geodes, geode =>
            {
                var inside = FindInside(world, geode);
                Assert.All(inside, tile =>
                {
                    Assert.True(geode.Contains(tile.X, tile.Y, -4), $"{geode} is open at {tile}");
                    Assert.False(world.Lava[tile.X, tile.Y]);
                });

                for (int x = geode.X - geode.RadiusX; x <= geode.X + geode.RadiusX; x++)
                    for (int y = geode.Y - geode.RadiusY; y <= geode.Y + geode.RadiusY; y++)
                    {
                        if (!geode.Contains(x, y)) continue;
                        Assert.Equal((int)geode.Block, world.Walls[x, y]);
                        if (world.Tiles[x, y] != (int)geode.Block) Assert.Contains((x, y), inside);
                    }
            });
        }

        [Theory]
        [InlineData(200)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Geodes_HaveAPoolUnderAPlatform_AndIslandsOverIt(int seed)
        {
            var world = Generate(seed);
            Assert.All(world.Geodes, geode =>
            {
                var inside = FindInside(world, geode);
                var water = inside.Where(tile => world.Water[tile.X, tile.Y] > 0).ToList();
                int platform = geode.Y + geode.RadiusY / 3;
                Assert.True(water.Count > geode.RadiusX * 4, $"{geode} has {water.Count} water");
                Assert.All(water, tile => Assert.True(tile.Y > platform + 3, $"{geode} has water at {tile}"));

                // A gap leads down through the platform, which is otherwise whole
                int open = Enumerable.Range(geode.X - geode.RadiusX, geode.RadiusX * 2 + 1).Count(x => world.Tiles[x, platform + 2] == (int)TileType.Air);
                Assert.InRange(open, 4, 8);

                // Pieces of quartz with nothing around them
                var islands = new HashSet<(int X, int Y)>();
                int count = 0;
                for (int x = geode.X - geode.RadiusX; x <= geode.X + geode.RadiusX; x++)
                    for (int y = geode.Y - geode.RadiusY; y < platform - 3; y++)
                    {
                        if (!inside.Contains((x, y - 1)) || world.Tiles[x, y] != (int)geode.Block || islands.Contains((x, y))) continue;
                        var piece = new HashSet<(int X, int Y)> { (x, y) };
                        var queue = new Queue<(int X, int Y)>(piece);
                        while (piece.Count < 200 && queue.TryDequeue(out var tile))
                        {
                            foreach (var next in new[] { (X: tile.X + 1, tile.Y), (X: tile.X - 1, tile.Y), (tile.X, Y: tile.Y + 1), (tile.X, Y: tile.Y - 1) })
                            {
                                if (world.Tiles[next.X, next.Y] == (int)geode.Block && piece.Add(next)) queue.Enqueue(next);
                            }
                        }
                        if (piece.Count >= 200) continue; // the shell
                        islands.UnionWith(piece);
                        count++;
                    }
                Assert.InRange(count, 4, 8);
            });
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Geodes_HaveRoomForMobsOffTheScreen_WhenThePlayerIsInTheMiddle(int seed)
        {
            const int ScreenHalf = 60, ScreenMargin = 3;
            var world = Generate(seed);
            Assert.All(world.Geodes, geode =>
            {
                var inside = FindInside(world, geode);
                foreach (int side in new[] { -1, 1 })
                {
                    int places = inside.Count(tile => (tile.X - geode.X) * side > ScreenHalf + ScreenMargin && world.Water[tile.X, tile.Y] == 0
                        && world.Tiles[tile.X, tile.Y + 1] == (int)geode.Block && inside.Contains((tile.X, tile.Y - 1)));
                    Assert.True(places >= 8, $"{geode} has {places} places on side {side}");
                }
            });
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Geodes_AreJaggedInside(int seed)
        {
            var world = Generate(seed);
            Assert.All(world.Geodes, geode =>
            {
                var inside = FindInside(world, geode);
                int First(int x, int from, int step)
                {
                    while (!inside.Contains((x, from))) from += step;
                    return from;
                }

                // A smooth ellipse goes up or down a tile at a time around the middle
                int ceiling = 0, bottom = 0;
                for (int x = geode.X - geode.RadiusX / 2; x < geode.X + geode.RadiusX / 2; x++)
                {
                    if (Math.Abs(First(x, geode.Y - geode.RadiusY, 1) - First(x + 1, geode.Y - geode.RadiusY, 1)) >= 3) ceiling++;
                    if (Math.Abs(First(x, geode.Y + geode.RadiusY, -1) - First(x + 1, geode.Y + geode.RadiusY, -1)) >= 3) bottom++;
                }
                Assert.True(ceiling >= 8 && bottom >= 8, $"{geode}: {ceiling} at the ceiling, {bottom} at the bottom");
            });
        }

        [Fact]
        public void Geodes_AreFoundAsTheBiome_InAnyColor_ButNotFromTheRockAroundThem()
        {
            var world = Generate(4321);
            var map = WaterTests.CreateMap(world);
            Assert.All(world.Geodes, geode =>
            {
                int y = geode.Y;
                while (map.GetTileAt(geode.X, y + 1).TileId == (int)TileType.Air) y++;
                Assert.Equal(Biome.Geode, BiomeFinder.GetBiome(map, geode.X, y));
                Assert.Null(BiomeFinder.GetSurfaceBiome(map, geode.X, y));
                Assert.NotEqual(Biome.Geode, BiomeFinder.GetBiome(map, geode.X - geode.RadiusX - BiomeFinder.HalfWidth, geode.Y));
            });
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        public void Geodes_AreTheBiome_UpToTheirEdges(int seed)
        {
            var world = Generate(seed);
            var map = WaterTests.CreateMap(world);
            TestHelper.CopyWalls(world, map);
            Assert.All(world.Geodes, geode =>
            {
                var inside = FindInside(world, geode);
                int wrong = inside.Count(tile => BiomeFinder.GetBiome(map, tile.X, tile.Y) != Biome.Geode);
                Assert.True(wrong == 0, $"{geode}: {wrong} of {inside.Count} open tiles are not the biome");
            });
        }

        [Fact]
        public void QuartzWalls_ComeBeforeTheBlocksAround_ButOnlyInTheCaves()
        {
            const int X = 50, Y = 50;
            var map = TestHelper.CreateTestMap(6, 6, 0);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = 0; y < map.TilesHigh; y++)
                {
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Stone;
                    tile.IsOccupied = tile.IsSolid = true;
                    // The colors count together
                    if (x <= X) map.GetBackgroundTileAt(x, y).TileId = (int)Geode.Colors[(x + y) % Geode.Colors.Length];
                }
            map.GroundLevel = Y - 60;
            Assert.NotEqual(Layer.Surface, map.GetLayer(Y));
            Assert.Equal(Biome.Geode, BiomeFinder.GetBiome(map, X, Y));
            Assert.Null(BiomeFinder.GetBiome(map, X + 1, Y));

            // A missing wall changes nothing
            map.GetBackgroundTileAt(X - 1, Y).TileId = (int)TileType.Air;
            Assert.Equal(Biome.Geode, BiomeFinder.GetBiome(map, X - 1, Y));

            map.GroundLevel = Y;
            Assert.Equal(Layer.Surface, map.GetLayer(Y));
            Assert.Null(BiomeFinder.GetBiome(map, X, Y));
        }

        [Fact]
        public void Tunnels_GoAroundGeodes_AndArrive()
        {
            for (int seed = 0; seed < 200; seed++)
            {
                var world = new WorldGenContext(seed, 400, 300, 0, 0);
                var geode = new Geode(200, 150, 50, 38, TileType.Quartz);
                world.Geodes.Add(geode);

                // Straight through the middle, and to a target inside
                Brush.Tunnel(world, 80, 150, 320, 150, 1.7f, 3f, seed, world.Carve);
                Brush.Tunnel(world, 200, 20, 200, 150, 1.7f, 3f, seed, world.Carve);

                Assert.True(world.Caves[320, 150]);
                var queue = new Queue<(int X, int Y)>(new[] { (80, 150) });
                var visited = new HashSet<(int X, int Y)>(queue);
                while (queue.TryDequeue(out var tile))
                {
                    Assert.False(geode.Contains(tile.X, tile.Y, Geode.Rind));
                    foreach (var next in new[] { (X: tile.X + 1, tile.Y), (X: tile.X - 1, tile.Y), (tile.X, Y: tile.Y + 1), (tile.X, Y: tile.Y - 1) })
                    {
                        if (world.Contains(next.X, next.Y) && world.Caves[next.X, next.Y] && visited.Add(next)) queue.Enqueue(next);
                    }
                }
                Assert.Contains((320, 150), visited);
            }
        }

        [Theory]
        [InlineData(TileType.Quartz, Items.Quartz)]
        [InlineData(TileType.Amethyst, Items.Amethyst)]
        [InlineData(TileType.Citrine, Items.Citrine)]
        public void Quartz_GivesItself_AndSoundsLikeRock(TileType block, Items item)
        {
            var map = TestHelper.CreateTestMap();
            var tile = map.GetTileAt(10, 10);
            map.SetTile(tile, (int)block);
            var pickaxe = Global.ReferenceItems.First(i => i.Name.EndsWith("Pickaxe"));

            Assert.Equal((int)item, Assert.Single(TestHelper.Mine(map, tile, pickaxe)).Id);
            Assert.Equal(Sound.MineRock, SoundManager.GetHitSound((int)block));
        }
    }
}
