using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class TorchUnderwaterTests
    {
        private const int X = 25;
        private const int Floor = 33;

        private static readonly GameTime Step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);

        public TorchUnderwaterTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, Floor), (int)TileType.Stone);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        /// <summary>Fills everything from a row down to the floor.</summary>
        private void Flood(int top, bool lava = false, int amount = WaterManager.Full)
        {
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = top; y < Floor; y++) _map.water.SetWater(_map.GetTileAt(x, y), amount, lava);
        }

        private Color LightAtTorch()
        {
            _map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, _map.TilesWide, _map.TilesHigh), Layer.Caverns, 0, Color.Black);
            return _map.GetTileAt(X, Floor - 1).GetLight();
        }

        private void Place(Items item)
        {
            var tile = _map.GetTileAt(X, Floor - 1);
            Assert.True(_map.PlaceItem(tile.ChunkId, tile.GlobalId, Get(item)));
        }

        [Theory]
        [InlineData(Items.Torch)]
        [InlineData(Items.GreenTorch)]
        public void PlacedTorch_GoesOutUnderwater_AndBurnsAgainWhenItIsGone(Items torch)
        {
            Place(torch);
            Assert.NotEqual(Color.Black, LightAtTorch());

            Flood(Floor - 1);
            Assert.True(_map.GetTileAt(X, Floor - 1).IsPlacedLightOut);
            Assert.Equal(Color.Black, LightAtTorch());

            Flood(Floor - 1, amount: 0);
            Assert.NotEqual(Color.Black, LightAtTorch());
        }

        [Fact]
        public void PlacedTorch_KeepsBurningInAPuddle()
        {
            Place(Items.Torch);
            Flood(Floor - 1, amount: WaterManager.Full / 4);

            Assert.NotEqual(Color.Black, LightAtTorch());
        }

        [Theory]
        [InlineData(Items.Lantern)]
        [InlineData(Items.FungusLamp)]
        public void OtherPlacedLights_WorkUnderwater(Items light)
        {
            Place(light);
            Flood(Floor - 5);

            Assert.NotEqual(Color.Black, LightAtTorch());
        }

        // Has a hitbox and animations without loading its sprites
        private class TestPlayer : Player
        {
            public TestPlayer()
            {
                Texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(Texture, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
            }

            protected override bool HasHitbox => true;
        }

        [Fact]
        public void ZombieWithATorch_StopsLightingTheWayUnderwater()
        {
            var zombies = new MobManager(_map, new Player(), null, new Random(1));
            var reference = DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie];
            var zombie = zombies.Spawn(reference, new Vector2(X * Global.TileSize, Floor * Global.TileSize - reference.HitboxHeight), holdsItem: true);

            zombie.Update(Step, _map);
            Assert.Single(zombies.GetLights());

            Flood(Floor - 8);
            zombie.Update(Step, _map);
            Assert.Empty(zombies.GetLights());
            Assert.True(zombie.IsHeldLightOut);

            Flood(Floor - 8, amount: 0);
            zombie.Update(Step, _map);
            Assert.Single(zombies.GetLights());
        }

        [Fact]
        public void EveryLightThatGoesOut_HasItsUnlitTextures()
        {
            var lights = Global.ReferenceItems.Where(item => item.GoesOutUnderwater).ToList();

            Assert.Equal(new[] { "Torch", "Green Torch" }, lights.Select(item => item.Name));
            Assert.All(lights, item => Assert.True(item.UnlitTextureName != null && item.UnlitUprightTextureName != null));
        }

        [Theory]
        [InlineData(Items.Torch, 0, false, true)]
        [InlineData(Items.Torch, 1, false, true)] // only up to the knees
        [InlineData(Items.Torch, 8, false, false)]
        [InlineData(Items.GreenTorch, 8, false, false)]
        [InlineData(Items.Lantern, 8, false, true)]
        [InlineData(Items.Torch, 8, true, true)] // lava doesn't put out fire
        public void HeldLight_OfThePlayer(Items held, int depth, bool lava, bool shines)
        {
            Flood(Floor - depth, lava);
            var player = new TestPlayer { HeldItem = Get(held) };
            player.SetPosition(new Vector2(X * Global.TileSize, Floor * Global.TileSize - 42));

            player.Update(Step, _map, new KeyboardState());

            Assert.Equal(shines, player.GetLight() != null);
            Assert.Equal(!shines, player.IsHeldLightOut);
        }
    }
}
