using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class LanternTests
    {
        private const int X = 25;
        private const int Y = 32;

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static int Id(Map.Map map, int x, int y) => y * map.TilesWide + x;

        /// <summary>A sealed cave with a light on its floor.</summary>
        private static Map.Map CreateLitCave(Items light, double seconds = 0)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < map.TilesWide; x++)
            {
                for (int y = 10; y < map.TilesHigh; y++)
                {
                    map.GetTileAt(x, y).IsSolid = !(x >= 15 && x < 36 && y >= 28 && y <= Y);
                }
            }
            Assert.True(map.PlaceItem(map.GetTileAt(X, Y).ChunkId, Id(map, X, Y), Get(light)));
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Caverns, seconds, Color.White);
            return map;
        }

        [Fact]
        public void Items_MatchTheirIds()
        {
            TestHelper.Initialize();

            Assert.Equal("Lantern", Get(Items.Lantern).Name);
            Assert.Equal("Granite", Get(Items.Granite).Name);
        }

        [Fact]
        public void Lantern_GivesWhiteLightAtFullBrightness()
        {
            Assert.Equal(Color.White, CreateLitCave(Items.Lantern).GetTileAt(X, Y).GetLight());
        }

        [Fact]
        public void Lantern_StaysWhiteAsItFades_UnlikeTheTorch()
        {
            var lantern = CreateLitCave(Items.Lantern);
            for (int distance = 1; distance < 9; distance++)
            {
                var light = lantern.GetTileAt(X + distance, Y).GetLight();
                Assert.True(light.R > 0 && light.R == light.G && light.G == light.B, $"{light} at {distance}");
            }

            var torch = CreateLitCave(Items.Torch).GetTileAt(X + 3, Y).GetLight();
            Assert.True(torch.R > torch.G && torch.B == 0, $"{torch}");
        }

        [Fact]
        public void Lantern_DoesNotFlicker()
        {
            var now = CreateLitCave(Items.Lantern, 0).GetTileAt(X + 4, Y).GetLight();

            Assert.All(new[] { 0.1, 0.2, 0.3 }, s => Assert.Equal(now, CreateLitCave(Items.Lantern, s).GetTileAt(X + 4, Y).GetLight()));
        }

        [Fact]
        public void Lantern_IsMadeAtTheAnvil()
        {
            TestHelper.Initialize();
            var player = new Player();
            var crafting = new CraftingManager();
            player.AddItem(Get(Items.Granite), 10);
            Assert.DoesNotContain(crafting.GetAvailableRecipes(player, "Anvil"), r => r.Name == "Lantern");

            player.AddItem(Get(Items.StoneBrick), 5);
            Assert.DoesNotContain(crafting.GetAvailableRecipes(player), r => r.Name == "Lantern");
            var recipe = Assert.Single(crafting.GetAvailableRecipes(player, "Anvil"), r => r.Name == "Lantern");

            Assert.True(crafting.Craft(player, recipe));
            Assert.Equal(1, crafting.GetTotalItemQuantity(player, (int)Items.Lantern));
            Assert.Equal(0, crafting.GetTotalItemQuantity(player, (int)Items.Granite));
        }

        // Has a hitbox without loading its sprites
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        /// <summary>A dark map with a floor below row <see cref="Y"/>, and the player standing on it.</summary>
        private static (Map.Map Map, Player Player) CreateDarkMap(Items held)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < map.TilesWide; x++) map.GetTileAt(x, Y + 1).IsSolid = true;
            var player = new TestPlayer { HeldItem = Get(held) };
            MoveTo(player, X);
            return (map, player);
        }

        private static void MoveTo(Player player, int column) =>
            player.SetPosition(new Vector2(column * Global.TileSize, (Y + 1) * Global.TileSize - 42));

        private static Color LightAt(Map.Map map, Player player, int column)
        {
            var lights = player.GetLight() is Model.LightSource light ? new[] { light } : null;
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Caverns, 0, Color.Black, lights);
            return map.GetTileAt(column, Y - 2).GetLight();
        }

        [Fact]
        public void HeldLantern_LightsTheWay_AndLeavesTheDarkBehind()
        {
            var (map, player) = CreateDarkMap(Items.Lantern);
            Assert.Equal(Color.White, LightAt(map, player, X));

            MoveTo(player, X + 20);
            Assert.Equal(Color.White, LightAt(map, player, X + 20));
            Assert.Equal(Color.Black, LightAt(map, player, X));
        }

        [Fact]
        public void HeldTorch_GivesItsOwnColor()
        {
            var (map, player) = CreateDarkMap(Items.Torch);

            var light = LightAt(map, player, X);
            Assert.True(light.R > light.G && light.G > 0 && light.B == 0, $"{light}");
        }

        [Theory]
        [InlineData(Items.Pickaxe)]
        [InlineData(Items.Furnace)] // only lights while it works
        public void OtherHeldItems_GiveNoLight(Items held)
        {
            var (map, player) = CreateDarkMap(held);

            Assert.Equal(Color.Black, LightAt(map, player, X));
            player.HeldItem = null;
            Assert.Null(player.GetLight());
        }

        [Fact]
        public void Granite_IsGivenWhenMined()
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, 10, 10), (int)TileType.Granite);

            Assert.Equal("Granite", Assert.Single(map.PerformActionOnTile(1, Id(map, 10, 10), ToolAction.MineBlock)).Name);
        }
    }
}
