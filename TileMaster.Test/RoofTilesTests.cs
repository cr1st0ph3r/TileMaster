using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class RoofTilesTests
    {
        private const int X = 5;
        private const int Y = 5;

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Item _block = Global.ReferenceItems[(int)Items.RoofTiles];

        [Fact]
        public void AreBakedFromClay()
        {
            var station = new ProcessingStation("Furnace");
            station.Inputs[0] = new InventoryItem(Global.ReferenceItems[(int)Items.Clay], 3);

            station.Update(1.5, new CraftingManager().Recipes);

            Assert.Equal(((int)Items.RoofTiles, 3), (station.Outputs[0].ItemId, station.Outputs[0].Quantity));
            Assert.Null(station.Inputs[0]);
        }

        [Fact]
        public void AreASolidBlock_ThatGivesItselfBackWhenMined()
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(_map.GetTileAt(X, Y + 1), (int)TileType.Stone);

            Assert.True(_map.PlaceTile(1, tile.GlobalId, _block.TileId));
            Assert.Equal((int)TileType.RoofTiles, tile.TileId);
            Assert.True(tile.IsSolid && tile.IsOccupied);
            Assert.Equal(Global.AtlasMap["RoofTiles1"].Rectangle, tile.SourceRectangle);

            var pickaxe = Global.ReferenceItems[(int)Items.Pickaxe];
            Assert.Same(_block, Assert.Single(_map.PerformActionOnTile(1, tile.GlobalId, ToolAction.MineBlock, pickaxe)));
            Assert.Equal((int)TileType.Air, tile.TileId);
        }

        [Fact]
        public void Hammer_GoesThroughTheFourSlopes_EachWithItsOwnTexture_AndBack()
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(tile, (int)TileType.RoofTiles);
            var full = tile.SourceRectangle;

            foreach (var texture in new[] { "RoofTilesSlope", "RoofTilesSlope1", "RoofTilesSlope2", "RoofTilesSlope3" })
            {
                _map.HammerTile(tile);
                Assert.True(tile.IsSlope);
                Assert.Equal(Global.AtlasMap[texture].Rectangle, tile.SourceRectangle);
            }

            _map.HammerTile(tile);
            Assert.False(tile.IsSlope);
            Assert.Equal(full, tile.SourceRectangle);
        }
    }
}
