using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;
using Xunit.Abstractions;

namespace TileMaster.Test
{
    public class DungeonTests
    {
        private readonly ITestOutputHelper _output;

        public DungeonTests(ITestOutputHelper output) => _output = output;

        private static WorldGenContext Generate(int seed, int widthChunks = 48, int heightChunks = 24) => WorldGenerator.Generate(
            new WorldGenContext(seed, widthChunks * Global.ChunkSize, heightChunks * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
            WorldGenerator.CreateDefaultPasses());

        private static IEnumerable<DungeonPrefab> AllPrefabs()
        {
            var prefabs = new List<DungeonPrefab>(DungeonPrefab.Rooms);
            for (int length = 2; length <= 24; length++) prefabs.Add(DungeonPrefab.Corridor(length));
            for (int length = 2; length <= 24; length++) prefabs.Add(DungeonPrefab.Shaft(length));
            for (int drop = 1; drop <= 12; drop++) prefabs.Add(DungeonPrefab.Stairs(drop));
            return prefabs.Concat(prefabs.Select(prefab => prefab.Mirror()).ToList());
        }

        private static IEnumerable<(int X, int Y)> GetNeighbours(int x, int y) => new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) };

        private static bool IsBrick(WorldGenContext world, int x, int y) => world.Tiles[x, y] == (int)TileType.DungeonBrick;
        private static bool IsPlatform(WorldGenContext world, int x, int y) => world.Tiles[x, y] == (int)TileType.WoodenPlatform;

        /// <summary>All that can be reached from the middle of a dungeon without breaking its brick, also through any other block.</summary>
        private static HashSet<(int X, int Y)> FindInside(WorldGenContext world, Dungeon dungeon)
        {
            var hall = dungeon.Rooms[0];
            var inside = new HashSet<(int X, int Y)> { (hall.Left + 1, hall.Top + 1) };
            var queue = new Queue<(int X, int Y)>(inside);
            while (queue.TryDequeue(out var tile))
            {
                foreach (var next in GetNeighbours(tile.X, tile.Y))
                {
                    if (world.Contains(next.X, next.Y) && !IsBrick(world, next.X, next.Y) && inside.Add(next)) queue.Enqueue(next);
                }
            }
            return inside;
        }

        [Fact]
        public void Prefabs_AreClosedButForTheirOpenings_AndStandOnTheirFloor()
        {
            TestHelper.Initialize();
            foreach (var prefab in AllPrefabs())
            {
                string name = $"{prefab.Name} {prefab.Width}x{prefab.Height}";
                Assert.True(prefab.Rows.All(row => row.Length == prefab.Width), name);
                Assert.All(prefab.Rows, row => Assert.True("#<".Contains(row[0]) && "#>".Contains(row[^1]), name));
                Assert.True(prefab.Rows[0].All("#^".Contains) && prefab.Rows[^1].All("#v".Contains), name);
                Assert.True(prefab.Openings.Count > 0, name);
                Assert.Equal(prefab.Openings.Count * DungeonOpening.Size, string.Concat(prefab.Rows).Count("<>^v".Contains));

                foreach (var opening in prefab.Openings)
                {
                    if (opening.Side is DungeonSide.Left or DungeonSide.Right)
                    {
                        Assert.All(Enumerable.Range(opening.Y, DungeonOpening.Size), y => Assert.Contains(prefab.Rows[y][opening.X], "<>"));
                        int inner = opening.Side == DungeonSide.Left ? 1 : prefab.Width - 2, below = opening.Y + DungeonOpening.Size;
                        Assert.True(prefab.Rows[below][opening.X] == '#' && (prefab.Width == 2 || "#=v".Contains(prefab.Rows[below][inner])), name);
                    }
                    else Assert.Equal(DungeonOpening.Size, prefab.Rows[opening.Y].Substring(opening.X, DungeonOpening.Size).Count("^v".Contains));
                }

                for (int y = 0; y < prefab.Height; y++)
                {
                    int x = prefab.Rows[y].IndexOf('C');
                    if (x < 0 || prefab.Rows[y - 1][x] == 'C') continue;
                    Assert.True(prefab.Rows[y].Substring(x, 2) == "CC" && prefab.Rows[y + 1].Substring(x, 2) == "CC" && prefab.Rows[y + 2].Substring(x, 2) == "##", name);
                }
            }
        }

