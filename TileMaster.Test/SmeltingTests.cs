using System.Text;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class SmeltingTests
    {
        private readonly CraftingManager _crafting;

        public SmeltingTests()
        {
            TestHelper.Initialize();
            _crafting = new CraftingManager();
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static ProcessingStation CreateFurnace(Items item, Enchantment? enchantment = null)
        {
            var furnace = new StationManager().Create("Furnace");
            furnace.Inputs[0] = new InventoryItem(Get(item), 1) { Enchantment = enchantment };
            return furnace;
        }

        private static string Describe(IEnumerable<InventoryItem> contents) => string.Join(", ", contents.Select(s => $"{s.Quantity} {s.Item.Name}"));

        [Theory]
        [InlineData(Items.CopperHelmet, "2 Copper Ingot")]
        [InlineData(Items.CopperBoots, "1 Copper Ingot")]     // of 3, rounded down
        [InlineData(Items.IronSword, "3 Iron Ingot")]         // the wood burns
        [InlineData(Items.VoidPickaxe, "4 Void Ingot")]
        [InlineData(Items.RingOfVigor, "1 Bronze Ingot")]     // half a ruby is none
        [InlineData(Items.Anvil, "10 Stone")]
        [InlineData(Items.LightPost, "2 Iron Ingot, 1 Glass")]
        [InlineData(Items.Lantern, "5 Granite, 2 Stone Brick")]
        public void CraftedItems_GiveBackHalfOfWhatSurvivesTheFire(Items item, string expected)
        {
            var furnace = CreateFurnace(item);

            furnace.Update(SmeltingRules.Seconds - 0.1, _crafting.StationRecipes);
            Assert.True(furnace.IsWorking);
            Assert.All(furnace.Outputs.Values, Assert.Null);

            furnace.Update(0.2, _crafting.StationRecipes);
            Assert.Equal(expected, Describe(furnace.GetContents()));
            Assert.Contains($"Smelts into: {expected}", ItemDetails.For(Get(item), Global.ReferenceItems, _crafting.Recipes).Stats);
        }

        [Theory]
        [InlineData(Items.WoodenHelmet)]
        [InlineData(Items.CactusChestplate)]
        [InlineData(Items.ArcaneTome)]
        [InlineData(Items.HealingPotion)]
        [InlineData(Items.ScrollOfWard)]
        [InlineData(Items.StoneBomb)]
        [InlineData(Items.Ruby)]
        [InlineData(Items.BronzeIngot)]
        [InlineData(Items.MiningHelmet)] // can't be crafted
        public void OtherItems_StayAsTheyAre(Items item)
        {
            var furnace = CreateFurnace(item);

            furnace.Update(60, _crafting.StationRecipes);

            Assert.False(furnace.IsWorking);
            Assert.Equal($"1 {Get(item).Name}", Describe(furnace.GetContents()));
            Assert.DoesNotContain(ItemDetails.For(Get(item), Global.ReferenceItems, _crafting.Recipes).Stats, s => s.StartsWith("Smelts into"));
        }

        [Fact]
        public void EnchantedGear_IsNotSmelted_AndTheOtherSlotGoesOn()
        {
            var furnace = CreateFurnace(Items.CopperBoots, Enchantment.Swiftness);
            furnace.Inputs[1] = new InventoryItem(Get(Items.CopperBoots), 1);

            furnace.Update(60, _crafting.StationRecipes);

            Assert.Equal(Enchantment.Swiftness, furnace.Inputs[0].Enchantment);
            Assert.Null(furnace.Inputs[1]);
            Assert.Equal(1, furnace.Outputs[0].Quantity);
            Assert.DoesNotContain(ItemDetails.For(Get(Items.CopperBoots), Global.ReferenceItems, _crafting.Recipes, Enchantment.Swiftness).Stats, s => s.StartsWith("Smelts into"));
        }

        [Fact]
        public void Smelting_WaitsUntilThereIsRoomForEverything()
        {
            var furnace = CreateFurnace(Items.LightPost);
            furnace.Outputs[1] = new InventoryItem(Get(Items.Stone), 1);
            furnace.Update(60, _crafting.StationRecipes);
            Assert.False(furnace.IsWorking);
            Assert.NotNull(furnace.Inputs[0]);

            // The glass goes to the stack that is there, and the iron to the empty slot
            furnace.Outputs[1] = new InventoryItem(Get(Items.Glass), 1);
            furnace.Update(60, _crafting.StationRecipes);
            Assert.Equal("2 Iron Ingot, 2 Glass", Describe(furnace.GetContents()));
        }

        [Fact]
        public void EveryItem_FitsInTheOutputs_AndNeverGivesMoreThanHalf()
        {
            var smelting = SmeltingRules.GetRecipes(_crafting.Recipes, Global.ReferenceItems);

            Assert.All(smelting, recipe =>
            {
                Assert.InRange(recipe.Outputs.Count(), 1, StationManager.OutputSlots);
                var made = _crafting.Recipes.Where(r => r.OutputItemId == recipe.Ingredients[0].ItemId);
                Assert.All(made, r => Assert.All(recipe.Outputs, o =>
                    Assert.True(o.Quantity * r.OutputQuantity * 2 <= r.Ingredients.Single(i => i.Accepts(o.ItemId)).Quantity, recipe.Name)));
            });
            // All metal gear can be smelted, but not the items of companions
            var gear = _crafting.Recipes.Where(r => Global.ReferenceItems[r.OutputItemId].StackSize == 1 && Global.ReferenceItems[r.OutputItemId].Companion == null && r.Ingredients.Any(i => Global.ReferenceItems[i.ItemId].IsIngot));
            Assert.All(gear, r => Assert.Contains(smelting, s => s.Ingredients[0].ItemId == r.OutputItemId));
            Assert.Equal(_crafting.StationRecipes.Count, _crafting.StationRecipes.Select(r => r.Name).Distinct().Count());
        }

        [Fact]
        public void FurnacesSavedWithOneOutput_GetTheSecond_AndKeepWhatTheyHad()
        {
            var id = Guid.NewGuid();
            string json = $$"""{"{{id}}":{"Id":"{{id}}","Type":"Furnace","Inputs":{"0":null,"1":null},"Outputs":{"0":{"ItemId":2,"Quantity":7} },"Elapsed":0,"Duration":0} }""";
            var stations = new StationManager();
            stations.Load(new MemoryStream(Encoding.UTF8.GetBytes(json)));

            var furnace = stations.Get(id);
            Assert.Equal(new[] { 0, 1 }, furnace.Outputs.Keys.Order());
            Assert.Equal("7 Stone", Describe(furnace.GetContents()));
        }
    }
}
