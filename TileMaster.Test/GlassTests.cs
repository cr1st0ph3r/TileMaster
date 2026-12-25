using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class GlassTests
    {
        private const int X = 8;
        private const int Y = 8;

        [Fact]
        public void Sand_IsMeltedIntoGlass_WhichCanBePlacedAndMined()
        {
            var map = TestHelper.CreateTestMap();
            var glass = Global.ReferenceItems[(int)Items.Glass];
            var station = new ProcessingStation("Furnace");
            station.Inputs[0] = new InventoryItem(Global.ReferenceItems[(int)Items.Sand], 3);
            station.Update(10, new CraftingManager().Recipes);
            Assert.Equal(((int)Items.Glass, 3), (station.Outputs[0].ItemId, station.Outputs[0].Quantity));

            var tile = map.GetTileAt(X, Y);
            map.SetTile(map.GetTileAt(X, Y + 1), (int)TileType.Stone);
            Assert.True(map.PlaceTile(tile.ChunkId, tile.GlobalId, glass.TileId));
            Assert.True(tile.IsSolid && tile.IsOccupied);
            Assert.Equal(Global.AtlasMap["Glass1"].Rectangle, tile.SourceRectangle);
            Assert.Same(glass, Assert.Single(TestHelper.Mine(map, tile, Global.ReferenceItems[(int)Items.Pickaxe])));
        }

        [Theory]
        [InlineData(TileType.Glass, false)]
        [InlineData(TileType.Stone, true)]
        public void OnlyGlass_ShowsTheBackground(TileType type, bool hides)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(map.GetTileAt(X, Y), (int)type);

            Assert.Equal(hides, Map.Map.HidesBackground(map.GetTileAt(X, Y)));
        }

        [Fact]
        public void Light_GoesThroughGlass_ButNotThroughStone()
        {
            Assert.Equal(255, LightUnderRoof(TileType.Glass));
            Assert.True(LightUnderRoof(TileType.Stone) < 50);
        }

        /// <summary>The daylight under a roof four blocks thick, as wide as the map.</summary>
        private static int LightUnderRoof(TileType type)
        {
            var map = TestHelper.CreateTestMap();
            for (int x = 0; x < Global.MapWidth; x++)
                for (int y = 2; y < 6; y++) map.SetTile(map.GetTileAt(x, y), (int)type);

            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, Global.MapWidth, Global.MapHeight), Layer.Underground, 0, Color.White);
            return map.GetTileAt(X, Y).GetLight().R;
        }
    }
}