        [Theory]
        [InlineData(1, 48, 24)]
        [InlineData(4321, 48, 24)]
        [InlineData(73210455, 48, 24)]
        [InlineData(99999999, 48, 24)]
        [InlineData(5, 48, 24)]
        [InlineData(6, 48, 24)]
        [InlineData(7, 72, 32)]
        [InlineData(8, 96, 48)]
        public void NewWorlds_HaveASealedDungeon_OfManyRooms(int seed, int width, int height)
        {
            var world = Generate(seed, width, height);
            Assert.NotEmpty(world.Dungeons);
            foreach (var dungeon in world.Dungeons)
            {
                Draw(world, dungeon);
                _output.WriteLine($"{dungeon.Rooms.Count} rooms, {dungeon.Rooms.Select(room => room.Prefab.Name).Distinct().Count()} kinds, {dungeon.Chests.Count} chests, {dungeon.RadiusX} x {dungeon.RadiusY}");
                Assert.True(dungeon.Rooms.Count >= 12, $"only {dungeon.Rooms.Count} rooms");
                Assert.True(dungeon.Rooms.Select(room => room.Prefab.Name).Distinct().Count() >= 6);
                Assert.NotEmpty(dungeon.Chests);
                Assert.All(dungeon.Rooms, room => Assert.True(!room.Prefab.IsPassage || room.Used.Count >= 2));

                var inside = FindInside(world, dungeon);
                foreach (var (x, y) in inside)
                {
                    Assert.True(dungeon.Contains(x, y), $"{dungeon} is open at {x}, {y}");
                    Assert.Equal((int)TileType.DungeonBrick, world.Walls[x, y]);
                    Assert.True(world.Tiles[x, y] is (int)TileType.Air or (int)TileType.WoodenPlatform);
                    Assert.Equal(0, world.Water[x, y]);
                }

                // Every room is part of it, and thick walls are around all of them
                Assert.All(dungeon.Rooms, room => Assert.Contains(inside, tile => room.Area.Contains(tile.X, tile.Y)));
                foreach (var (x, y) in inside)
                    for (int nearX = x - DungeonPlanner.Shell; nearX <= x + DungeonPlanner.Shell; nearX++)
                        for (int nearY = y - DungeonPlanner.Shell; nearY <= y + DungeonPlanner.Shell; nearY++)
                            Assert.True(IsBrick(world, nearX, nearY) || inside.Contains((nearX, nearY)), $"thin wall at {nearX}, {nearY}");
            }
        }

        /// <summary>
        /// Walks, falls and jumps like the player, who is 3 tiles high and jumps a bit higher than 3. Up and down, so that there is always a way back.
        /// </summary>
        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        [InlineData(5)]
        public void EveryRoom_CanBeReachedOnFoot_FromAnyOther(int seed)
        {
            var world = Generate(seed);
            foreach (var dungeon in world.Dungeons)
            {
                bool IsFree(int x, int y) => Enumerable.Range(0, 3).All(up => !IsBrick(world, x, y - up) && !IsBrick(world, x + 1, y - up));
                bool IsHeld(int x, int y) => IsBrick(world, x, y + 1) || IsBrick(world, x + 1, y + 1) || IsPlatform(world, x, y + 1) || IsPlatform(world, x + 1, y + 1);

                HashSet<(int X, int Y)> Walk((int X, int Y) start)
                {
                    var reached = new HashSet<(int X, int Y)> { start };
                    var queue = new Queue<(int X, int Y)>(reached);
                    void Go(int x, int y) { if (reached.Add((x, y))) queue.Enqueue((x, y)); }
                    while (queue.TryDequeue(out var feet))
                    {
                        // Down, also through platforms, and to the sides, also over the edge
                        for (int side = -1; side <= 1; side++)
                        {
                            for (int y = feet.Y; IsFree(feet.X + side, y); y++)
                            {
                                if (!IsHeld(feet.X + side, y) || (side == 0 && y == feet.Y)) continue;
                                Go(feet.X + side, y);
                                break;
                            }
                        }
                        // Up, and a bit to a side at the top
                        for (int up = 1; up <= 3 && IsFree(feet.X, feet.Y - up); up++)
                        {
                            for (int side = -1; side <= 1; side++)
                                if (IsFree(feet.X + side, feet.Y - up) && IsHeld(feet.X + side, feet.Y - up)) Go(feet.X + side, feet.Y - up);
                        }
                    }
                    return reached;
                }

                (int X, int Y) FindPlace(DungeonRoom room)
                {
                    for (int y = room.Area.Bottom - 2; ; y--)
                        for (int x = room.Left + 1; x < room.Area.Right - 2; x++)
                            if (IsFree(x, y) && IsHeld(x, y)) return (x, y);
                }

                var fromHall = Walk(FindPlace(dungeon.Rooms[0]));
                Assert.All(dungeon.Rooms, room =>
                {
                    Assert.Contains(FindPlace(room), fromHall);
                    // Any place of the hall is linked to all the others
                    Assert.Contains(FindPlace(dungeon.Rooms[0]), Walk(FindPlace(room)));
                });
            }
        }

