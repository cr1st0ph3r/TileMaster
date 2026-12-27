using Newtonsoft.Json;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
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

            Assert.Equal("Test", recipe.Name);
            Assert.Equal("Furnace", recipe.RequiredStation);
            Assert.Equal((int)Items.StoneBrick, recipe.OutputItemId);
            Assert.Equal(4, recipe.OutputQuantity);
            Assert.Equal(1.5, recipe.ProcessingTime);
            Assert.Equal(new[] { ((int)Items.Stone, 3), ((int)Items.Dirt, 2) }, recipe.Ingredients.Select(i => (i.ItemId, i.Quantity)));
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
