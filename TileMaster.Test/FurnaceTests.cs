using Microsoft.Xna.Framework;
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
    public class FurnaceTests : IDisposable
    {
        private const int X = 10;
        private const int Y = 10;

        private static readonly List<Recipe> Recipes = LoadRecipes();

        private static List<Recipe> LoadRecipes()
        {
            TestHelper.Initialize();
            return new CraftingManager().Recipes;
        }

        public FurnaceTests()
        {
            TestHelper.Initialize();
            StationManager.Clear();
            Global.HeldItem = null;
        }

        public void Dispose()
        {
            StationManager.Clear();
            Global.HeldItem = null;
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static int Id(int x, int y) => y * Global.MapWidth + x;

        private static ProcessingStation CreateFurnace(int stone)
        {
            var station = new ProcessingStation("Furnace");
            station.Inputs[0] = new InventoryItem(Get(Items.Stone), stone);
            return station;
        }

        private static Map.Map CreateMapWithFurnace(out ProcessingStation station)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(X, Y + 3), (int)TileType.Stone);
            Assert.True(map.PlaceItem(1, Id(X, Y), Get(Items.Furnace)));
            station = StationManager.Get(map.GetTileAt(X, Y).ContainerId)!;
            Assert.NotNull(station);
            return map;
        }

        [Fact]
        public void ReferenceData_IsIndexedById()
        {
            for (int i = 0; i < Global.ReferenceItems.Count; i++) Assert.Equal(i, Global.ReferenceItems[i].Id);
            for (int i = 0; i < Global.ReferenceTiles.Count; i++) Assert.Equal(i, Global.ReferenceTiles[i].TileId);
        }

        [Fact]
        public void Furnace_TakesTwoByThreeTilesAndSharesOneStation()
        {
            var map = CreateMapWithFurnace(out var station);

            for (int x = 0; x < 2; x++)
                for (int y = 0; y < 3; y++)
                    Assert.Equal(station.Id, map.GetTileAt(X + x, Y + y).ContainerId);
            Assert.False(map.SetTile(1, Id(X + 1, Y + 2), (int)TileType.Stone));
        }

        [Fact]
        public void EachBrick_TakesHalfASecond()
        {
            var station = CreateFurnace(3);

            station.Update(0.4, Recipes);
            Assert.True(station.IsWorking);
            Assert.Equal(0.8, station.Progress, 3);
            Assert.Equal(3, station.Inputs[0].Quantity);
            Assert.Null(station.Outputs[0]);

            station.Update(0.1001, Recipes);
            Assert.Equal(2, station.Inputs[0].Quantity);
            Assert.Equal((int)Items.StoneBrick, station.Outputs[0].ItemId);
            Assert.Equal(1, station.Outputs[0].Quantity);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(144)]
        public void Speed_DoesNotDependOnTheFramerate(int framesPerSecond)
        {
            var station = CreateFurnace(100);
            // A bit past 10 seconds, to not depend on rounding
            for (int i = 0; i <= framesPerSecond * 10; i++) station.Update(1.0 / framesPerSecond, Recipes);

            Assert.Equal(20, station.Outputs[0].Quantity);
            Assert.Equal(80, station.Inputs[0].Quantity);
        }

        [Fact]
        public void Furnace_StopsWhenItRunsOut()
        {
            var station = CreateFurnace(2);

            station.Update(60, Recipes);

            Assert.False(station.IsWorking);
            Assert.Null(station.Inputs[0]);
            Assert.Equal(2, station.Outputs[0].Quantity);
        }

        [Fact]
        public void Furnace_WaitsWhileTheOutputIsFull()
        {
            var station = CreateFurnace(5);
            int stack = Get(Items.StoneBrick).StackSize;
            station.Outputs[0] = new InventoryItem(Get(Items.StoneBrick), stack - 1);

            station.Update(60, Recipes);
            Assert.False(station.IsWorking);
            Assert.Equal(4, station.Inputs[0].Quantity);
            Assert.Equal(stack, station.Outputs[0].Quantity);

            station.Outputs[0] = null;
            station.Update(0.1, Recipes);
            Assert.True(station.IsWorking);
        }

        [Fact]
        public void TakingTheInputOut_CancelsTheCraft()
        {
            var station = CreateFurnace(1);
            station.Update(0.4, Recipes);

            station.Inputs[0] = null;
            station.Update(0.4, Recipes);

            Assert.False(station.IsWorking);
            Assert.Equal(0, station.Progress);
            Assert.Null(station.Outputs[0]);
        }

        [Fact]
        public void ItemsWithoutARecipe_StayAsTheyAre()
        {
            var station = new ProcessingStation("Furnace");
            station.Inputs[0] = new InventoryItem(Get(Items.Dirt), 50);

            station.Update(60, Recipes);

            Assert.False(station.IsWorking);
            Assert.Equal(50, station.Inputs[0].Quantity);
        }

        [Fact]
        public void Recipes_CanTakeSeveralIngredientsFromSeveralSlots()
        {
            var recipe = new Recipe("Test", (int)Items.StoneBrick, 2, "Furnace", processingTime: 1);
            recipe.Ingredients.Add(new Ingredient((int)Items.Stone, 3));
            recipe.Ingredients.Add(new Ingredient((int)Items.Dirt, 1));
            var station = new ProcessingStation("Furnace", inputSlots: 9);
            station.Inputs[0] = new InventoryItem(Get(Items.Stone), 2);
            station.Inputs[4] = new InventoryItem(Get(Items.Stone), 2);
            station.Update(1, new[] { recipe });
            Assert.Null(station.Outputs[0]);

            station.Inputs[8] = new InventoryItem(Get(Items.Dirt), 1);
            station.Update(1, new[] { recipe });

            Assert.Equal(2, station.Outputs[0].Quantity);
            Assert.Null(station.Inputs[0]);
            Assert.Equal(1, station.Inputs[4].Quantity);
            Assert.Null(station.Inputs[8]);
        }

        [Fact]
        public void FurnaceRecipes_AreNotCraftedByHand()
        {
            var player = new Player();
            player.AddItem(Get(Items.Stone), 100);

            var recipes = new CraftingManager().GetAvailableRecipes(player, "Crafting Table");

            Assert.Contains(recipes, r => r.Name == "Furnace");
            Assert.DoesNotContain(recipes, r => r.Name == "Stone Brick");
        }

        [Fact]
        public void Manager_ReportsWhenAFireIsLitOrGoesOut()
        {
            var station = StationManager.Create("Furnace");
            Assert.False(StationManager.Update(0.1, Recipes));

            station.Inputs[0] = new InventoryItem(Get(Items.Stone), 1);
            Assert.True(StationManager.Update(0.1, Recipes));
            Assert.False(StationManager.Update(0.1, Recipes));
            Assert.True(StationManager.Update(1, Recipes));
        }

        [Fact]
        public void Mining_GivesBackTheFurnaceAndItsContents()
        {
            var map = CreateMapWithFurnace(out var station);
            station.Inputs[0] = new InventoryItem(Get(Items.Stone), 7);
            station.Outputs[0] = new InventoryItem(Get(Items.StoneBrick), 5);
            var spilled = new List<InventoryItem>();

            // Any of its tiles will do
            var dropped = map.PerformActionOnTile(1, Id(X + 1, Y + 2), ToolAction.MineBlock, null, spilled);

            Assert.Equal("Furnace", Assert.Single(dropped).Name);
            Assert.Equal(new[] { ((int)Items.Stone, 7), ((int)Items.StoneBrick, 5) }, spilled.Select(s => (s.ItemId, s.Quantity)));
            Assert.Null(StationManager.Get(station.Id));
            Assert.Null(map.GetTileAt(X, Y).ContainerId);
        }

        [Fact]
        public void Light_IsOnlyOnWhileWorkingAndTheSameOnBothSides()
        {
            var map = CreateMapWithFurnace(out var station);
            // Rock everywhere except for the row of the fire, so there is no sunlight
            foreach (var chunk in map.Chunks)
            {
                foreach (var tile in chunk.Tiles.Where(t => t.Y < 5)) map.SetTile(tile, (int)TileType.Stone);
                foreach (var wall in chunk.BackgroundTiles) wall.TileId = (int)TileType.Stone;
            }
            var region = new Rectangle(0, 0, Global.MapWidth, Global.MapHeight);
            int LightAt(int x) => map.GetTileAt(x, Y + 2).GetLight().R;

            map.tileShadeMgr.ComputeLighting(region, Layer.Underground, 0, Color.White);
            Assert.Equal(0, LightAt(X));

            station.Inputs[0] = new InventoryItem(Get(Items.Stone), 1);
            StationManager.Update(0.1, Recipes);
            map.tileShadeMgr.ComputeLighting(region, Layer.Underground, 0, Color.White);
            Assert.InRange(LightAt(X), 200, 255);
            Assert.InRange(LightAt(X - 3), 100, LightAt(X));
            Assert.InRange(Math.Abs(LightAt(X - 3) - LightAt(X + 4)), 0, 20);

            StationManager.Update(1, Recipes);
            map.tileShadeMgr.ComputeLighting(region, Layer.Underground, 0, Color.White);
            Assert.Equal(0, LightAt(X));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void Light_AtTheEdgeOfTheRegionDoesNotFail(int cut)
        {
            var map = CreateMapWithFurnace(out var station);
            station.Inputs[0] = new InventoryItem(Get(Items.Stone), 1);
            StationManager.Update(0.1, Recipes);

            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, X + 1, Y + cut), Layer.Underground, 0, Color.White);
            map.tileShadeMgr.ComputeLighting(new Rectangle(X + 1, Y + cut, 10, 10), Layer.Underground, 0, Color.White);
        }

        [Fact]
        public void SavingAndLoading_KeepsTheContentsAndProgress()
        {
            var map = CreateMapWithFurnace(out var station);
            station.Inputs[0] = new InventoryItem(Get(Items.Stone), 7);
            StationManager.Update(0.7, Recipes);
            SaveDataManager.SaveGame(new WorldData { WorldWidth = 2, WorldHeight = 2 }, new Dictionary<int, Chunk> { { 1, map.Chunks[0] } });
            StationManager.Clear();

            SaveDataManager.LoadGame();
            var tile = SaveDataManager.LoadChunk(1).Tiles[Y * Global.ChunkSize + X];
            var loaded = StationManager.Get(tile.ContainerId)!;

            Assert.NotNull(loaded);
            Assert.True(tile.IsPlacedItemActive);
            Assert.Equal(0.4, loaded.Progress, 3);
            Assert.Equal(6, loaded.Inputs[0].Quantity);
            Assert.Same(Get(Items.Stone), loaded.Inputs[0].Item);
            Assert.Equal(1, loaded.Outputs[0].Quantity);
            StationManager.Update(60, Recipes);
            Assert.Equal(7, loaded.Outputs[0].Quantity);
        }

        [Fact]
        public void StoneBrick_CanBePlacedAndMined()
        {
            var map = TestHelper.CreateTestMap();
            Assert.True(map.SetTile(1, Id(X, Y), Get(Items.StoneBrick).TileId));
            Assert.True(map.GetTileAt(X, Y).IsSolid);
            Assert.Equal(Global.AtlasMap["StoneBrick1"].Rectangle, map.GetTileAt(X, Y).SourceRectangle);

            Assert.Equal("Stone Brick", Assert.Single(map.PerformActionOnTile(1, Id(X, Y), ToolAction.MineBlock)).Name);
        }

        [Fact]
        public void Sandstone_IsBakedIntoItsBrick_WhichCanBePlacedAndMined()
        {
            var map = TestHelper.CreateTestMap();
            var station = new ProcessingStation("Furnace");
            station.Inputs[0] = new InventoryItem(Get(Items.Sandstone), 3);
            station.Update(60, Recipes);
            Assert.Equal(((int)Items.SandstoneBrick, 3), (station.Outputs[0].ItemId, station.Outputs[0].Quantity));

            Assert.True(map.SetTile(1, Id(X, Y), Get(Items.SandstoneBrick).TileId));
            Assert.Equal(Global.AtlasMap["SandstoneBrick1"].Rectangle, map.GetTileAt(X, Y).SourceRectangle);
            Assert.Same(Get(Items.SandstoneBrick), Assert.Single(map.PerformActionOnTile(1, Id(X, Y), ToolAction.MineBlock)));
        }

        #region Slots
        private static ItemSlot CreateSlot(InventoryItem? content, bool takeOnly = false) =>
            new(new Dictionary<int, InventoryItem> { [0] = content! }, 0, takeOnly);

        [Fact]
        public void RightClick_PutsInOneItemOrTakesHalf()
        {
            var slot = CreateSlot(null);
            Global.HeldItem = new InventoryItem(Get(Items.Stone), 2);

            slot.MovePart();
            Assert.Equal((1, 1), (slot.Inventory[0].Quantity, Global.HeldItem.Quantity));
            slot.MovePart();
            Assert.Equal(2, slot.Inventory[0].Quantity);
            Assert.Null(Global.HeldItem);

            slot.Inventory[0].Quantity = 5;
            slot.MovePart();
            Assert.Equal((2, 3), (slot.Inventory[0].Quantity, Global.HeldItem.Quantity));
        }

        [Fact]
        public void Stacks_DoNotGrowPastTheirLimit()
        {
            int stack = Get(Items.Stone).StackSize;
            var slot = CreateSlot(new InventoryItem(Get(Items.Stone), stack - 1));
            Global.HeldItem = new InventoryItem(Get(Items.Stone), 3);

            slot.MoveStack();
            slot.MovePart();

            Assert.Equal(stack, slot.Inventory[0].Quantity);
            Assert.Equal(2, Global.HeldItem.Quantity);
        }

        [Fact]
        public void OutputSlot_OnlyGivesItems()
        {
            var slot = CreateSlot(null, takeOnly: true);
            var stone = Global.HeldItem = new InventoryItem(Get(Items.Stone), 3);
            slot.MoveStack();
            slot.MovePart();
            Assert.Null(slot.Inventory[0]);

            slot.Inventory[0] = new InventoryItem(Get(Items.StoneBrick), 4);
            slot.MoveStack();
            Assert.Equal((4, 3), (slot.Inventory[0].Quantity, stone.Quantity));
            Assert.Same(stone, Global.HeldItem);

            Global.HeldItem = new InventoryItem(Get(Items.StoneBrick), 1);
            slot.MoveStack();
            Assert.Null(slot.Inventory[0]);
            Assert.Equal(5, Global.HeldItem.Quantity);
        }
        #endregion
    }
}
