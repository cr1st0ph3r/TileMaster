using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Levers, and the doors that signals open. The floor is at row 20, with a lever at column 20 and a door at column 23.</summary>
    public class LeverTests
    {
        private const int Floor = 20;
        private const int LeverX = 20;
        private const int DoorX = 23;
        private static readonly Point Lever = new Point(LeverX, Floor - 1);

        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly PlayerActions _actions;
        private readonly List<Point> _pulled = new();

        public LeverTests()
        {
            _actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, new List<Mob>()), new BombManager(_map, _player, new List<Mob>()));
            _map.wiring.LeverPulled += _pulled.Add;
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(At(x, Floor), (int)TileType.Stone);
            _player.Teleport(new Vector2(LeverX - 2, Floor) * Global.TileSize - new Vector2(0, 42));
            _player.UpdateGridPosition(_map);
            Assert.True(Place(Items.Lever, LeverX, Floor - 1));
        }

        private CollisionTile At(int x, int y) => _map.GetTileAt(x, y);

        private bool Place(Items item, int x, int y) => _map.PlaceItem(At(x, y).ChunkId, At(x, y).GlobalId, Global.ReferenceItems[(int)item]);

        private void Lay(WireColor color, int fromX, int toX, int y)
        {
            for (int x = fromX; x <= toX; x++) Assert.True(_map.wiring.Lay(new Point(x, y), color));
        }

        private bool IsClosed(int top = Floor - 3, int x = DoorX)
        {
            var parts = Enumerable.Range(top, 3).Select(y => At(x, y).IsOccupied).Distinct().ToList();
            return Assert.Single(parts); // never only a part of it
        }

        private void RightClick(Point place) =>
            Assert.Null(_actions.Interact(new MapCursor(_map, (place.ToVector2() + new Vector2(0.5f)) * Global.TileSize)));

        [Fact]
        public void RightClick_PullsTheLever_AndOpensAndClosesTheDoor()
        {
            Place(Items.WoodenDoor, DoorX, Floor - 1);
            Lay(WireColor.Red, LeverX, DoorX, Floor - 1);
            Assert.True(IsClosed());

            RightClick(Lever);
            Assert.False(IsClosed());
            Assert.True(At(LeverX, Floor - 1).IsLeverPulled);

            RightClick(Lever);
            Assert.True(IsClosed());
            Assert.False(At(LeverX, Floor - 1).IsLeverPulled);
            Assert.Equal(new[] { Lever, Lever }, _pulled);
        }

        [Fact]
        public void Lever_OutOfReach_DoesNothing()
        {
            _player.Teleport(new Vector2(50, Floor - 3) * Global.TileSize);
            _player.UpdateGridPosition(_map);
            RightClick(Lever);
            Assert.Empty(_pulled);
        }

        [Fact]
        public void Door_ReactsOnce_HoweverManyWiresReachIt()
        {
            Place(Items.WoodenDoor, DoorX, Floor - 1);
            Lay(WireColor.Red, LeverX, DoorX, Floor - 1);
            Lay(WireColor.Blue, LeverX, DoorX, Floor - 1);
            _map.wiring.Lay(new Point(DoorX, Floor - 2), WireColor.Red);

            _map.wiring.Pull(Lever);

            Assert.False(IsClosed());
        }

        [Fact]
        public void Door_WithoutAWire_StaysClosed()
        {
            Place(Items.WoodenDoor, DoorX, Floor - 1);
            Lay(WireColor.Red, LeverX, DoorX - 1, Floor - 1);
            _map.wiring.Pull(Lever);
            Assert.True(IsClosed());
        }

        [Fact]
        public void Door_DoesNotCloseOnSomeone()
        {
            Place(Items.WoodenDoor, DoorX, Floor - 1);
            Lay(WireColor.Red, LeverX, DoorX, Floor - 1);
            _map.wiring.Pull(Lever);
            _map.falling.IsAreaInUse = _ => true;
            _map.wiring.Pull(Lever);
            Assert.False(IsClosed());
        }

        /// <summary>It is at the edge of what is loaded, and would be half open when the rest is back.</summary>
        [Fact]
        public void Door_ThatIsOnlyLoadedInPart_StaysAsItIs()
        {
            int ground = Global.ChunkSize + 1, top = ground - 3;
            _map.SetTile(At(DoorX, ground), (int)TileType.Stone);
            Assert.True(Place(Items.WoodenDoor, DoorX, top));
            for (int y = Floor; y <= top; y++) _map.wiring.Lay(new Point(DoorX, y), WireColor.Red);
            Lay(WireColor.Red, LeverX, DoorX, Floor - 1);
            var below = _map.Chunks[2];

            _map.Chunks[2] = null;
            _map.wiring.Pull(Lever);
            _map.Chunks[2] = below;
            Assert.True(IsClosed(top));

            _map.wiring.Pull(Lever);
            Assert.False(IsClosed(top));
        }

        [Fact]
        public void Plate_OpensADoor()
        {
            Place(Items.WoodenDoor, DoorX, Floor - 1);
            _map.SetTile(At(DoorX + 3, Floor - 1), (int)TileType.PressurePlate);
            Lay(WireColor.Green, DoorX, DoorX + 3, Floor - 1);
            _player.Teleport(new Vector2(DoorX + 3, Floor) * Global.TileSize - new Vector2(0, _player.GetRectangle().Height));

            _map.wiring.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)), new[] { _player });

            Assert.False(IsClosed());
        }

        [Fact]
        public void Lever_SetsOffATrap()
        {
            int shots = 0;
            _map.wiring.DartShot += (_, _) => shots++;
            _map.SetTile(At(LeverX + 2, 10), (int)TileType.DartTrap);
            for (int y = 10; y < Floor; y++) _map.wiring.Lay(new Point(LeverX, y), WireColor.Red);
            Lay(WireColor.Red, LeverX + 1, LeverX + 2, 10);
            _map.wiring.Pull(Lever);
            Assert.Equal(4, shots);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Lever_IsTheSameAfterReloading(bool isPulled)
        {
            if (isPulled) _map.wiring.Pull(Lever);

            var tile = Reload(SaveDataManager.SerializeChunk(_map.Chunks[0]));

            Assert.True(tile.PlacedItem.IsLever);
            Assert.Equal(isPulled, tile.IsLeverPulled);
        }

        /// <summary>Those saves end after the wires.</summary>
        [Fact]
        public void Save_FromBeforeTheLevers_StillLoads()
        {
            Lay(WireColor.Red, LeverX, LeverX, Floor - 1);
            var tile = Reload(SaveDataManager.SerializeChunk(_map.Chunks[0])[..^sizeof(ushort)]);
            Assert.True(WiringManager.HasWire(tile, WireColor.Red));
            Assert.False(tile.IsLeverPulled);
        }

        private CollisionTile Reload(byte[] bytes) =>
            SaveDataManager.DeserializeChunk(bytes, 1, _map.ChunksPerRow).Tiles[(Floor - 1) * Global.ChunkSize + LeverX];

        [Fact]
        public void Lever_ThatIsPlacedAgain_IsNotPulled()
        {
            _map.wiring.Pull(Lever);
            Assert.True(_map.RemovePlacedItem(Lever.X, Lever.Y));
            Assert.True(Place(Items.Lever, Lever.X, Lever.Y));
            Assert.False(At(Lever.X, Lever.Y).IsLeverPulled);
        }
    }
}