        [Fact]
        public void Dungeons_AreNeverTheSame_ButForTheSameSeed()
        {
            static string Describe(int seed)
            {
                var dungeon = new Dungeon(200, 100, 110, 55);
                DungeonPlanner.AddRooms(dungeon, new Random(seed));
                return string.Join(", ", dungeon.Rooms.Select(room => $"{room.Prefab.Name} {room.Area}"));
            }
            var layouts = Enumerable.Range(0, 200).Select(Describe).ToList();

            Assert.Equal(layouts.Count, layouts.Distinct().Count());
            Assert.Equal(layouts[7], Describe(7));
        }

        [Theory]
        [InlineData(Items.CopperPickaxe, false)]
        [InlineData(Items.BronzePickaxe, false)]
        [InlineData(Items.IronPickaxe, true)]
        [InlineData(Items.VoidPickaxe, true)]
        public void Brick_NeedsAnIronPickaxe(Items pickaxe, bool breaks)
        {
            var map = TestHelper.CreateTestMap();
            var tile = map.GetTileAt(20, 20);
            map.SetTile(tile, (int)TileType.DungeonBrick);

            var dropped = TestHelper.Mine(map, tile, Global.ReferenceItems[(int)pickaxe]);

            Assert.Equal(breaks ? 1 : 0, dropped.Count(item => item.Id == (int)Items.DungeonBrick));
            Assert.Equal(!breaks, tile.IsSolid);
        }

        [Fact]
        public void Brick_WithstandsBombs()
        {
            TestHelper.Initialize();
            int needed = Global.ReferenceTiles[(int)TileType.DungeonBrick].RequiredToolPower;
            Assert.All(Global.ReferenceItems.Where(item => item.Explosive != null), bomb => Assert.True(bomb.Explosive.MiningPower < needed, bomb.Name));
        }

        [Fact]
        public void BiomeFinder_KnowsTheRooms_ByTheirBackground()
        {
            var map = TestHelper.CreateTestMap(4, 4, groundLevel: -100);
            foreach (var wall in map.Chunks.SelectMany(chunk => chunk.BackgroundTiles)) wall.TileId = (int)TileType.DungeonBrick;
            Assert.Equal(Biome.Dungeon, BiomeFinder.GetBiome(map, 60, 60));
        }

        /// <summary>It waits for its own.</summary>
        [Theory]
        [InlineData(TileType.Stone, true)]
        [InlineData(TileType.DungeonBrick, false)]
        public void MobsFromElsewhere_DontAppearInIt(TileType wall, bool appears)
        {
            const int GroundRow = 60;
            var map = TestHelper.CreateTestMap(6, 4, -100);
            var bat = Data.DataLoader.LoadMobs(Global.ReferenceItems).Single(mob => mob.Id == (int)Mobs.CaveBat);
            var screen = new Rectangle(80 * 16, 45 * 16, 32 * 16, 20 * 16);
            var persistence = new Rectangle(50 * 16, 25 * 16, 92 * 16, 60 * 16);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundRow; y < map.TilesHigh; y++) map.SetTile(map.GetTileAt(x, y), (int)TileType.Stone);
            foreach (var tile in map.Chunks.SelectMany(chunk => chunk.Tiles)) tile.SetColor(20, 20, 20);
            foreach (var background in map.Chunks.SelectMany(chunk => chunk.BackgroundTiles)) background.TileId = (int)wall;
            var mobs = new MobManager(map, null, null, new Random(1));

