using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class CookingTests
    {
        private const int Times = 1000;

        private readonly Player _player = new Player();
        private readonly CraftingManager _crafting;

        public CookingTests()
        {
            TestHelper.Initialize();
            _crafting = new CraftingManager(new Random(1));
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private Recipe GetRecipe(Items item) => _crafting.Recipes.Single(recipe => recipe.OutputItemId == (int)item);

        /// <summary>Makes it with just enough, and empties the inventory.</summary>
        /// <returns>What was in it.</returns>
        private List<InventoryItem> Make(Items item)
        {
            foreach (var ingredient in GetRecipe(item).Ingredients) _player.AddItem(Global.ReferenceItems[ingredient.ItemId], ingredient.Quantity);
            Assert.True(_crafting.Craft(_player, GetRecipe(item)));
            var stacks = _player.ActionBar.Values.Concat(_player.Inventory.Values).Where(stack => stack?.Item != null).ToList();
            _player.ActionBar.Clear();
            _player.Inventory.Clear();
            return stacks;
        }

        private void Master(SkillTree tree = SkillTree.Cooking)
        {
            _player.RestorePractice(tree, PracticeRules.MaxLevel);
            foreach (var skill in SkillRules.GetTree(tree))
                while (_player.CanLearn(skill)) _player.Learn(skill);
        }

        [Fact]
        public void Meals_TeachCooking_MoreForRarerFish()
        {
            Make(Items.CookedFish);
            Assert.Equal(20, _player.Practice[SkillTree.Cooking]);
            Assert.Equal(new[] { SkillTree.Cooking }, _player.Practice.Keys);

            var meals = _crafting.Recipes.Where(recipe => Global.ReferenceItems[recipe.OutputItemId].Potion?.IsMeal == true).ToList();
            Assert.Equal(3, meals.Count);
            Assert.All(meals, meal => Assert.Equal(SkillTree.Cooking, PracticeRules.GetTree(meal.RequiredStation)));
            Assert.True(GetRecipe(Items.GoldenRoast).Experience > GetRecipe(Items.MushroomStew).Experience);
            Assert.True(GetRecipe(Items.MushroomStew).Experience > GetRecipe(Items.CookedFish).Experience);
        }

        [Fact]
        public void HandMadeThings_TeachNothing_AlsoAtTheCampfire()
        {
            Make(Items.Torch);
            Assert.Empty(_player.Practice);
        }

        [Fact]
        public void SlowRoast_MakesMealsLastLonger_ButNotPotions()
        {
            Master();
            Assert.True(_player.Drink(Get(Items.CookedFish).Potion, out _));
            Assert.True(_player.Drink(Get(Items.SwiftnessPotion).Potion, out _));
            Assert.Equal(450f, _player.Effects[StatusEffect.WellFed], 0.01f);
            Assert.Equal(120f, _player.Effects[StatusEffect.Swiftness], 0.01f);
        }

        [Fact]
        public void NothingWasted_SavesFish_AndSecondHelpingGivesTwoMeals()
        {
            Master();
            int told = 0, toldMore = 0, fish = 0, meals = 0;
            _crafting.Saved += (_, saved) => told += saved;
            _crafting.MadeMore += (_, _, more) => toldMore += more;
            for (int i = 0; i < Times; i++)
            {
                var stacks = Make(Items.MushroomStew);
                Assert.All(stacks, stack => Assert.True(stack.Item.IsFish || stack.Item == Get(Items.MushroomStew))); // the fungus is gone
                fish += stacks.Where(stack => stack.Item.IsFish).Sum(stack => stack.Quantity);
                meals += stacks.Where(stack => !stack.Item.IsFish).Sum(stack => stack.Quantity);
            }
            Assert.Equal((fish, meals - Times), (told, toldMore));
            Assert.InRange(fish / (Times * 2.0), 0.26, 0.34);
            Assert.InRange(toldMore / (double)Times, 0.25, 0.35);
        }

        [Fact]
        public void Skills_OnlyWorkAtTheCampfire()
        {
            Master();
            // Also made from fish
            for (int i = 0; i < Times / 2; i++) Assert.Equal(1, Assert.Single(Make(Items.AnglerPotion)).Quantity);
        }

        [Fact]
        public void WithoutThem_OtherSkillsDontHelpCooking()
        {
            Master(SkillTree.Alchemy);
            for (int i = 0; i < Times / 2; i++) Assert.Equal(1, Assert.Single(Make(Items.CookedFish)).Quantity);
        }
    }
}
