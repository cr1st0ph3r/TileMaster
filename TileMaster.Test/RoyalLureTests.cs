using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Calling the giant slime, and the items around it. The ground is at row 60 and the player at column 96.</summary>
    public class RoyalLureTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;
        private static readonly GameTime Step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 40 * Tile, 32 * Tile, 25 * Tile);
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4, GroundRow);
        private readonly TestPlayer _player = new TestPlayer();
        private readonly MobManager _mobs;
        private readonly PlayerActions _actions;
        private readonly List<string> _messages = new();

        public RoyalLureTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, GroundRow), (int)TileType.Stone);
            _player.SetPosition(new Vector2(96 * Tile, GroundRow * Tile - 42));
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, _mobs.Mobs), new BombManager(_map, _player, _mobs.Mobs), mobs: _mobs);
            _map.Notified += (message, _, _) => _messages.Add(message);
            _mobs.Update(Step, Screen, Everywhere);
        }

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private void Use(bool isClick = true)
        {
            _player.UseCooldown = 0;
            _actions.UseItem(new MapCursor(_map, new Vector2(90, 50) * Tile), 0, false, isClick);
        }

        [Fact]
        public void CallsTheBossAboveThePlayer_AndIsUsedUp()
        {
            _player.ActionBar[0] = new InventoryItem(Get(Items.RoyalLure), 2);
            Use(isClick: false);
            Assert.False(_mobs.IsBossAlive);

            Use();

            var boss = Assert.Single(_mobs.Mobs);
            Assert.Equal((int)Mobs.GiantSlime, boss.ReferenceId);
            Assert.True(boss.GetRectangle().Bottom < _player.GetRectangle().Top);
            Assert.InRange(boss.GetRectangle().Center.X, Screen.Left, Screen.Right);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
        }

        [Fact]
        public void DuringAFight_IsKept()
        {
            _player.ActionBar[0] = new InventoryItem(Get(Items.RoyalLure), 2);
            Use();
            Use();
            Assert.Single(_mobs.Mobs);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
            Assert.Contains(_messages, message => message.Contains("other fight"));
        }

        [Fact]
        public void WithoutRoom_IsKept()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, GroundRow - 5), (int)TileType.Stone);
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = 0; y < GroundRow - 5; y++) _map.GetTileAt(x, y).IsOccupied = true;
            _player.ActionBar[0] = new InventoryItem(Get(Items.RoyalLure), 1);
            Use();
            Assert.Empty(_mobs.Mobs);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
            Assert.Contains(_messages, message => message.Contains("no room"));
        }

        [Fact]
        public void WorksFromTheInventory()
        {
            _player.Inventory[3] = new InventoryItem(Get(Items.RoyalLure), 1);
            _actions.UseFromSlot(_player.Inventory, 3);
            Assert.True(_mobs.IsBossAlive);
            Assert.Null(_player.Inventory[3]);
        }

        [Fact]
        public void Bottle_CallsTheSlimeling_AndIsKept()
        {
            _player.ActionBar[0] = new InventoryItem(Get(Items.BottledSlime), 1);
            Use();
            Assert.Equal(Get(Items.BottledSlime), Assert.Single(_player.Companions));
            Use(isClick: false);
            Assert.Single(_player.Companions);
            _actions.UseFromSlot(_player.ActionBar, 0);
            Assert.Empty(_player.Companions);
            Assert.Equal(1, _player.ActionBar[0].Quantity);
        }

        [Fact]
        public void IsMadeByHand_FromRoyalJellyAndGel()
        {
            var recipe = new CraftingManager().Recipes.Single(r => r.OutputItemId == (int)Items.RoyalLure);
            Assert.True(string.IsNullOrEmpty(recipe.RequiredStation));
            Assert.Equal(2, recipe.Ingredients.Count);
            Assert.Contains(recipe.Ingredients, i => i.Accepts((int)Items.RoyalJelly));
            Assert.Contains(recipe.Ingredients, i => i.Accepts((int)Items.Gel));
        }

        [Fact]
        public void EverySlimeLeavesRoyalJelly_AndOnlyTheGiantOneTheBottle()
        {
            var slimes = Global.ReferenceMobs.Where(mob => mob.Family == MobFamily.Slime).ToList();
            Assert.Equal(12, slimes.Count);
            Assert.All(slimes, slime => Assert.Equal(0.01, slime.Drops.Single(drop => drop.ItemId == (int)Items.RoyalJelly).Chance));

            var (mob, drop) = Global.ReferenceMobs.SelectMany(mob => mob.Drops.Select(drop => (mob, drop))).Single(pair => pair.drop.ItemId == (int)Items.BottledSlime);
            Assert.Equal(((int)Mobs.GiantSlime, 0.2), (mob.Id, drop.Chance));
        }

        [Fact]
        public void Details_TellWhatTheyDo()
        {
            var lure = ItemDetails.For(Get(Items.RoyalLure), Global.ReferenceItems, new List<Recipe>());
            Assert.Equal("Boss lure", lure.Kind);
            Assert.Contains("Calls: Giant Slime", lure.Stats);
            var bottle = ItemDetails.For(Get(Items.BottledSlime), Global.ReferenceItems, new List<Recipe>());
            Assert.Equal("Companion", bottle.Kind);
            Assert.Contains("Damage: 3 to 5", bottle.Stats);
            var boss = MobDetails.For(Global.ReferenceMobs[(int)Mobs.GiantSlime], Global.ReferenceItems, Difficulty.Normal, Age.Copper);
            Assert.Contains("Found: called with a royal lure", boss.Stats);
        }

        [Fact]
        public void Command_DoesNotAddCompanions()
        {
            new CommandManager(_map, _player, _mobs).Run($"add mob {(int)Mobs.Slimeling} cur", new Point(90, 50));
            Assert.Empty(_mobs.Mobs);
        }
    }
}
