using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class AlchemyTests
    {
        private readonly Player _player = new Player();
        private readonly CraftingManager _crafting;

        public AlchemyTests()
        {
            TestHelper.Initialize();
            _crafting = new CraftingManager(new Random(1));
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private Recipe GetRecipe(Items item) => _crafting.Recipes.Single(recipe => recipe.OutputItemId == (int)item);

        private int Count(Items item) => _crafting.GetTotalItemQuantity(_player, (int)item);

        private void GiveIngredients(Items item, int times)
        {
            foreach (var ingredient in GetRecipe(item).Ingredients) Assert.Equal(0, _player.AddItem(Global.ReferenceItems[ingredient.ItemId], ingredient.Quantity * times));
        }

        private void Learn(params Skill[] skills)
        {
            _player.RestorePractice(SkillTree.Alchemy, PracticeRules.MaxLevel);
            foreach (var skill in skills)
                while (_player.CanLearn(skill)) _player.Learn(skill);
        }

        [Fact]
        public void Brewing_TeachesAlchemy_AndTellsItOnce()
        {
            var told = new List<(SkillTree, int)>();
            _player.Practised += (tree, amount) => told.Add((tree, amount));
            GiveIngredients(Items.ManaPotion, 4);

            Assert.True(_crafting.Craft(_player, GetRecipe(Items.ManaPotion)));
            Assert.Equal(3, _crafting.CraftAll(_player, GetRecipe(Items.ManaPotion)));

            Assert.Equal(new[] { (SkillTree.Alchemy, 20), (SkillTree.Alchemy, 60) }, told);
            Assert.Equal((2, 1, 4), (_player.GetPracticeLevel(SkillTree.Alchemy), _player.GetSkillPoints(SkillTree.Alchemy), Count(Items.ManaPotion)));
            Assert.Equal((0, 1), (_player.GetSkillPoints(SkillTree.Fishing), _player.Level));
        }

        [Theory]
        [InlineData(Items.GlassBottle)]
        [InlineData(Items.AlchemyTable)]
        public void ThingsOfOtherStations_TeachNothing(Items item)
        {
            GiveIngredients(item, 1);
            Assert.True(_crafting.Craft(_player, GetRecipe(item)));
            Assert.Empty(_player.Practice);
        }

        [Fact]
        public void WithoutIngredients_NothingIsLearned()
        {
            Assert.False(_crafting.Craft(_player, GetRecipe(Items.ManaPotion)));
            Assert.Equal(0, _crafting.CraftAll(_player, GetRecipe(Items.ManaPotion)));
            Assert.Empty(_player.Practice);
        }

        [Fact]
        public void EveryPotion_IsBrewed_AndRarerOnesTeachMore()
        {
            var potions = _crafting.Recipes.Where(recipe => Global.ReferenceItems[recipe.OutputItemId].Potion?.IsMeal == false).ToList();
            Assert.Equal(13, potions.Count);
            Assert.All(potions, recipe => Assert.True(recipe.Experience > 0));
            Assert.All(_crafting.Recipes.Where(recipe => recipe.RequiredStation == "Alchemy Table"), recipe => Assert.Contains(recipe, potions));
            Assert.True(GetRecipe(Items.LavaWardPotion).Experience > GetRecipe(Items.AnglerPotion).Experience);
            Assert.True(GetRecipe(Items.AnglerPotion).Experience > GetRecipe(Items.HealingPotion).Experience);
        }

        [Fact]
        public void SlowBrew_MakesPotionsLastLonger_ButNotMeals()
        {
            Learn(Skill.SlowBrew);
            Assert.True(_player.Drink(Get(Items.SwiftnessPotion).Potion, out _));
            Assert.True(_player.Drink(Get(Items.CookedFish).Potion, out _));
            Assert.Equal(180f, _player.Effects[StatusEffect.Swiftness], 0.01f);
            Assert.Equal(300f, _player.Effects[StatusEffect.WellFed], 0.01f);
        }

        [Fact]
        public void StrongRemedies_RestoreMore_ButNotSooner()
        {
            Learn(Skill.SlowBrew, Skill.StrongRemedies);
            _player.TakeDamage(90, Microsoft.Xna.Framework.Vector2.Zero);
            Assert.True(_player.Drink(Get(Items.HealingPotion).Potion, out _));
            Assert.Equal(10 + 52, _player.Health);
            Assert.Equal(Potion.HealingCooldown, _player.Effects[StatusEffect.HealingCooldown]);

            Assert.True(_player.TrySpendMana(80));
            Assert.True(_player.Drink(Get(Items.ManaPotion).Potion, out _));
            Assert.Equal(20 + 65, _player.Mana);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DoubleBrew_SometimesGivesTwo(bool isSkilled)
        {
            const int Brews = 1000;
            if (isSkilled) Learn(Skill.SlowBrew, Skill.StrongRemedies, Skill.DoubleBrew);
            int told = 0, potions = 0;
            _crafting.MadeMore += (_, _, more) => told += more;
            for (int i = 0; i < Brews / 10; i++)
            {
                GiveIngredients(Items.ManaPotion, 10);
                Assert.Equal(10, _crafting.CraftAll(_player, GetRecipe(Items.ManaPotion)));
                potions += Count(Items.ManaPotion);
                _player.ConsumeItem((int)Items.ManaPotion, Count(Items.ManaPotion));
            }
            Assert.Equal(potions - Brews, told);
            if (isSkilled) Assert.InRange(told / (double)Brews, 0.25, 0.35);
            else Assert.Equal(0, told);
        }

        [Fact]
        public void DoubleBrew_OnlyWorksForPotions()
        {
            Learn(Skill.SlowBrew, Skill.StrongRemedies, Skill.DoubleBrew);
            GiveIngredients(Items.GlassBottle, 100);
            _crafting.CraftAll(_player, GetRecipe(Items.GlassBottle));
            Assert.Equal(200, Count(Items.GlassBottle));
        }

        [Fact]
        public void Points_AreNotSharedWithFishing()
        {
            _player.RestorePractice(SkillTree.Alchemy, 3);
            Assert.False(_player.CanLearn(Skill.TemptingLure));
            Assert.True(_player.CanLearn(Skill.SlowBrew));
            _player.RestorePractice(SkillTree.Fishing, 2);
            Assert.Equal((1, 2, 3), (_player.GetSkillPoints(SkillTree.Fishing), _player.GetSkillPoints(SkillTree.Alchemy), SkillWindow.GetPointsToSpend(_player)));
        }

        [Theory]
        [InlineData("""[{ "Name": "A", "Station": "Crafting Table", "Ingredients": { "Stone": 1 }, "Output": "Torch", "Experience": 5 }]""")]
        [InlineData("""[{ "Name": "A", "Station": "Alchemy Table", "Ingredients": { "Stone": 1 }, "Output": "Torch", "Experience": 0 }]""")]
        public void Mistakes_AreReported(string json) =>
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseRecipes(json, Global.ReferenceItems));
    }
}
