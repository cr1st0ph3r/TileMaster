using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;
using Xunit.Abstractions;

namespace TileMaster.Test
{
    /// <summary>The traps of new worlds.</summary>
    public class TrapGeneratorTests
    {
        private readonly ITestOutputHelper _output;

        public TrapGeneratorTests(ITestOutputHelper output) => _output = output;

        [Theory]
        [InlineData(4321)]
        [InlineData(7)]
        public void Traps_AreInTheCavesAndTheDungeon_AndWork(int seed)
        {
            TestHelper.Initialize();
            var world = WorldGenerator.Generate(new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel), WorldGenerator.CreateDefaultPasses());
            var map = TestHelper.CreateTestMap(48, 24, Global.GroundLevel);
            map.TracksChanges = false;
            for (int x = 0; x < world.Width; x++)
            {
                for (int y = 0; y < world.Height; y++)
                {
                    if (world.Tiles[x, y] != (int)TileType.Air) map.SetTile(map.GetTileAt(x, y), world.Tiles[x, y]);
                }
            }

            var traps = TrapGenerator.Generate(map, new Random(seed), world.Dungeons);

            var rooms = world.Dungeons.SelectMany(dungeon => dungeon.Rooms).ToList();
            var inRooms = traps.Where(trap => rooms.Any(room => room.Area.Contains(trap.Plate))).ToList();
            foreach (var group in traps.GroupBy(trap => map.GetLayer(trap.Plate.Y))) _output.WriteLine($"{group.Key}: {group.Count()}");
            _output.WriteLine($"Dungeon: {inRooms.Count} in {rooms.Count} rooms. From above: {traps.Count(trap => trap.Plate.X == trap.Trap.X)}");

            foreach (var group in traps.GroupBy(trap => (trap.Type, InDungeon: inRooms.Contains(trap)))) _output.WriteLine($"{group.Key}: {group.Count()}");

            Assert.NotEmpty(inRooms);
            foreach (var type in new[] { TileType.DartTrap, TileType.BoulderTrap, TileType.ExplosiveTrap })
            {
                Assert.Contains(traps.Except(inRooms), trap => trap.Type == type);
                Assert.Contains(inRooms, trap => trap.Type == type);
            }
            Assert.DoesNotContain(inRooms, trap => world.Dungeons.Any(dungeon => dungeon.Rooms[0].Area.Contains(trap.Plate)));
            foreach (var layer in new[] { Layer.Caverns, Layer.Underground, Layer.Underworld })
            {
                Assert.InRange(traps.Count(trap => map.GetLayer(trap.Plate.Y) == layer), 5, 150);
            }
            Assert.DoesNotContain(traps, trap => map.GetLayer(trap.Plate.Y) < Layer.Caverns);

            var shots = new List<(Point Trap, Point Direction)>();
            var fuses = new List<Point>();
            int boulders = 0;
            map.wiring.FuseLit += fuses.Add;
            map.wiring.BoulderReleased += _ => boulders++;
            map.wiring.DartShot += (trap, direction) => shots.Add((trap, direction));
            Assert.All(traps, trap =>
            {
                Assert.Equal((int)TileType.PressurePlate, map.GetTileAt(trap.Plate.X, trap.Plate.Y).TileId);
                Assert.True(map.GetTileAt(trap.Plate.X, trap.Plate.Y + 1) is { IsSolid: true, IsSlope: false });

                Assert.Equal((int)trap.Type, map.GetTileAt(trap.Trap.X, trap.Trap.Y).TileId);

                shots.Clear();
                fuses.Clear();
                boulders = 0;
                map.wiring.Signal(trap.Plate);

                // Each plate has its own trap
                Assert.Equal(trap.Type == TileType.BoulderTrap ? 1 : 0, boulders);
                Assert.Equal(trap.Type == TileType.ExplosiveTrap ? new[] { trap.Trap } : Array.Empty<Point>(), fuses);
                if (trap.Type != TileType.DartTrap)
                {
                    Assert.Empty(shots);
                    return;
                }
                // It aims at who stands on the plate
                Assert.All(shots, shot => Assert.Equal(trap.Trap, shot.Trap));
                var aim = new Point(Math.Sign(trap.Plate.X - trap.Trap.X), trap.Plate.X == trap.Trap.X ? 1 : 0);
                Assert.Contains((trap.Trap, aim), shots);
            });
        }

        [Fact]
        public void SameSeed_GivesTheSameTraps()
        {
            List<GeneratedTrap> Generate()
            {
                var map = TestHelper.CreateTestMap(16, 16, 40);
                map.TracksChanges = false;
                for (int x = 0; x < map.TilesWide; x++)
                {
                    for (int y = 60; y < map.TilesHigh; y++)
                    {
                        // Caves as wide as a room, over each other
                        if (y % 16 < 8 || x % 30 < 4) map.SetTile(map.GetTileAt(x, y), (int)TileType.Stone);
                    }
                }
                return TrapGenerator.Generate(map, new Random(5), Array.Empty<Dungeon>());
            }

            var traps = Generate();
            Assert.NotEmpty(traps);
            Assert.Equal(traps, Generate());
        }
    }
}
