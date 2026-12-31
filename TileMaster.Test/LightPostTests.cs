using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class LightPostTests
    {
        private const int X = 40, Floor = 40;

        private readonly Map.Map _map = TestHelper.CreateTestMap(4, 2);

        public LightPostTests()
        {
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, Floor), (int)TileType.Stone);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private bool Place(Items item, int x, int y)
        {
            var tile = _map.GetTileAt(x, y);
            return _map.PlaceItem(tile.ChunkId, tile.GlobalId, Get(item));
        }

        private void Light(Color sunlight) =>
            _map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, _map.TilesWide, _map.TilesHigh), Layer.Caverns, 0, sunlight);

        /// <summary>How many tiles to one side of a light are lit.</summary>
        private int GetReach(int x, int y)
        {
            int reach = 0;
            while (_map.GetTileAt(x + reach + 1, y)?.GetLight() is Color light && Math.Max(light.R, Math.Max(light.G, light.B)) > 0) reach++;
            return reach;
        }

        [Theory]
        [InlineData(Floor - 1)]
        [InlineData(Floor - 4)]
        [InlineData(Floor - 6)]
        public void Post_StandsOnTheFloor_WithItsMiddleWhereItIsPlaced(int row)
        {
            Assert.True(Place(Items.LightPost, X, row));

            Assert.Equal("Light Post", _map.GetTileAt(X - 1, Floor - 6).PlacedItem.Name);
            Assert.Equal(new Point(-2, -5), _map.GetTileAt(X + 1, Floor - 1).MultiTileOffset);
            Assert.False(_map.GetTileAt(X, Floor - 1).IsSolid);
        }

        [Fact]
        public void Post_NeedsAFloorUnderItsMiddle_AndRoom()
        {
            Assert.False(Place(Items.LightPost, X, Floor - 7)); // in the air
            _map.SetTile(_map.GetTileAt(X, Floor), (int)TileType.Air);
            Assert.False(Place(Items.LightPost, X, Floor - 1)); // over a hole

            _map.SetTile(_map.GetTileAt(X + 11, Floor - 6), (int)TileType.Stone);
            Assert.False(Place(Items.LightPost, X + 10, Floor - 1)); // a block where a lamp goes
            Assert.True(Place(Items.LightPost, X + 9, Floor - 1));
        }

        [Fact]
        public void Mining_AnyPartGivesItBack()
        {
            Assert.True(Place(Items.RedLightPost, X, Floor - 1));

            Assert.Equal("Red Light Post", Assert.Single(TestHelper.Mine(_map, _map.GetTileAt(X, Floor - 1), Get(Items.CopperPickaxe))).Name);
            Assert.Null(_map.GetTileAt(X - 1, Floor - 6).PlacedItem);
        }

        [Theory]
        [InlineData(Items.LightPost)]
        [InlineData(Items.GreenLightPost)]
        [InlineData(Items.RedLightPost)]
        [InlineData(Items.BlueLightPost)]
        public void Light_ReachesTwiceAsFarAsTheLantern_ToBothSides(Items post)
        {
            Assert.True(Place(Items.Lantern, X, Floor - 1));
            Light(Color.Black);
            int lantern = GetReach(X, Floor - 1);
            TestHelper.Mine(_map, _map.GetTileAt(X, Floor - 1), Get(Items.CopperPickaxe));

            Assert.True(Place(post, X, Floor - 1));
            Light(Color.Black);
            Assert.InRange(GetReach(X, Floor - 6), 2 * lantern, 2 * lantern + 2);
            for (int distance = 1; distance < 30; distance++)
                Assert.Equal(_map.GetTileAt(X - distance, Floor - 6).GetLight(), _map.GetTileAt(X + distance, Floor - 6).GetLight());
        }

        [Theory]
        [InlineData(Items.GreenLightPost)]
        [InlineData(Items.RedLightPost)]
        [InlineData(Items.BlueLightPost)]
        public void Color_IsTheSameNearAndFar(Items post)
        {
            Assert.True(Place(post, X, Floor - 1));
            Light(Color.Black);

            var expected = Get(post).LightColor!.Value.ToVector3();
            expected /= Math.Max(expected.X, Math.Max(expected.Y, expected.Z));
            foreach (int distance in new[] { 0, 5, 20 })
            {
                var light = _map.GetTileAt(X + distance, Floor - 6).GetLight().ToVector3();
                light /= Math.Max(light.X, Math.Max(light.Y, light.Z));
                Assert.True(Vector3.Distance(expected, light) < 0.05f, $"{light} at {distance}");
            }
        }

        [Fact]
        public void ColoredLight_DoesNotDarkenTheDay()
        {
            Assert.True(Place(Items.BlueLightPost, X, Floor - 1));
            Light(Color.White);

            Assert.Equal(Color.White, _map.GetTileAt(X, Floor - 6).GetLight());
        }

        // Has a hitbox without loading its sprites
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        [Fact]
        public void Post_IsTooLargeToLightTheWayInTheHand()
        {
            Assert.Null(new TestPlayer { HeldItem = Get(Items.LightPost) }.GetLight());
            Assert.NotNull(new TestPlayer { HeldItem = Get(Items.Lantern) }.GetLight());
        }

        [Theory]
        [InlineData(Items.LightPost, Items.Glass)]
        [InlineData(Items.GreenLightPost, Items.Emerald)]
        [InlineData(Items.RedLightPost, Items.Ruby)]
        [InlineData(Items.BlueLightPost, Items.Sapphire)]
        public void Posts_AreMadeAtTheAnvil_FromIronAndGlassOrGemstones(Items post, Items material)
        {
            Assert.Equal((int)post, Get(post).Id);
            var recipe = Assert.Single(new CraftingManager().Recipes, r => r.OutputItemId == (int)post);

            Assert.Equal("Anvil", recipe.RequiredStation);
            Assert.Equal(new[] { ((int)Items.IronIngot, 5), ((int)material, 3) }, recipe.Ingredients.Select(i => (i.ItemId, i.Quantity)));
        }
    }
}
