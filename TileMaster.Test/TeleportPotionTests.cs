using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The wanderlust potion takes the player to a random place, and the potion of return to the spawn point.</summary>
    public class TeleportPotionTests
    {
        private const int Tile = 16;
        private const int Floor = 40;
        private static readonly Vector2 Start = new Vector2(100, 100);

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2, groundLevel: 30);
        private readonly BodyPlayer _player = new BodyPlayer();
        private readonly List<string> _messages = new();

        private class BodyPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        public TeleportPotionTests()
        {
            _player.Teleport(Start);
            _map.Notified += (message, _, _) => _messages.Add(message);
        }

        private PlayerActions CreateActions(int seed = 1)
        {
            var mobs = new List<Mob>();
            return new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs), new BombManager(_map, _player, mobs), new Random(seed));
        }

        private void Drink(Items potion, int seed = 1)
        {
            _player.UseCooldown = 0;
            _player.Inventory[0] = new InventoryItem(Global.ReferenceItems[(int)potion], 2);
            CreateActions(seed).UseFromSlot(_player.Inventory, 0);
        }

        private int Left => _player.Inventory[0].Quantity;

        private void Lay(int from, int to, int row = Floor)
        {
            for (int x = from; x <= to; x++) _map.SetTile(_map.GetTileAt(x, row), (int)TileType.Stone);
        }

        private bool CanGo() => Enumerable.Range(0, 20).Any(seed => TeleportFinder.TryFind(_map, new Point(18, 42), new Random(seed), out _));

        [Fact]
        public void Wanderlust_TakesThePlayerToDifferentPlaces_StandingOnTheGround()
        {
            Lay(0, _map.TilesWide - 1);
            var places = new HashSet<Vector2>();
            for (int seed = 0; seed < 20; seed++)
            {
                _player.velocity = new Vector2(50, 400);
                Drink(Items.WanderlustPotion, seed);
                Assert.Equal(Floor * Tile, _player.GetRectangle().Bottom);
                Assert.Equal(Vector2.Zero, _player.velocity);
                Assert.Equal(1, Left);
                places.Add(_player.GetPosition());
            }
            Assert.True(places.Count > 10, $"only {places.Count} places");
        }

        [Fact]
        public void Wanderlust_IsKept_WhenThereIsNowhereToGo()
        {
            Drink(Items.WanderlustPotion);
            Assert.Equal(2, Left);
            Assert.Equal(Start, _player.GetPosition());
            Assert.Single(_messages);
        }

        [Fact]
        public void Return_TakesThePlayerToTheSpawnPoint()
        {
            _player.velocity = new Vector2(50, 400);
            Drink(Items.PotionOfReturn);
            Assert.Equal(_map.SpawnPoint, _player.GetPosition());
            Assert.Equal(Vector2.Zero, _player.velocity);
            Assert.Equal(1, Left);
        }

        [Theory]
        [InlineData(Items.WanderlustPotion)]
        [InlineData(Items.PotionOfReturn)]
        public void TheDead_StayWhereTheyAre(Items potion)
        {
            Lay(0, _map.TilesWide - 1);
            _player.TakeDamage(1000, Vector2.Zero);
            var position = _player.GetPosition();
            Drink(potion);
            Assert.Equal((position, 2), (_player.GetPosition(), Left));
        }

        [Fact]
        public void Teleporting_IsTold_WithBothPlaces()
        {
            var moves = new List<(Rectangle From, Rectangle To)>();
            var actions = CreateActions();
            actions.Teleported += (from, to) => moves.Add((from, to));
            var before = _player.GetRectangle();
            _player.Inventory[0] = new InventoryItem(Global.ReferenceItems[(int)Items.PotionOfReturn], 1);
            actions.UseFromSlot(_player.Inventory, 0);
            Assert.Equal((before, _player.GetRectangle()), Assert.Single(moves));
        }

        [Fact]
        public void Places_NeedRoom_AndAreSafe()
        {
            Assert.False(CanGo());
            Lay(10, 10); // too narrow
            Assert.False(CanGo());
            Lay(11, 11);
            Assert.True(CanGo());

            var above = _map.GetTileAt(10, Floor - 1);
            above.Water = 10;
            Assert.False(CanGo());
            above.Water = 0;

            _map.SetTile(above, (int)TileType.PressurePlate);
            Assert.False(CanGo());
            _map.SetTile(above, (int)TileType.Air);
            Assert.True(CanGo());

            _map.GetBackgroundTileAt(10, Floor - 2).TileId = (int)TileType.DungeonBrick;
            Assert.False(CanGo());
            _map.GetBackgroundTileAt(10, Floor - 2).TileId = (int)TileType.Air;

            Lay(10, 11, Floor - 3); // a low ceiling, whose top is free
            _map.GetTileAt(10, Floor - 4).Water = 10;
            Assert.False(CanGo());
        }

        [Theory]
        [InlineData(Items.WanderlustPotion)]
        [InlineData(Items.PotionOfReturn)]
        public void TheChestsOfEveryDepth_CanHaveThem(Items potion)
        {
            Assert.All(Global.LootTiers, tier => Assert.Contains(tier.Items, item => item.ItemId == (int)potion && item.Chance is > 0 and < 1));
        }
    }
}
