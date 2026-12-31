using Newtonsoft.Json;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class RecipeTests
    {
        public RecipeTests()
        {
            TestHelper.Initialize();
        }

        private static List<Recipe> Parse(string json) => DataLoader.ParseRecipes(json, Global.ReferenceItems);

        [Fact]
        public void RecipesFile_IsValid()
        {
            // Loading throws if any recipe is wrong
            Assert.NotEmpty(new CraftingManager().Recipes);
        }

        [Theory]
        [InlineData("Anvil")]
        [InlineData("Crafting Table")]
        public void Stations_ListTheirOwnRecipesFirst_InTheOrderOfTheFile(string station)
        {
            var crafting = new CraftingManager();
            var own = crafting.Recipes.Where(r => r.RequiredStation == station).ToList();
            var byHand = crafting.Recipes.Where(r => r.RequiredStation == null).ToList();
            Assert.NotEmpty(own);
            Assert.NotEmpty(byHand);

            Assert.Equal(own.Concat(byHand), crafting.GetRecipes(station));
            Assert.Equal(byHand, crafting.GetRecipes());
        }

        [Fact]
        public void Parse_ReadsEveryProperty()
        {
            var recipe = Assert.Single(Parse("""
                [{ "Name": "Test", "Station": "Furnace", "Ingredients": { "Stone": 3, "Dirt": 2 }, "Output": "Stone Brick", "OutputQuantity": 4, "Time": 1.5 }]
                """));
            Assert.Equal(1, recipe.RequiredLevel);

            Assert.Equal("Test", recipe.Name);
            Assert.Equal("Furnace", recipe.RequiredStation);
            Assert.Equal((int)Items.StoneBrick, recipe.OutputItemId);
            Assert.Equal(4, recipe.OutputQuantity);
            Assert.Equal(1.5, recipe.ProcessingTime);
            Assert.Equal(new[] { ((int)Items.Stone, 3), ((int)Items.Dirt, 2) }, recipe.Ingredients.Select(i => (i.ItemId, i.Quantity)));
        }

        [Fact]
        public void LockedRecipe_IsListed_ButNotMadeBelowItsLevel()
        {
            var crafting = new CraftingManager();
            var recipe = Assert.Single(Parse("""[{ "Name": "Test", "Level": 4, "Ingredients": { "Stone": 3 }, "Output": "Chest" }]"""));
            var player = new Player();
            player.AddItem(Global.ReferenceItems[(int)Items.Stone], 3);

            player.RestoreLevel(3);
            Assert.False(crafting.Craft(player, recipe));
            Assert.Equal(3, crafting.GetTotalItemQuantity(player, (int)Items.Stone));
            player.RestoreLevel(4);
            Assert.True(crafting.Craft(player, recipe));

            Assert.Contains(crafting.GetRecipes("Crafting Table"), r => r.Name == "Slime Slayer");
        }

        [Fact]
        public void OnlySpecialRecipes_NeedALevel()
        {
            var locked = new CraftingManager().Recipes.Where(r => r.RequiredLevel > 1).ToDictionary(r => r.Name, r => r.RequiredLevel);
            Assert.Equal(new Dictionary<string, int>
            {
                ["Slime Slayer"] = 3,
                ["Cactus Helmet"] = 5, ["Cactus Chestplate"] = 5, ["Cactus Leggings"] = 5, ["Cactus Boots"] = 5, ["Cactus Gloves"] = 5,
                ["Greater Healing Potion"] = 8, ["Lava Ward Potion"] = 10
            }, locked);
        }

        [Fact]
        public void Parse_OnlyNeedsNameIngredientsAndOutput()
        {
            var recipe = Assert.Single(Parse("""[{ "Name": "Test", "Ingredients": { "Stone": 3 }, "Output": "Chest" }]"""));

            Assert.Null(recipe.RequiredStation);
            Assert.Equal(1, recipe.OutputQuantity);
            Assert.Equal(0, recipe.ProcessingTime);
        }

        [Theory]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stnoe": 1 }, "Output": "Chest" }""", "Stnoe")]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stone": 1 }, "Output": "Chset" }""", "Chset")]
        [InlineData("""{ "Name": "Test", "Station": "Avnil", "Ingredients": { "Stone": 1 }, "Output": "Chest" }""", "Avnil")]
        [InlineData("""{ "Name": "Test", "Station": "Dirt", "Ingredients": { "Stone": 1 }, "Output": "Chest" }""", "not a station")]
        [InlineData("""{ "Name": "Test", "Station": "Chest", "Ingredients": { "Stone": 1 }, "Output": "Chest" }""", "not a station")]
        [InlineData("""{ "Name": "Test", "Station": "Furnace", "Ingredients": { "Stone": 1 }, "Output": "Chest" }""", "Time")]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stone": 1 }, "Output": "Chest", "Level": 0 }""", "Level")]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stone": 1 }, "Output": "Chest", "Level": 31 }""", "Level")]
        [InlineData("""{ "Name": "Test", "Station": "Furnace", "Ingredients": { "Stone": 1 }, "Output": "Chest", "Time": 1, "Level": 2 }""", "without the player")]
        [InlineData("""{ "Name": "Test", "Ingredients": {}, "Output": "Chest" }""", "no ingredients")]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stone": 0 }, "Output": "Chest" }""", "Stone")]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Any Wood": 1, "Palm Wood": 1 }, "Output": "Chest" }""", "Palm Wood")]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stone": 1 }, "Output": "Chest", "OutputQuantity": 0 }""", "OutputQuantity")]
        public void Parse_SaysWhichRecipeIsWrong(string recipe, string problem)
        {
            var exception = Assert.Throws<InvalidDataException>(() => Parse($"[{recipe}]"));

            Assert.Contains("\"Test\"", exception.Message);
            Assert.Contains(problem, exception.Message);
        }

        [Fact]
        public void Parse_RejectsRepeatedNames()
        {
            const string Recipe = """{ "Name": "Test", "Ingredients": { "Stone": 1 }, "Output": "Chest" }""";

            Assert.Throws<InvalidDataException>(() => Parse($"[{Recipe}, {Recipe}]"));
        }

        [Theory]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stone": 1 } }""")]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stone": 1 }, "Output": "Chest", "Sation": "Anvil" }""")]
        [InlineData("""{ "Name": "Test", "Ingredients": { "Stone": 1, "Stone": 2 }, "Output": "Chest" }""")]
        public void Parse_RejectsMissingUnknownAndRepeatedProperties(string recipe)
        {
            Assert.ThrowsAny<JsonException>(() => Parse($"[{recipe}]"));
        }

        [Fact]
        public void Coal_IsMadeFromAnyWoodInTheFurnace_AndUsedForBombs()
        {
            var recipes = new CraftingManager().Recipes;
            var furnace = new ProcessingStation("Furnace", 2);
            furnace.Inputs[0] = new InventoryItem(Global.ReferenceItems[(int)Items.Wood], 2);
            furnace.Inputs[1] = new InventoryItem(Global.ReferenceItems[(int)Items.PalmWood], 1);

            furnace.Update(60, recipes);

            Assert.Equal((int)Items.Coal, furnace.Outputs[0].ItemId);
            Assert.Equal(3, furnace.Outputs[0].Quantity);
            Assert.Contains(recipes.Single(r => r.OutputItemId == (int)Items.Bomb).Ingredients, i => i.Accepts((int)Items.Coal));
        }

        [Fact]
        public void CraftAll_UsesUpTheIngredients()
        {
            var crafting = new CraftingManager();
            var recipe = Assert.Single(Parse("""[{ "Name": "Test", "Ingredients": { "Stone": 3, "Any Wood": 1 }, "Output": "Torch", "OutputQuantity": 2 }]"""));
            var player = new Player();
            player.AddItem(Global.ReferenceItems[(int)Items.Stone], 14);
            player.AddItem(Global.ReferenceItems[(int)Items.Wood], 3);
            player.AddItem(Global.ReferenceItems[(int)Items.PalmWood], 3);

            Assert.Equal(4, crafting.CraftAll(player, recipe));

            Assert.Equal(8, crafting.GetTotalItemQuantity(player, (int)Items.Torch));
            Assert.Equal(2, crafting.GetTotalItemQuantity(player, (int)Items.Stone));
            Assert.Equal(2, crafting.GetOwnedQuantity(player, recipe.Ingredients[1]));
            Assert.Equal(0, crafting.CraftAll(player, new Recipe("Locked", 0, 1) { RequiredLevel = 30, Ingredients = recipe.Ingredients }));
        }

        [Fact]
        public void CraftAll_Ends_WhenTheRecipeGivesBackItsIngredient()
        {
            var crafting = new CraftingManager();
            var recipe = Assert.Single(Parse("""[{ "Name": "Test", "Ingredients": { "Stone": 1 }, "Output": "Stone" }]"""));
            var player = new Player();
            player.AddItem(Global.ReferenceItems[(int)Items.Stone], 5);

            Assert.Equal(5, crafting.CraftAll(player, recipe));
        }

        [Fact]
        public void CraftAll_StopsWhenTheInventoryIsFull()
        {
            var crafting = new CraftingManager();
            int dropped = 0;
            crafting.NoRoom += (_, _, left, _) => dropped += left;
            var recipe = Assert.Single(Parse("""[{ "Name": "Test", "Ingredients": { "Stone": 1 }, "Output": "Torch", "OutputQuantity": 4 }]"""));
            var player = new Player();
            var stone = Global.ReferenceItems[(int)Items.Stone];
            player.AddItem(Global.ReferenceItems[(int)Items.Torch], Global.ReferenceItems[(int)Items.Torch].StackSize - 6);
            player.AddItem(stone, player.GetRoomFor(stone));
            int before = crafting.GetTotalItemQuantity(player, stone.Id);

            Assert.Equal(2, crafting.CraftAll(player, recipe)); // room for 6 of the 8

            Assert.Equal(2, dropped);
            Assert.Equal(before - 2, crafting.GetTotalItemQuantity(player, stone.Id));
        }

        [Fact]
        public void AnvilRecipes_AreOnlyAvailableAtTheAnvil()
        {
            var player = new Player();
            player.AddItem(Global.ReferenceItems[(int)Items.IronIngot], 12);
            player.AddItem(Global.ReferenceItems[(int)Items.Wood], 1);
            var crafting = new CraftingManager();

            Assert.Contains(crafting.GetAvailableRecipes(player, "Anvil"), r => r.Name == "Steel Sword");
            Assert.DoesNotContain(crafting.GetAvailableRecipes(player, "Workbench"), r => r.Name == "Steel Sword");
            Assert.DoesNotContain(crafting.GetAvailableRecipes(player), r => r.Name == "Steel Sword");
        }
    }
}
