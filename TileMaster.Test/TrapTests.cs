using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The boulder and the explosive trap. Darts are in <see cref="WiringTests"/>. The floor is at row 30, two blocks thick.</summary>
    public class TrapTests
    {
        private const int Floor = 30;
        private const int X = 23;

        /// <summary>Has a hitbox without a texture.</summary>
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private readonly Map.Map _map = TestHelper.CreateTestMap(3, 3);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly BombManager _bombs;
        private readonly List<Point> _lit = new();
        private readonly List<Vector2> _explosions = new();
        private readonly List<Vector2> _crumbled = new();

        public TrapTests()
        {
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _bombs = new BombManager(_map, _player, _mobs.Mobs);
            _map.wiring.BoulderReleased += _bombs.DropBoulder;
            _map.wiring.TrapExploded += _bombs.ExplodeTrap;
            _map.wiring.FuseLit += _lit.Add;
            _bombs.Exploded += (center, _) => _explosions.Add(center);
            _bombs.Crumbled += _crumbled.Add;
            for (int x = 0; x < _map.TilesWide; x++)
            {
                Set(x, Floor, TileType.Stone);
                Set(x, Floor + 1, TileType.Stone);
            }
            StandAt(X);
        }

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private TileType TypeAt(int x, int y) => (TileType)_map.GetTileAt(x, y).TileId;

        private void StandAt(int x) => _player.Teleport(new Vector2(x, Floor) * Global.TileSize - new Vector2(0, 42));

        private Mob AddZombie(int x)
        {
            var mob = _mobs.Spawn(DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie], Vector2.Zero);
            mob.Teleport(new Vector2(x, Floor) * Global.TileSize - new Vector2(0, mob.GetRectangle().Height));
            return mob;
        }

        private void Signal(Point trap)
        {
            _map.wiring.Lay(trap, WireColor.Red);
            _map.wiring.Lay(trap + new Point(0, -1), WireColor.Red);
            _map.wiring.Signal(trap + new Point(0, -1));
        }

        private void Run(float seconds)
        {
            var step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));
            for (int i = 0; i < seconds * 60; i++)
            {
                _map.wiring.Update(step, Array.Empty<Entity.Entity>());
                _bombs.Update(step);
            }
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, 0)]
        [InlineData(Difficulty.Normal, 40)]
        [InlineData(Difficulty.Hard, 60)]
        public void Boulder_FallsOnThePlayer_Once_AndIsGone(Difficulty difficulty, int damage)
        {
            _bombs.Difficulty = difficulty;
            Set(X, Floor - 10, TileType.BoulderTrap);
            int health = _player.Health;

            Signal(new Point(X, Floor - 10));
            Assert.Equal(TileType.Air, TypeAt(X, Floor - 10));
            Assert.Single(_bombs.Thrown);
            Run(11);

            Assert.Equal(health - damage, _player.Health);
            Assert.Empty(_bombs.Thrown);
            Assert.Single(_crumbled);
        }

        [Theory]
        [InlineData(X - 12)]
        [InlineData(X + 12)]
        public void Boulder_RollsTowardsThePlayer(int playerX)
        {
            StandAt(playerX);
            Set(X, Floor - 10, TileType.BoulderTrap);
            int health = _player.Health;

            Signal(new Point(X, Floor - 10));
            Run(6);

            Assert.True(_player.Health < health);
        }

        [Fact]
        public void Boulder_NeedsAGapTwoBlocksWide()
        {
            var trap = new Point(X, Floor - 10);
            Set(trap.X, trap.Y, TileType.BoulderTrap);
            Set(X - 1, trap.Y + 1, TileType.Stone);
            Set(X + 1, trap.Y + 1, TileType.Stone);
            Signal(trap);
            Assert.Empty(_bombs.Thrown);
            Assert.Equal(TileType.BoulderTrap, TypeAt(trap.X, trap.Y));

            Set(X + 1, trap.Y + 1, TileType.Air);
            _map.wiring.Signal(trap + new Point(0, -1));
            Assert.Single(_bombs.Thrown);
        }

        [Fact]
        public void ExplosiveTrap_GoesOffAfterItsFuse_AndBreaksWhatIsAround()
        {
            var trap = new Point(X + 3, Floor - 2);
            Set(trap.X, trap.Y, TileType.ExplosiveTrap);
            Set(trap.X + 1, trap.Y, TileType.Dirt);
            int health = _player.Health;

            Signal(trap);
            _map.wiring.Signal(trap + new Point(0, -1)); // already burning
            Assert.Single(_lit);
            Run(WiringManager.TrapFuse - 0.1f);
            Assert.Empty(_explosions);
            Run(0.2f);

            Assert.Single(_explosions);
            Assert.Equal((TileType.Air, TileType.Air), (TypeAt(trap.X, trap.Y), TypeAt(trap.X + 1, trap.Y)));
            Assert.True(_player.Health < health);
        }

        [Fact]
        public void ExplosiveTrap_ThatIsMinedInTime_DoesNotGoOff()
        {
            var trap = new Point(X + 3, Floor - 2);
            Set(trap.X, trap.Y, TileType.ExplosiveTrap);
            Signal(trap);
            Set(trap.X, trap.Y, TileType.Air);

            Run(2);

            Assert.Empty(_explosions);
        }

        private static readonly Items[] VoidArmor = { Items.VoidHelmet, Items.VoidChestplate, Items.VoidLeggings, Items.VoidBoots, Items.VoidGloves };
        private static readonly Items[] IronArmor = { Items.IronHelmet, Items.IronChestplate, Items.IronLeggings, Items.IronBoots, Items.IronGloves };

        private void Wear(IEnumerable<Items> armor)
        {
            int slot = 0;
            foreach (var item in armor) _player.Equipment[slot++] = new InventoryItem(Global.ReferenceItems[(int)item], 1);
        }

        private void Explode(int x)
        {
            Set(x, Floor - 2, TileType.ExplosiveTrap);
            Signal(new Point(x, Floor - 2));
            Run(1);
            Assert.Single(_explosions);
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, 0, false)]
        [InlineData(Difficulty.Easy, 0, true)]
        [InlineData(Difficulty.Normal, 0, true)]
        [InlineData(Difficulty.Normal, 4, true)] // the gloves are missing
        [InlineData(Difficulty.Normal, 5, false)]
        public void ExplosiveTrap_KillsWhoDoesNotWearTheWholeVoidArmor(Difficulty difficulty, int voidPieces, bool dies)
        {
            _bombs.Difficulty = difficulty;
            Wear(VoidArmor.Take(voidPieces));
            int health = _player.Health;
            Explode(X + 3);
            Assert.Equal(dies, _player.Health == 0);
            if (voidPieces == 5) Assert.True(_player.Health < health);
        }

        [Fact]
        public void ExplosiveTrap_KillsAtTheEdgeOfItsBlast_InIronArmor_AndRightAfterAHit()
        {
            Wear(IronArmor);
            _player.TakeDamage(1, Vector2.Zero);
            Assert.True(_player.IsImmune);
            Explode(X + 7);
            Assert.Equal(0, _player.Health);
        }

        [Fact]
        public void ExplosiveTrap_DoesNotHurt_BehindAWallOrOutOfReach()
        {
            int health = _player.Health;
            for (int y = Floor - 8; y < Floor; y++) { Set(X + 2, y, TileType.DungeonBrick); Set(X + 3, y, TileType.DungeonBrick); }
            Explode(X + 5);
            Assert.Equal(health, _player.Health);
        }

        [Theory]
        [InlineData(Mobs.Zombie, true)]
        [InlineData(Mobs.SkeletonKing, false)]
        public void ExplosiveTrap_KillsMobs_ButNotBosses(Mobs kind, bool dies)
        {
            var mob = _mobs.Spawn(DataLoader.LoadMobs(Global.ReferenceItems)[(int)kind], Vector2.Zero);
            mob.Teleport(new Vector2(X + 5, Floor) * Global.TileSize - new Vector2(0, mob.GetRectangle().Height));
            int health = mob.Health;
            Explode(X + 2);
            Assert.True(mob.Health < health);
            Assert.Equal(dies, mob.Health == 0);
        }

        [Fact]
        public void ExplosiveTrap_ThroughTheFloor_ReachesWhoStaysOnThePlate()
        {
            Set(X, Floor + 1, TileType.ExplosiveTrap);

            _map.wiring.Lay(new Point(X, Floor + 1), WireColor.Red);
            _map.wiring.Lay(new Point(X, Floor), WireColor.Red);
            _map.wiring.Signal(new Point(X, Floor));
            Run(1);

            Assert.Equal(0, _player.Health);
        }

        [Fact]
        public void ExplosiveTrap_DoesNotBreakTheDungeon()
        {
            var trap = new Point(X + 3, Floor - 2);
            Set(trap.X, trap.Y, TileType.ExplosiveTrap);
            Set(trap.X + 1, trap.Y, TileType.DungeonBrick);
            Signal(trap);
            Run(1);
            Assert.Single(_explosions);
            Assert.Equal(TileType.DungeonBrick, TypeAt(trap.X + 1, trap.Y));
        }

        [Fact]
        public void OnPeaceful_ExplosiveTraps_OnlyHurtMobs_WithoutExperience()
        {
            _bombs.Difficulty = Difficulty.Peaceful;
            var zombie = AddZombie(X + 5);
            int health = _player.Health, zombieHealth = zombie.Health;
            var trap = new Point(X + 3, Floor - 2);
            Set(trap.X, trap.Y, TileType.ExplosiveTrap);

            Signal(trap);
            Run(1);

            Assert.Equal(health, _player.Health);
            Assert.True(zombie.Health < zombieHealth);
            Assert.False(zombie.WasAttacked);
        }
    }
}