            Assert.Equal(appears, Enumerable.Range(0, 40).Any(_ => mobs.TryFindSpawnPosition(bat, screen, persistence, out Vector2 _)));
        }

        /// <summary>A map with the blocks of a world, as it is when the structures are built.</summary>
        private static (Map.Map Map, Dungeon Dungeon) BuildMap(int seed)
        {
            var world = Generate(seed);
            var map = TestHelper.CreateTestMap(48, 24, Global.GroundLevel);
            for (int x = 0; x < world.Width; x++)
            {
                for (int y = 0; y < world.Height; y++)
                {
                    var tile = map.GetTileAt(x, y);
                    var type = Global.ReferenceTiles[world.Tiles[x, y]];
                    (tile.TileId, tile.IsSolid, tile.IsOccupied) = (type.TileId, type.IsSolid, type.IsOccupied);
                }
            }
            TestHelper.CopyWalls(world, map);
            return (map, world.Dungeons[0]);
        }

        [Fact]
        public void Dungeon_IsFurnished_AndItsStairsAreSmooth()
        {
            var (map, dungeon) = BuildMap(4321);
            StructureGenerator.FurnishDungeons(map, new Random(1), new[] { dungeon });
            var built = StructureGenerator.GenerateUnderground(map, new Random(1));
            WorldDecorator.AddCaveSlopes(map, new Random(1), buildings: StructureGenerator.GetReservedAreas(built));

            Assert.All(dungeon.Chests, place =>
            {
                var chest = map.GetTileAt(place.X, place.Y);
                Assert.Equal("Chest", chest.PlacedItem?.Name);
                Assert.Contains(map.containers.GetContainer(chest.ContainerId!.Value).Items.Values, slot => slot != null);
                Assert.True(map.GetTileAt(place.X, place.Y + 2) is { IsSolid: true, IsSlope: false } && map.GetTileAt(place.X + 1, place.Y + 2) is { IsSolid: true, IsSlope: false });
            });
            int lights = dungeon.Lights.Count(place => map.GetTileAt(place.X, place.Y).PlacedItem?.IsLightSource == true);
            Assert.InRange(lights, 1, dungeon.Lights.Count - 1);

            // The other buildings keep out of it
            Assert.All(built, building => Assert.DoesNotContain(dungeon.Rooms, room => room.Area.Intersects(building.Area)));

            Assert.All(dungeon.Rooms.Where(room => room.Prefab.Name == "Stairs"), room =>
            {
                int slopes = 0;
                for (int x = room.Left; x < room.Area.Right; x++)
                    for (int y = room.Top; y < room.Area.Bottom; y++)
                        if (map.GetTileAt(x, y).IsSlope && !map.GetTileAt(x, y - 1).IsSolid) slopes++;
                Assert.Equal(room.Prefab.Height - DungeonOpening.Size - 2, slopes);
            });
        }

        private void Draw(WorldGenContext world, Dungeon dungeon)
        {
            for (int y = dungeon.Y - dungeon.RadiusY; y <= dungeon.Y + dungeon.RadiusY; y++)
            {
                _output.WriteLine(string.Concat(Enumerable.Range(dungeon.X - dungeon.RadiusX, 2 * dungeon.RadiusX + 1).Select(x =>
                    dungeon.Chests.Contains(new Point(x, y)) ? 'C' : (TileType)world.Tiles[x, y] switch
                    {
                        TileType.DungeonBrick => '#',
                        TileType.WoodenPlatform => '=',
                        TileType.Air => ' ',
                        _ => ':'
                    })));
            }
        }
    }
}
