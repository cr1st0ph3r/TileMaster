using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class GlowstickTests
    {
        private static readonly int Size = Global.TileSize;
        private const int Floor = 30;
        private static readonly GameTime Step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        private readonly Map.Map _map = TestHelper.CreateTestMap(3, 3);
        private readonly Player _player = new Player();
        private readonly BombManager _bombs;
        private int _explosions;

        public GlowstickTests()
        {
            _bombs = new BombManager(_map, _player, new List<Mob>());
            _bombs.Exploded += (_, _) => _explosions++;
            _player.Teleport(new Vector2(20, Floor - 3) * Size);
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, Floor), (int)TileType.Stone);
            for (int y = 0; y < Floor; y++) _map.SetTile(_map.GetTileAt(28, y), (int)TileType.Stone);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static Vector2 Middle(int x, int y) => new Vector2(x + 0.5f, y + 0.5f) * Size;

        private void Run(float seconds)
        {
            for (int i = 0; i < Math.Round(seconds * 60); i++) _bombs.Update(Step);
        }

        public static TheoryData<Items> All => new()
        {
            Items.RedGlowstick, Items.GreenGlowstick, Items.BlueGlowstick,
            Items.StickyRedGlowstick, Items.StickyGreenGlowstick, Items.StickyBlueGlowstick
        };

        [Theory]
        [MemberData(nameof(All))]
        public void Glowstick_DisappearsAfterFiveMinutes_WithoutExploding(Items item)
        {
            _bombs.Throw(Get(item), Middle(27, Floor - 2));

            Run(299);
            Assert.Single(_bombs.Thrown);
            Assert.Single(_bombs.GetLights());

            Run(2);
            Assert.Empty(_bombs.Thrown);
            Assert.Empty(_bombs.GetLights());
            Assert.Equal(0, _explosions);
        }

        [Fact]
        public void Glowstick_FallsFromAWall_AndTheStickyOneStays()
        {
            _bombs.Throw(Get(Items.RedGlowstick), Middle(28, Floor - 5));
            _bombs.Throw(Get(Items.StickyRedGlowstick), Middle(28, Floor - 5));
            Run(3);

            var (common, sticky) = (_bombs.Thrown[0], _bombs.Thrown[1]);
            Assert.False(common.IsStuck);
            Assert.Equal(Floor * Size, common.GetRectangle().Bottom);
            Assert.Equal(0f, common.Rotation, 0.01f); // lies flat
            Assert.True(sticky.IsStuck);
            Assert.Equal(28 * Size, sticky.GetRectangle().Right);
            Assert.True(sticky.GetRectangle().Bottom < Floor * Size);

            // It falls when the wall is gone
            for (int y = 0; y < Floor; y++) _map.SetTile(_map.GetTileAt(28, y), (int)TileType.Air);
            Run(3);
            Assert.Equal(Floor * Size, sticky.GetRectangle().Bottom);
        }

        [Fact]
        public void Glowstick_LightsUpTheWater_InItsColor()
        {
            for (int x = 0; x < 28; x++)
                for (int y = Floor - 10; y < Floor; y++) _map.water.SetWater(_map.GetTileAt(x, y), WaterManager.Full);

            Color LightOf(Items item)
            {
                var bombs = new BombManager(_map, _player, new List<Mob>());
                bombs.Throw(Get(item), Middle(20, Floor));
                for (int i = 0; i < 120; i++) bombs.Update(Step);
                var light = Assert.Single(bombs.GetLights());
                _map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, _map.TilesWide, _map.TilesHigh), Layer.Caverns, 0, Color.Black, new[] { light });
                return _map.GetTileAt(light.X, light.Y).GetLight();
            }

            var (red, green, blue) = (LightOf(Items.RedGlowstick), LightOf(Items.GreenGlowstick), LightOf(Items.BlueGlowstick));
            Assert.True(red.R > red.G && red.R > red.B, $"{red}");
            Assert.True(green.G > green.R && green.G > green.B, $"{green}");
            Assert.True(blue.B > blue.R && blue.B > blue.G, $"{blue}");
        }

        [Fact]
        public void Glowstick_IsThrownOncePerClick_AndUsedUp()
        {
            var actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, new List<Mob>()), _bombs);
            _player.ActionBar[0] = new InventoryItem(Get(Items.BlueGlowstick), 2);
            var cursor = new MapCursor(_map, Middle(25, 5));

            actions.UseItem(cursor, 0, false, isClick: true);
            _player.UseCooldown = 0;
            actions.UseItem(cursor, 0, false, isClick: false);

            Assert.IsType<Glowstick>(Assert.Single(_bombs.Thrown));
            Assert.Equal(1, _player.ActionBar[0].Quantity);
        }

        [Fact]
        public void Glowstick_GivesNoLightInTheHand()
        {
            _player.HeldItem = Get(Items.RedGlowstick);

            Assert.Null(_player.GetLight());
        }

        [Fact]
        public void Glowsticks_AreMadeByHand_AndGelMakesThemSticky()
        {
            var crafting = new CraftingManager();
            _player.AddItem(Get(Items.GlassBottle), 1);
            _player.AddItem(Get(Items.Fungus), 1);
            _player.AddItem(Get(Items.Cactus), 1);
            _player.AddItem(Get(Items.Gel), 1);

            Assert.True(crafting.Craft(_player, crafting.GetAvailableRecipes(_player).Single(r => r.Name == "Green Glowstick")));
            Assert.Equal(3, crafting.GetTotalItemQuantity(_player, (int)Items.GreenGlowstick));
            Assert.True(crafting.Craft(_player, crafting.GetAvailableRecipes(_player).Single(r => r.Name == "Sticky Green Glowstick")));
            Assert.Equal(1, crafting.GetTotalItemQuantity(_player, (int)Items.StickyGreenGlowstick));
        }

        [Fact]
        public void GlowThatDoesNotLast_IsReported() =>
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems("""[{ "Id": 0, "Name": "Dud", "Glow": { "Sticks": true } }]"""));
    }
}
