using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class WoodenBlockTests
    {
        private const int X = 5;
        private const int Y = 5;

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Item _block = Global.ReferenceItems[(int)Items.WoodenBlock];

        [Fact]
        public void IsMadeByHandFromWood()
        {
            var player = new Player();
            player.AddItem(Global.ReferenceItems[(int)Items.Wood], 1);

            var recipe = Assert.Single(new CraftingManager().GetAvailableRecipes(player), r => r.OutputItemId == _block.Id);

            Assert.Equal(5, recipe.OutputQuantity);
            var ingredient = Assert.Single(recipe.Ingredients);
            Assert.Equal(((int)Items.Wood, 1), (ingredient.ItemId, ingredient.Quantity));
        }

        [Fact]
        public void IsASolidBlock_ThatGivesItselfBackWhenMined()
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(_map.GetTileAt(X, Y + 1), (int)TileType.Stone);

            Assert.True(_map.PlaceTile(1, tile.GlobalId, _block.TileId));
            Assert.Equal((int)TileType.WoodenBlock, tile.TileId);
            Assert.True(tile.IsSolid && tile.IsOccupied);
            Assert.Equal(Global.AtlasMap["WoodenBlock1"].Rectangle, tile.SourceRectangle);
            Assert.Equal("Block", ItemDetails.For(_block, Global.ReferenceItems, new CraftingManager().Recipes).Kind);

            var pickaxe = Global.ReferenceItems[(int)Items.Pickaxe];
            Assert.Same(_block, Assert.Single(_map.PerformActionOnTile(1, tile.GlobalId, ToolAction.MineBlock, pickaxe)));
            Assert.Equal((int)TileType.Air, tile.TileId);
        }

        [Fact]
        public void Hammer_GoesThroughTheFourSlopes_EachWithItsOwnTexture_AndBack()
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(tile, (int)TileType.WoodenBlock);
            var full = tile.SourceRectangle;

            var slopes = new HashSet<Microsoft.Xna.Framework.Rectangle?>();
            for (int rotation = 0; rotation < 4; rotation++)
            {
                _map.HammerTile(tile);
                Assert.True(tile.IsSlope);
                Assert.Equal(rotation, tile.SlopeRotation);
                Assert.True(slopes.Add(tile.SourceRectangle));
            }
            Assert.DoesNotContain(full, slopes);

            _map.HammerTile(tile);
            _map.UpdateModifiedTiles();
            Assert.False(tile.IsSlope);
            Assert.Equal(0f, tile.Rotation);
            Assert.Equal(full, tile.SourceRectangle);
        }

        [Fact]
        public void MiningASlope_GivesTheBlockBack()
        {
            var tile = _map.GetTileAt(X, Y);
            _map.SetTile(tile, (int)TileType.WoodenBlock);
            _map.HammerTile(tile);

            Assert.Same(_block, Assert.Single(_map.PerformActionOnTile(1, tile.GlobalId, ToolAction.MineBlock, Global.ReferenceItems[(int)Items.Pickaxe])));
            Assert.False(tile.IsSlope);
        }
    }
}
