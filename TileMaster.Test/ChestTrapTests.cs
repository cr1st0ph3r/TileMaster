using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;
using Xunit.Abstractions;

namespace TileMaster.Test
{
    /// <summary>Chests that send a signal when they are opened, and those of new worlds that are wired to a trap.</summary>
    public class ChestTrapTests
    {
        private const int Floor = 20;
        private const int ChestX = 20;

        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private readonly ITestOutputHelper _output;

        public ChestTrapTests(ITestOutputHelper output) => _output = output;

        private static Map.Map CreateRoom()
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, Floor), (int)TileType.Stone);
            Place(map, Items.Chest, ChestX, Floor - 2);
            return map;
        }

        private static void Place(Map.Map map, Items item, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            Assert.True(map.PlaceItem(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)item]));
        }

        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 0)]
        [InlineData(0, 1)]
        [InlineData(1, 1)]
        public void Opening_SendsASignal_FromAnyOfItsTiles(int x, int y)
        {
            var map = CreateRoom();
            var lit = new List<Point>();
            map.wiring.FuseLit += lit.Add;
            var from = new Point(ChestX + x, Floor - 2 + y);
            var trap = new Point(from.X, 10);
            map.SetTile(map.GetTileAt(trap.X, trap.Y), (int)TileType.ExplosiveTrap);
            for (int row = trap.Y; row <= from.Y; row++) map.wiring.Lay(new Point(from.X, row), WireColor.Blue);

            map.wiring.OpenChest(map.GetTileAt(ChestX, Floor - 2));

            Assert.Equal(new[] { trap }, lit);
        }

        [Fact]
        public void Opening_MovesADoorOnce_EachTime_HoweverManyOfItsTilesAreWired()
        {
            var map = CreateRoom();
            Place(map, Items.WoodenDoor, ChestX + 5, Floor - 1);
            for (int x = ChestX; x <= ChestX + 5; x++)
            {
                map.wiring.Lay(new Point(x, Floor - 1), WireColor.Red);
                map.wiring.Lay(new Point(x, Floor - 2), WireColor.Green);
            }
            bool IsClosed() => map.GetTileAt(ChestX + 5, Floor - 1).IsOccupied;
            var chest = map.GetTileAt(ChestX, Floor - 2);

            map.wiring.OpenChest(chest);
            Assert.False(IsClosed());
            map.wiring.OpenChest(chest);
            Assert.True(IsClosed());
        }

        [Fact]
        public void Signals_DoNothingToAChest_AndOneWithoutWiresSendsNone()
        {
            var map = CreateRoom();
            map.SetTile(map.GetTileAt(ChestX - 1, Floor - 1), (int)TileType.ExplosiveTrap);
            int lit = 0;
            map.wiring.FuseLit += _ => lit++;
            map.wiring.OpenChest(map.GetTileAt(ChestX, Floor - 2));
            Assert.Equal(0, lit);
            map.wiring.Lay(new Point(ChestX, Floor - 1), WireColor.Red);
            map.wiring.Lay(new Point(ChestX, Floor), WireColor.Red);
            map.wiring.Signal(new Point(ChestX, Floor));
            Assert.True(map.GetTileAt(ChestX, Floor - 2).PlacedItem.IsContainer);
        }

        [Theory]
        [InlineData(4321)]
        [InlineData(7)]
        [InlineData(99)]
        public void NewWorlds_HaveSomeTrappedChests_ThatWork(int seed)
        {
            TestHelper.Initialize();
            var world = WorldGenerator.Generate(new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel), WorldGenerator.CreateDefaultPasses());
            var map = TestHelper.CreateTestMap(48, 24, Global.GroundLevel);
            map.TracksChanges = false;
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++)
                    if (world.Tiles[x, y] != (int)TileType.Air) map.SetTile(map.GetTileAt(x, y), world.Tiles[x, y]);
            TestHelper.CopyWalls(world, map);
            var random = new Random(seed);
            var built = StructureGenerator.GenerateUnderground(map, random);
            StructureGenerator.GenerateUnderworld(map, random, world.UnderworldCaverns.Select(cavern => cavern.Bounds), built);
            StructureGenerator.FurnishDungeons(map, random, world.Dungeons);
            SecretDoorWirer.Generate(map, random, world.Dungeons);
            var chests = map.Chunks.SelectMany(chunk => chunk.Tiles).Where(tile => tile.PlacedItem?.IsContainer == true).ToList();

            var traps = TrapGenerator.TrapChests(map, random);
            TrapGenerator.Generate(map, random, world.Dungeons);

            bool IsInDungeon(Point place) => world.Dungeons.Any(dungeon => dungeon.Rooms.Concat(dungeon.Vaults.Select(vault => vault.Room)).Any(room => room.Area.Contains(place)));
            _output.WriteLine($"{traps.Count} of {chests.Count} chests, in dungeons {traps.Count(trap => IsInDungeon(trap.Chest))} of {chests.Count(chest => IsInDungeon(new Point(chest.X, chest.Y)))}");
            foreach (var group in traps.GroupBy(trap => (trap.Type, IsInDungeon(trap.Chest)))) _output.WriteLine($"{group.Key}: {group.Count()}");
            Assert.InRange(traps.Count, 1, chests.Count * 2 / 3);

            // Only its own trap, and nothing for the chests without one
            var fired = new HashSet<Point>();
            int boulders = 0;
            map.wiring.FuseLit += trap => fired.Add(trap);
            map.wiring.DartShot += (trap, _) => fired.Add(trap);
            map.wiring.BoulderReleased += _ => boulders++;
            foreach (var chest in chests)
            {
                fired.Clear();
                boulders = 0;
                map.wiring.OpenChest(chest);
                var trap = traps.SingleOrDefault(other => other.Chest == new Point(chest.X, chest.Y));
                Assert.Equal(trap?.Type == TileType.BoulderTrap ? 1 : 0, boulders);
                Assert.Equal(trap == null || trap.Type == TileType.BoulderTrap ? Array.Empty<Point>() : new[] { trap.Trap }, fired);
            }

            // Who stands right at the chest is dead, and the chest is still there with what it has
            var explosives = traps.Where(trap => trap.Type == TileType.ExplosiveTrap).ToList();
            foreach (var trap in explosives)
            {
                int side = trap.Trap.X > trap.Chest.X ? 2 : -1;
                var player = new TestPlayer();
                // It has no size before it is somewhere, and would end up in the floor, which protects it
                player.Teleport(Vector2.Zero);
                player.Teleport(new Vector2(trap.Chest.X + side, trap.Chest.Y + 2) * Global.TileSize - new Vector2(0, player.GetRectangle().Height));
                map.SetTile(map.GetTileAt(trap.Trap.X, trap.Trap.Y), (int)TileType.Air);
                new BombManager(map, player, new List<Mob>()).ExplodeTrap(trap.Trap);
                Assert.Equal(0, player.Health);
                map.UpdateModifiedTiles();
                var chest = map.GetTileAt(trap.Chest.X, trap.Chest.Y);
                Assert.True(chest.PlacedItem?.IsContainer);
                Assert.True(map.containers.HasItems(chest.ContainerId));
            }
        }
    }
}
