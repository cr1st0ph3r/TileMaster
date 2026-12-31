using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>What the world tells the game, which shows it, plays it or drops it. The world works the same without a game.</summary>
    public class GameEventTests
    {
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly List<string> _messages = new();

        public GameEventTests() => _map.Notified += (message, _, _) => _messages.Add(message);

        private static GameTime Frame(double seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        [Fact]
        public void Arrow_HitsTheMobInItsWay_AndTheDamageIsReported()
        {
            var mobs = new MobManager(_map, null, null, new Random(1));
            var hits = new List<(Entity.Entity Mob, int Damage)>();
            mobs.MobDamaged += (mob, damage) => hits.Add((mob, damage));
            var arrow = new Projectile(Global.ReferenceItems.First(item => item.IsAmmo), new Vector2(100, 110), new Vector2(1000, 0), 1000, 7, 1) { Targets = mobs.Mobs };
            // After the shot: the arrow sees mobs that appear while it flies
            var target = mobs.Spawn(DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie], new Vector2(150, 100));
            int health = target.Health;

            arrow.Update(Frame(0.1), _map);

            Assert.False(arrow.IsActive);
            var (mob, damage) = Assert.Single(hits);
            Assert.Same(target, mob);
            Assert.Equal(health - target.Health, damage);
            Assert.True(damage > 0);
            Assert.True(target.velocity.X > 0, "should be pushed away");
        }

        [Fact]
        public void PlayerDamage_IsReportedOnlyWhenItHurts()
        {
            var player = new Player();
            var hits = new List<int>();
            player.Damaged += (_, damage) => hits.Add(damage);

            player.TakeDamage(10, Vector2.Zero);
            player.TakeDamage(10, Vector2.Zero); // still immune

            Assert.Equal(new[] { 10 }, hits);
        }

        [Fact]
        public void CraftedItems_ThatDoNotFit_AreReported()
        {
            var crafting = new CraftingManager();
            var recipe = crafting.Recipes.First(r => r.Ingredients.Count == 1);
            var player = new Player();
            for (int i = 0; i < Player.ActionBarSlots; i++) player.ActionBar[i] = new InventoryItem(Get(Items.Pickaxe), Get(Items.Pickaxe).StackSize);
            for (int i = 0; i < Player.InventorySlots; i++) player.Inventory[i] = new InventoryItem(Get(Items.Pickaxe), Get(Items.Pickaxe).StackSize);
            var ingredient = recipe.Ingredients[0];
            // One more than needed, so its slot stays taken
            player.Inventory[0] = new InventoryItem(Global.ReferenceItems[ingredient.ItemId], ingredient.Quantity + 1);
            var left = new List<(int Item, int Quantity)>();
            crafting.NoRoom += (_, item, quantity, _) => left.Add((item.Id, quantity));

            Assert.True(crafting.Craft(player, recipe));

            Assert.Equal((recipe.OutputItemId, recipe.OutputQuantity), Assert.Single(left));
        }

        [Fact]
        public void ItemsThatCannotBePlaced_TellWhy()
        {
            var chest = Get(Items.Chest);
            Assert.False(_map.PlaceItem(1, _map.GetTileAt(10, 10).GlobalId, chest));
            Assert.Contains("needs support", Assert.Single(_messages));

            _messages.Clear();
            _map.SetTile(_map.GetTileAt(10, 10), (int)TileType.Stone);
            Assert.False(_map.PlaceItem(1, _map.GetTileAt(10, 10).GlobalId, chest));
            Assert.Equal("Area is already occupied.", Assert.Single(_messages));
        }

        [Fact]
        public void DefeatedMob_IsAnnounced()
        {
            var mobs = new MobManager(_map, null, null, new Random(1));
            mobs.Spawn(DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie], new Vector2(150, 100)).TakeDamage(10000, Vector2.Zero);

            mobs.Update(Frame(1 / 60.0), Everywhere, Everywhere);

            Assert.Contains("Zombie defeated", _messages);
        }

        [Fact]
        public void TwoMaps_KeepTheirThingsApart()
        {
            var other = TestHelper.CreateTestMap(3, 1);
            var chest = _map.containers.CreateContainer();
            var furnace = _map.stations.Create("Furnace");
            _map.pickups.Spawn(Vector2.Zero, Get(Items.Wood), 1, new Player());

            Assert.Equal((64, 64), (_map.TilesWide, _map.TilesHigh));
            Assert.Equal((96, 32), (other.TilesWide, other.TilesHigh));
            Assert.Null(other.containers.GetContainer(chest.Id));
            Assert.Null(other.stations.Get(furnace.Id));
            Assert.Empty(other.pickups.GetItems());
        }
    }
}
