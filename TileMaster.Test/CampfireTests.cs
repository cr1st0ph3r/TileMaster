using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class CampfireTests
    {
        private const int X = 25;
        private const int Floor = 33;
        private const int Top = Floor - 2;

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);
        private readonly StillPlayer _player = new StillPlayer();

        /// <summary>Player with a hitbox but no sprite.</summary>
        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
            public StillPlayer()
            {
                // Without textures, but updating the player needs the animations
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
            }
        }

        public CampfireTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, Floor), (int)TileType.Stone);
        }

        private static Item Campfire => Global.ReferenceItems[(int)Items.Campfire];

        private void Place()
        {
            var tile = _map.GetTileAt(X, Top);
            Assert.True(_map.PlaceItem(tile.ChunkId, tile.GlobalId, Campfire));
        }

        private void Flood(int amount = WaterManager.Full, bool lava = false)
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.water.SetWater(_map.GetTileAt(x, Floor - 1), amount, lava);
        }

        /// <summary>A position this many tiles to the right of the center of the campfire.</summary>
        private static Vector2 At(float tiles) => new Vector2(X + 1 + tiles, Top + 1) * Global.TileSize;

        private Color LightAtFire()
        {
            _map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, _map.TilesWide, _map.TilesHigh), Layer.Caverns, 0, Color.Black);
            return _map.GetTileAt(X, Floor - 1).GetLight();
        }

        /// <summary>Lets the player stand for a while this many tiles to the right of the center of the campfire.</summary>
        private void Stand(float tiles, float seconds)
        {
            var position = new Vector2(At(tiles).X, Floor * Global.TileSize - _player.GetRectangle().Height);
            for (int i = 0; i < seconds * 60; i++)
            {
                // Held in place, so only the warmth matters
                _player.Teleport(position);
                _player.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)), _map, new KeyboardState());
            }
        }

        [Fact]
        public void Campfire_IsMadeByHand()
        {
            var crafting = new CraftingManager();
            var recipe = Assert.Single(crafting.Recipes, r => r.OutputItemId == (int)Items.Campfire);
            Assert.True(string.IsNullOrEmpty(recipe.RequiredStation));

            _player.AddItem(Global.ReferenceItems[(int)Items.Wood], 10);
            _player.AddItem(Global.ReferenceItems[(int)Items.Stone], 5);
            _player.AddItem(Global.ReferenceItems[(int)Items.Torch], 1);
            Assert.True(crafting.Craft(_player, recipe));
            Assert.Equal(1, crafting.GetTotalItemQuantity(_player, (int)Items.Campfire));
        }

        [Fact]
        public void Campfire_NeedsAFloor()
        {
            var tile = _map.GetTileAt(X, Top - 5);
            Assert.False(_map.PlaceItem(tile.ChunkId, tile.GlobalId, Campfire));
        }

        [Fact]
        public void Campfire_BurnsAndGivesLight_ExceptUnderwater()
        {
            Place();
            Assert.True(_map.IsPlacedItemActive(_map.GetTileAt(X, Top)));
            Assert.NotEqual(Color.Black, LightAtFire());

            Flood();
            Assert.False(_map.IsPlacedItemActive(_map.GetTileAt(X, Top)));
            Assert.False(_map.IsNearWarmth(At(0)));
            Assert.Equal(Color.Black, LightAtFire());

            Flood(0);
            Assert.True(_map.IsNearWarmth(At(0)));
            Assert.NotEqual(Color.Black, LightAtFire());
        }

        [Fact]
        public void Campfire_CooksWhileItBurns()
        {
            var messages = new List<string>();
            _map.Notified += (message, _, _) => messages.Add(message);
            _player.Teleport(At(2) - new Vector2(0, _player.GetRectangle().Height));
            var mobs = new List<Mob>();
            var actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs), new BombManager(_map, _player, mobs));
            var cursor = new MapCursor(_map, At(0.5f));
            Place();
            Assert.Same(_map.GetTileAt(X, Top), actions.Interact(cursor));

            Flood();
            Assert.Null(actions.Interact(cursor));
            Assert.Equal("The fire is out.", Assert.Single(messages));
        }

        [Fact]
        public void Campfire_KeepsBurningInAPuddleAndInLava()
        {
            Place();
            Flood(WaterManager.Full / 4);
            Assert.True(_map.IsNearWarmth(At(0)));

            Flood(0);
            Flood(lava: true);
            Assert.True(_map.IsNearWarmth(At(0)));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(-1)]
        public void Warmth_ReachesTheSameOnBothSides(int side)
        {
            Assert.False(_map.IsNearWarmth(At(0)));
            Place();
            Assert.True(_map.IsNearWarmth(At(side * (Map.Map.WarmthRange - 0.1f))));
            Assert.False(_map.IsNearWarmth(At(side * (Map.Map.WarmthRange + 0.1f))));
        }

        [Fact]
        public void Warmth_EndsSoonAfterLeaving()
        {
            Place();
            Stand(1, 0.5f);
            Assert.True(_player.Effects.ContainsKey(StatusEffect.Warm));

            Stand(-20, Player.WarmthSeconds + 0.5f);
            Assert.Empty(_player.Effects);
        }

        /// <summary>A dreamcatcher gives its effect the same way.</summary>
        [Fact]
        public void Dreamcatcher_GivesItsEffect_UntilSoonAfterLeaving()
        {
            var tile = _map.GetTileAt(X, Floor - 1);
            Assert.True(_map.PlaceItem(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.Dreamcatcher]));
            Stand(0, 0.5f);
            Assert.True(_player.Effects.ContainsKey(StatusEffect.Dreamless));
            Assert.False(_player.Effects.ContainsKey(StatusEffect.Warm));
            Assert.Equal(0f, _player.ActiveBonuses.SpawnRateFactor);
            Stand(-Map.Map.DreamcatcherRange - 3, Player.WarmthSeconds + 0.5f);
            Assert.False(_player.Effects.ContainsKey(StatusEffect.Dreamless));
        }

        [Fact]
        public void Warmth_BringsHealthBackFaster()
        {
            int regeneration = StatusEffectRules.For(StatusEffect.Warm).Regeneration;
            Assert.True(regeneration > 0);

            Place();
            Stand(1, 0.5f);
            _player.TakeDamage(_player.Health - 10, Vector2.Zero);
            Stand(1, Player.RegenerationDelay);
            Assert.InRange(_player.Health, 10, 11);
            int start = _player.Health;
            Stand(1, 5f);
            Assert.InRange(_player.Health, start + 5 * (Player.RegenerationRate + regeneration) - 1, start + 5 * (Player.RegenerationRate + regeneration) + 1);
        }

        [Fact]
        public void Campfire_GivesNoLightInTheHand()
        {
            _player.HeldItem = Campfire;
            Assert.Null(_player.GetLight());
        }

        [Fact]
        public void Details_TellWhatItDoes()
        {
            var details = ItemDetails.For(Campfire, Global.ReferenceItems, new List<Recipe>());
            Assert.Equal("Crafting station", details.Kind);
            Assert.Equal(new[] { "Size: 2 x 2 blocks", "Light: orange, flickering, goes out underwater", "Warms: up to 8 blocks away, +2 health per second" }, details.Stats);
        }
    }
}
