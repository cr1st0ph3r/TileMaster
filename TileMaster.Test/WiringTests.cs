using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Wires, pliers, pressure plates and the traps they set off. The floor is at row 20, two blocks thick.</summary>
    public class WiringTests
    {
        private const int Floor = 20;
        private const int X = 23;

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly TestPlayer _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly ProjectileManager _projectiles;
        private readonly PlayerActions _actions;
        private readonly List<string> _messages = new();
        private readonly List<(Point Trap, Point Direction)> _shots = new();
        private readonly List<Point> _pressed = new();

        public WiringTests()
        {
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _projectiles = new ProjectileManager(_map, _player, _mobs.Mobs);
            _actions = new PlayerActions(_map, _player, _projectiles, new BombManager(_map, _player, _mobs.Mobs));
            _map.Notified += (message, _, _) => _messages.Add(message);
            _map.wiring.DartShot += (trap, direction) => _shots.Add((trap, direction));
            _map.wiring.PlatePressed += _pressed.Add;
            for (int x = 0; x < _map.TilesWide; x++)
            {
                Set(x, Floor, TileType.Stone);
                Set(x, Floor + 1, TileType.Stone);
            }
            // Away from the plates
            StandOn(X - 3);
            StandOn(X - 3); // now that its height is known
        }

        /// <summary>Has a hitbox without a texture.</summary>
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static GameTime Step(double seconds = 1 / 60.0) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private TileType TypeAt(int x, int y) => (TileType)_map.GetTileAt(x, y).TileId;

        private MapCursor At(int x, int y) => new MapCursor(_map, new Vector2(x + 0.5f, y + 0.5f) * Global.TileSize);

        private void Select(Items item, int quantity = 1) => _player.ActionBar[0] = new InventoryItem(Get(item), quantity);

        private void Use(int x, int y)
        {
            _player.UseCooldown = 0;
            _actions.UseItem(At(x, y), 0, false, true);
        }

        private bool Cut(int x, int y)
        {
            _player.UseCooldown = 0;
            return _actions.CutWire(At(x, y), 0);
        }

        private void Lay(WireColor color, params (int X, int Y)[] places)
        {
            foreach (var (x, y) in places) Assert.True(_map.wiring.Lay(new Point(x, y), color));
        }

        private void StandOn(int x)
        {
            _player.Teleport(new Vector2(x * Global.TileSize, Floor * Global.TileSize - _player.GetRectangle().Height));
            _player.UpdateGridPosition(_map);
        }

        private void Update(double seconds = 1 / 60.0) => _map.wiring.Update(Step(seconds), _mobs.Mobs.Prepend<Entity.Entity>(_player));

        private Mob SpawnZombie(Vector2 position) => _mobs.Spawn(DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie], position);

        [Fact]
        public void Signal_FollowsOneColor_AndStopsWhereItIsCut()
        {
            Set(30, 10, TileType.DartTrap);
            for (int x = 20; x <= 30; x++) Lay(WireColor.Red, (x, 10));

            _map.wiring.Signal(new Point(20, 10));
            Assert.Equal(4, _shots.Count);
            Assert.All(_shots, shot => Assert.Equal(new Point(30, 10), shot.Trap));

            _shots.Clear();
            Update(WiringManager.TrapCooldown + 0.1);
            Assert.True(_map.wiring.Cut(new Point(25, 10), WireColor.Red));
            Assert.False(_map.wiring.Cut(new Point(25, 10), WireColor.Red));
            // Another color doesn't close the gap
            Lay(WireColor.Blue, (24, 10), (25, 10), (26, 10));
            _map.wiring.Signal(new Point(20, 10));
            Assert.Empty(_shots);

            Lay(WireColor.Red, (25, 10));
            _map.wiring.Signal(new Point(20, 10));
            Assert.Equal(4, _shots.Count);
        }

        [Fact]
        public void Signal_StartsInEveryColorOfItsTile_AndSetsOffATrapOnce()
        {
            Set(21, 10, TileType.DartTrap);
            Set(20, 11, TileType.DartTrap);
            Lay(WireColor.Green, (20, 10), (21, 10));
            Lay(WireColor.Brown, (20, 10), (21, 10), (20, 11));

            _map.wiring.Signal(new Point(20, 10));

            Assert.Equal(2, _shots.Select(shot => shot.Trap).Distinct().Count());
            Assert.Equal(_shots.Count, _shots.Distinct().Count());
        }

        [Fact]
        public void AllTenColors_FitInATile_WithoutTouching()
        {
            Assert.Equal(10, WiringManager.Colors.Count);
            foreach (var color in WiringManager.Colors) Lay(color, (20, 10));
            Assert.All(WiringManager.Colors, color => Assert.False(_map.wiring.Lay(new Point(20, 10), color)));

            _map.wiring.Cut(new Point(20, 10), WireColor.White);
            Assert.All(WiringManager.Colors, color => Assert.Equal(color != WireColor.White, WiringManager.HasWire(_map.GetTileAt(20, 10), color)));
        }

        [Fact]
        public void Wires_StayWhenTheBlockChanges_AndAreSaved()
        {
            Lay(WireColor.Red, (5, Floor), (6, 3));
            Lay(WireColor.Brown, (5, Floor));
            Set(5, Floor, TileType.Air);
            var chunk = _map.Chunks[0];
            Assert.True(chunk.HasBeenModified);

            var loaded = SaveDataManager.DeserializeChunk(SaveDataManager.SerializeChunk(chunk), 1, _map.ChunksPerRow);

            Assert.Equal(chunk.Tiles.Select(tile => tile.Wires), loaded.Tiles.Select(tile => tile.Wires));
            Assert.Equal(2, loaded.Tiles.Count(tile => tile.Wires != 0));
        }

        [Fact]
        public void PlatesAndTraps_AreSaved()
        {
            Set(5, Floor - 1, TileType.PressurePlate);
            Set(6, 3, TileType.DartTrap);

            var loaded = SaveDataManager.DeserializeChunk(SaveDataManager.SerializeChunk(_map.Chunks[0]), 1, _map.ChunksPerRow);

            var plate = loaded.Tiles[(Floor - 1) * Global.ChunkSize + 5];
            Assert.Equal(((int)TileType.PressurePlate, false, false), (plate.TileId, plate.IsSolid, plate.IsOccupied));
            Assert.Equal((int)TileType.DartTrap, loaded.Tiles[3 * Global.ChunkSize + 6].TileId);
        }

        /// <summary>Those saves end after the closed doors, without the wires and the levers.</summary>
        [Fact]
        public void Save_FromBeforeTheWires_StillLoads()
        {
            var bytes = SaveDataManager.SerializeChunk(_map.Chunks[0]);

            var loaded = SaveDataManager.DeserializeChunk(bytes[..^(2 * sizeof(ushort))], 1, _map.ChunksPerRow);

            Assert.All(loaded.Tiles, tile => Assert.Equal(0, tile.Wires));
            Assert.Equal((int)TileType.Stone, loaded.Tiles[Floor * Global.ChunkSize].TileId);
        }

        [Fact]
        public void Plate_SetsOffTheTrap_OnceForEachStep()
        {
            Set(X, Floor - 1, TileType.PressurePlate);
            Set(X + 1, Floor - 1, TileType.DartTrap);
            Lay(WireColor.Cyan, (X, Floor - 1), (X + 1, Floor - 1));
            Update();
            Assert.Empty(_pressed);

            StandOn(X);
            for (int i = 0; i < 200; i++) Update();
            Assert.Equal(new Point(X, Floor - 1), Assert.Single(_pressed));
            // Its fourth side is on the floor
            Assert.Equal(3, _shots.Count);

            StandOn(X - 3);
            Update();
            StandOn(X);
            Update();
            Assert.Equal(2, _pressed.Count);
            Assert.Equal(6, _shots.Count);
        }

        /// <summary>The player doesn't stop right at the floor but a pixel further down.</summary>
        [Fact]
        public void Plate_IsPressed_ByThePlayerWhoCameToRestOnIt()
        {
            Set(X, Floor - 1, TileType.PressurePlate);
            StandOn(X);
            _player.Teleport(_player.GetPosition() + new Vector2(0, 1));

            Update();

            Assert.Single(_pressed);
        }

        [Fact]
        public void Plate_IsNotPressed_ByWhoJumpsOverIt()
        {
            Set(X, Floor - 1, TileType.PressurePlate);
            StandOn(X);
            _player.Teleport(_player.GetPosition() - new Vector2(0, WiringManager.PlateHeight));

            Update();

            Assert.Empty(_pressed);
        }

        [Fact]
        public void Plate_IsPressedByMobs()
        {
            Set(X, Floor - 1, TileType.PressurePlate);
            var zombie = SpawnZombie(Vector2.Zero);
            zombie.Teleport(new Vector2(X * Global.TileSize, Floor * Global.TileSize - zombie.GetRectangle().Height));

            Update();

            Assert.Single(_pressed);
        }

        [Fact]
        public void Trap_NeedsSomeTimeBetweenTwoShots()
        {
            Set(21, 10, TileType.DartTrap);
            Lay(WireColor.Red, (20, 10), (21, 10));

            _map.wiring.Signal(new Point(20, 10));
            Update(WiringManager.TrapCooldown / 2);
            _map.wiring.Signal(new Point(20, 10));
            Assert.Equal(4, _shots.Count);

            Update(WiringManager.TrapCooldown / 2 + 0.01);
            _map.wiring.Signal(new Point(20, 10));
            Assert.Equal(8, _shots.Count);
        }

        [Fact]
        public void Trap_OnlyShootsOutOfItsOpenSides()
        {
            Set(21, 10, TileType.DartTrap);
            foreach (var (x, y) in new[] { (22, 10), (21, 9), (21, 11) }) Set(x, y, TileType.Stone);
            Lay(WireColor.Red, (20, 10), (21, 10));

            _map.wiring.Signal(new Point(20, 10));

            Assert.Equal((new Point(21, 10), new Point(-1, 0)), Assert.Single(_shots));
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, 0)]
        [InlineData(Difficulty.Easy, 10)]
        [InlineData(Difficulty.Normal, 20)]
        [InlineData(Difficulty.Hard, 30)]
        public void Dart_HurtsThePlayer_AsTheDifficultySays(Difficulty difficulty, int damage)
        {
            _projectiles.Difficulty = difficulty;
            int health = _player.Health;

            _projectiles.ShootDart(new Point(X + 6, Floor - 2), new Point(-1, 0));
            for (int i = 0; i < 60; i++) _projectiles.Update(Step());

            Assert.Equal(health - damage, _player.Health);
        }

        [Fact]
        public void Dart_HurtsMobs_ButThePlayerLearnsNothingFromIt()
        {
            _projectiles.Difficulty = Difficulty.Peaceful;
            var zombie = SpawnZombie(Vector2.Zero);
            zombie.Teleport(new Vector2(X * Global.TileSize, Floor * Global.TileSize - zombie.GetRectangle().Height));
            int health = zombie.Health;

            _projectiles.ShootDart(new Point(X + 6, Floor - 2), new Point(-1, 0));
            for (int i = 0; i < 60; i++) _projectiles.Update(Step());

            Assert.True(zombie.Health < health);
            Assert.False(zombie.WasAttacked);
            Assert.Empty(_projectiles.Projectiles);
        }

        [Theory]
        [InlineData(TileType.DartTrap, 1)]
        [InlineData(TileType.PiercingDartTrap, 2)]
        public void Dart_OfAPiercingTrap_GoesThroughEveryone_ForHalfTheDamage(TileType trap, int expectedHits)
        {
            _map.wiring.DartShot += _projectiles.ShootDart;
            var hurt = new List<(Entity.Entity Who, int Damage)>();
            var zombies = new[] { X, X + 3 }.Select(x =>
            {
                var zombie = SpawnZombie(Vector2.Zero);
                zombie.Teleport(new Vector2(x * Global.TileSize, Floor * Global.TileSize - zombie.GetRectangle().Height));
                zombie.Damaged += (who, damage) => hurt.Add((who, damage));
                return zombie;
            }).ToList();
            _player.Damaged += (who, damage) => hurt.Add((who, damage));
            Set(X - 6, Floor - 2, TileType.Stone); // behind the player
            Set(X + 7, Floor - 2, trap);
            Lay(WireColor.Red, (X + 8, Floor - 2), (X + 7, Floor - 2));

            _map.wiring.Signal(new Point(X + 8, Floor - 2));
            for (int i = 0; i < 90; i++) _projectiles.Update(Step());

            // From the closest to the furthest, and nobody twice. The player is the last
            int full = WiringManager.GetDartDamage(_map.GetLayer(Floor - 2)) - zombies[0].Defense;
            if (expectedHits == 1)
            {
                Assert.Equal(new (Entity.Entity, int)[] { (zombies[1], full) }, hurt);
            }
            else
            {
                int half = WiringManager.GetDartDamage(_map.GetLayer(Floor - 2)) / 2;
                Assert.Equal(new (Entity.Entity, int)[] { (zombies[1], half - zombies[1].Defense), (zombies[0], half - zombies[0].Defense), (_player, half) }, hurt);
            }
            Assert.DoesNotContain(_projectiles.Projectiles, dart => dart.GetPosition().Y > (Floor - 2) * Global.TileSize && dart.GetPosition().Y < (Floor - 1) * Global.TileSize && dart.GetPosition().X < X * Global.TileSize);
        }

        [Fact]
        public void PiercingDart_StopsAtABlock()
        {
            _map.wiring.DartShot += _projectiles.ShootDart;
            Set(X + 7, Floor - 2, TileType.PiercingDartTrap);
            Set(X, Floor - 2, TileType.Stone);
            Lay(WireColor.Red, (X + 8, Floor - 2), (X + 7, Floor - 2));
            int health = _player.Health;
            _map.wiring.Signal(new Point(X + 8, Floor - 2));
            for (int i = 0; i < 90; i++) _projectiles.Update(Step());
            Assert.Equal(health, _player.Health);
        }

        [Fact]
        public void Darts_AreWorseFurtherDown()
        {
            Assert.True(WiringManager.GetDartDamage(Layer.Caverns) < WiringManager.GetDartDamage(Layer.Underground));
            Assert.True(WiringManager.GetDartDamage(Layer.Underground) < WiringManager.GetDartDamage(Layer.Underworld));
        }

        [Fact]
        public void Plate_IsPlacedOnAFlatFloor_AndFallsWithIt()
        {
            Select(Items.PressurePlate, 5);
            Use(X, Floor - 3);
            Assert.Equal(TileType.Air, TypeAt(X, Floor - 3));
            Assert.Contains(_messages, message => message.Contains("flat top"));

            Use(X, Floor - 1);
            Use(X + 1, Floor); // on the block itself
            Assert.Equal((TileType.PressurePlate, TileType.PressurePlate), (TypeAt(X, Floor - 1), TypeAt(X + 1, Floor - 1)));
            Assert.Equal(3, _player.ActionBar[0].Quantity);

            _messages.Clear();
            Use(X, Floor - 1);
            Assert.Empty(_messages);

            TestHelper.Mine(_map, _map.GetTileAt(X, Floor), Get(Items.IronPickaxe));
            _map.HammerTile(_map.GetTileAt(X + 1, Floor));
            Assert.Equal((TileType.Air, TileType.Air), (TypeAt(X, Floor - 1), TypeAt(X + 1, Floor - 1)));
            Assert.Equal(2, _map.UpdateModifiedTiles().Where(drop => drop.Item.Id == (int)Items.PressurePlate).Sum(drop => drop.Quantity));
        }

        [Fact]
        public void PlateAndTrap_GiveThemselvesWhenMined()
        {
            Set(X, Floor - 1, TileType.PressurePlate);
            Set(X + 1, Floor - 1, TileType.DartTrap);
            Assert.Equal(Get(Items.PressurePlate), Assert.Single(TestHelper.Mine(_map, _map.GetTileAt(X, Floor - 1), Get(Items.IronPickaxe))));
            Assert.Equal(Get(Items.DartTrap), Assert.Single(TestHelper.Mine(_map, _map.GetTileAt(X + 1, Floor - 1), Get(Items.IronPickaxe))));
        }

        [Fact]
        public void NothingIsPlacedOverAPlate()
        {
            Set(X, Floor - 1, TileType.PressurePlate);
            var tile = _map.GetTileAt(X, Floor - 1);
            Assert.False(_map.PlaceTile(tile.ChunkId, tile.GlobalId, (int)TileType.Stone));
            Assert.False(_map.PlaceItem(tile.ChunkId, tile.GlobalId, Get(Items.Torch)));
            Assert.Equal(TileType.PressurePlate, TypeAt(X, Floor - 1));
        }

        [Fact]
        public void Traps_AreNotPlacedInTheBackground()
        {
            Select(Items.DartTrap);
            _player.UseCooldown = 0;
            _actions.UseItem(At(X, Floor - 1), 0, true, true);

            Assert.Equal((int)TileType.Air, _map.GetBackgroundTileAt(X, Floor - 1).TileId);
            Assert.NotNull(_player.ActionBar[0]);
            Assert.Contains(_messages, message => message.Contains("background"));
        }

        [Fact]
        public void Pliers_LayAndCutWireOfTheChosenColor()
        {
            Select(Items.Pliers);
            Use(X, Floor);
            Assert.Equal(0, _map.GetTileAt(X, Floor).Wires);
            Assert.Contains("You have no wire left.", _messages);

            _player.Inventory[3] = new InventoryItem(Get(Items.Wire), 2);
            _actions.WireColor = WireColor.Purple;
            Use(X, Floor);
            Use(X, Floor); // already there, costs nothing
            Assert.True(WiringManager.HasWire(_map.GetTileAt(X, Floor), WireColor.Purple));
            Assert.Equal(1, _player.CountItem((int)Items.Wire));

            _actions.WireColor = WireColor.Red;
            Assert.False(Cut(X, Floor));
            _actions.WireColor = WireColor.Purple;
            Assert.True(Cut(X, Floor));
            Assert.Equal(0, _map.GetTileAt(X, Floor).Wires);
            Assert.Equal(2, _player.CountItem((int)Items.Wire));
        }

        [Fact]
        public void Pliers_DoNotReachFar()
        {
            Select(Items.Pliers);
            _player.Inventory[3] = new InventoryItem(Get(Items.Wire), 2);
            Lay(WireColor.Red, (60, 10));

            Use(61, 10);
            Assert.True(Cut(60, 10)); // it has a wire, so the button does nothing else

            Assert.Equal((1, 0), (_map.GetTileAt(60, 10).Wires, _map.GetTileAt(61, 10).Wires));
            Assert.Equal(2, _player.CountItem((int)Items.Wire));
        }

        [Fact]
        public void OnlyPliersCutWires()
        {
            Lay(WireColor.Red, (X, Floor));
            Select(Items.IronPickaxe);
            Assert.False(Cut(X, Floor));
        }

        [Fact]
        public void Pliers_AreNoticedWhereverThePlayerCarriesThem()
        {
            Assert.False(_player.HasPliers);
            var pliers = new InventoryItem(Get(Items.Pliers), 1);

            _player.Inventory[7] = pliers;
            Assert.True(_player.HasPliers);
            _player.Inventory[7] = null;
            _player.CursorItem = pliers;
            Assert.True(_player.HasPliers);
            _player.CursorItem = null;
            _player.ActionBar[9] = pliers;
            Assert.True(_player.HasPliers);
        }
    }
}
