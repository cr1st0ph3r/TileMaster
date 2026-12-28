using System.Text;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class MetalTests
    {
        public MetalTests()
        {
            TestHelper.Initialize();
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        [Fact]
        public void EveryItem_IsAtItsIdInTheList()
        {
            Assert.All(Enum.GetValues<Items>(), item => Assert.Equal((int)item, Get(item).Id));
            Assert.Equal(Enum.GetValues<Items>().Length, Global.ReferenceItems.Count);
        }

        [Theory]
        [InlineData(TileType.CopperOre, Items.CopperOre)]
        [InlineData(TileType.TinOre, Items.TinOre)]
        [InlineData(TileType.VoidOre, Items.VoidOre)]
        public void Ores_GiveThemselvesBackWhenMined_AndHaveThreeTextures(TileType type, Items item)
        {
            var map = TestHelper.CreateTestMap();
            var tile = map.GetTileAt(5, 5);
            map.SetTile(tile, (int)type);

            Assert.Same(Get(item), Assert.Single(TestHelper.Mine(map, tile, Get(Items.VoidPickaxe))));
            Assert.Equal(3, Global.AtlasMap[type + "1"].AlternativeRectangles.Distinct().Count());
        }

        [Fact]
        public void Furnace_MakesBronze_FromTheOresUp()
        {
            var recipes = new CraftingManager().Recipes;
            var furnace = new StationManager().Create("Furnace");
            InventoryItem Smelt(Items first, int quantity, Items? second = null, int secondQuantity = 0)
            {
                furnace.Inputs[0] = new InventoryItem(Get(first), quantity);
                if (second is Items other) furnace.Inputs[1] = new InventoryItem(Get(other), secondQuantity);
                furnace.Update(60, recipes);
                var output = furnace.Outputs[0];
                furnace.Outputs[0] = null;
                return output;
            }

            Assert.Equal(((int)Items.CopperIngot, 3), (Smelt(Items.CopperOre, 6) is var copper ? copper.ItemId : 0, copper.Quantity));
            Assert.Equal(((int)Items.TinIngot, 1), (Smelt(Items.TinOre, 2) is var tin ? tin.ItemId : 0, tin.Quantity));

            Assert.Equal(((int)Items.VoidIngot, 1), (Smelt(Items.VoidOre, 2) is var metal ? metal.ItemId : 0, metal.Quantity));

            // In either order, and one metal alone makes nothing
            Assert.Null(Smelt(Items.CopperIngot, 3));
            var bronze = Smelt(Items.TinIngot, 1, Items.CopperIngot, 3);
            Assert.Equal(((int)Items.BronzeIngot, 4), (bronze.ItemId, bronze.Quantity));
            Assert.Empty(furnace.GetContents());
        }

        [Fact]
        public void FurnacesSavedWithOneInput_GetTheSecond_AndKeepWhatTheyHad()
        {
            var id = Guid.NewGuid();
            string json = $$"""{"{{id}}":{"Id":"{{id}}","Type":"Furnace","Inputs":{"0":{"ItemId":2,"Quantity":7} },"Outputs":{"0":null},"Elapsed":0,"Duration":0} }""";
            var stations = new StationManager();
            stations.Load(new MemoryStream(Encoding.UTF8.GetBytes(json)));

            var furnace = stations.Get(id);
            Assert.Equal(new[] { 0, 1 }, furnace.Inputs.Keys.Order());
            Assert.Equal(("Stone", 7), (furnace.Inputs[0].Item.Name, furnace.Inputs[0].Quantity));
            Assert.Null(furnace.Inputs[1]);
        }

        [Fact]
        public void BetterMetals_MakeBetterTools()
        {
            Assert.Equal(new[] { 15, 20, 26, 32, 42 }, new[] { Items.CopperSword, Items.BronzeSword, Items.IronSword, Items.SteelSword, Items.VoidSword }.Select(i => Get(i).WeaponDamage));
            Assert.Equal(new[] { 20, 30, 40, 50, 70 }, new[] { Items.Pickaxe, Items.CopperPickaxe, Items.BronzePickaxe, Items.IronPickaxe, Items.VoidPickaxe }.Select(i => Get(i).ToolPower));
        }

        [Fact]
        public void CopperPickaxe_IsWorseThanTheIronOne_InEverything()
        {
            var copper = Get(Items.CopperPickaxe);
            var iron = Get(Items.IronPickaxe);
            Assert.True(copper.ToolPower < iron.ToolPower);
            Assert.True(copper.UseTime > iron.UseTime);
            Assert.True(copper.SwingTime > iron.SwingTime);
        }

        [Theory]
        [InlineData(Items.Pickaxe, 3)]
        [InlineData(Items.CopperPickaxe, 2)]
        [InlineData(Items.BronzePickaxe, 2)]
        [InlineData(Items.IronPickaxe, 1)]
        public void BetterPickaxes_BreakStoneWithFewerBlows(Items pickaxe, int expected)
        {
            var map = TestHelper.CreateTestMap();
            var tile = map.GetTileAt(5, 5);
            map.SetTile(tile, (int)TileType.Stone);

            int blows = 0;
            while (tile.TileId == (int)TileType.Stone && blows < 10)
            {
                map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, Get(pickaxe));
                blows++;
            }
            Assert.Equal(expected, blows);
        }

        [Theory]
        [InlineData("Copper")]
        [InlineData("Bronze")]
        [InlineData("Iron")]
        [InlineData("Void")]
        public void Tools_AreMadeAtTheAnvil_FromIngotsAndWood(string metal)
        {
            var recipes = new CraftingManager().Recipes;
            foreach (var (tool, ingots, wood) in new[] { ("Sword", 6, 1), ("Pickaxe", 8, 3) })
            {
                var recipe = Assert.Single(recipes, r => Global.ReferenceItems[r.OutputItemId].Name == $"{metal} {tool}");
                Assert.Equal("Anvil", recipe.RequiredStation);
                Assert.Equal(new[] { ($"{metal} Ingot", ingots), ("Wood", wood) },
                    recipe.Ingredients.Select(i => (Global.ReferenceItems[i.ItemId].Name, i.Quantity)));
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Ores_AreDeeperTheBetterTheMetal_AndEnoughForASet(int seed)
        {
            // the size of a real world; other tests shrink the map
            var world = new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel);
            WorldGenerator.Generate(world, WorldGenerator.CreateDefaultPasses());

            var rows = new Dictionary<TileType, List<int>> { [TileType.CopperOre] = new(), [TileType.TinOre] = new(), [TileType.IronOre] = new() };
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height; y++)
                    if (rows.TryGetValue((TileType)world.Tiles[x, y], out var found)) found.Add(y);

            // 40 ores make the armor, and there is more than enough for everything else
            Assert.All(rows, r => Assert.True(r.Value.Count > 400, $"{r.Value.Count} {r.Key}"));
            Assert.True(rows[TileType.CopperOre].Average() < rows[TileType.TinOre].Average());
            Assert.True(rows[TileType.TinOre].Average() < rows[TileType.IronOre].Average());
        }
    }
}
