using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class JewelcraftingSkillTests
    {
        private const int Times = 500;

        private readonly Player _player = new Player();
        private readonly CraftingManager _crafting;

        public JewelcraftingSkillTests()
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

        private static int Count(IEnumerable<InventoryItem> stacks, Items item) => stacks.Where(stack => stack.Item == Get(item)).Sum(stack => stack.Quantity);

        private void Master(SkillTree tree = SkillTree.Jewelcrafting)
        {
            _player.RestorePractice(tree, PracticeRules.MaxLevel);
            foreach (var skill in SkillRules.GetTree(tree))
                while (_player.CanLearn(skill)) _player.Learn(skill);
        }

        [Fact]
        public void TheStation_TeachesJewelcrafting()
        {
            Make(Items.Ruby);
            Assert.Equal(30, _player.Practice[SkillTree.Jewelcrafting]);
            Make(Items.RingOfVigor);
            Assert.Equal(80, _player.Practice[SkillTree.Jewelcrafting]);
            Assert.Equal(new[] { SkillTree.Jewelcrafting }, _player.Practice.Keys);
            // It takes three times the quartz
            Assert.True(GetRecipe(Items.Diamond).Experience > 2 * GetRecipe(Items.Ruby).Experience);
        }

        [Fact]
        public void SteadyHand_SavesQuartzOfAnyColor_ButNothingElse()
        {
            Master();
            int told = 0, saved = 0;
            _crafting.Saved += (tree, quartz) =>
            {
                Assert.Equal(SkillTree.Jewelcrafting, tree);
                told += quartz;
            };
            for (int i = 0; i < Times; i++)
            {
                var ruby = Make(Items.Ruby);
                var topaz = Make(Items.Topaz);
                Assert.Equal((0, 0), (Count(ruby, Items.IronOre), Count(topaz, Items.TinOre)));
                saved += Count(ruby, Items.Amethyst) + Count(topaz, Items.Citrine) + Count(Make(Items.Emerald), Items.Quartz);
            }
            Assert.Equal(saved, told);
            Assert.InRange(saved / (Times * 15.0), 0.27, 0.33);
        }

        [Fact]
        public void DoubleCut_GivesTwoGemstones_ButNeverTwoRings()
        {
            Master();
            int gemstones = 0;
            for (int i = 0; i < Times; i++)
            {
                gemstones += Count(Make(Items.Diamond), Items.Diamond);
                Assert.Equal(1, Count(Make(Items.RingOfWar), Items.RingOfWar));
            }
            Assert.InRange(gemstones / (double)Times, 1.24, 1.36);
        }

        [Fact]
        public void FlawlessSetting_EnchantsRings()
        {
            Master();
            var enchanted = Enumerable.Range(0, Times).Select(_ => Assert.Single(Make(Items.RingOfPeace)).Enchantment).Where(e => e != null).Select(e => e!.Value).ToList();
            Assert.InRange(enchanted.Count / (double)Times, 0.24, 0.36);
            Assert.Equal(new[] { Enchantment.Wrath, Enchantment.Vitality, Enchantment.Prospecting }, enchanted.Distinct().Order());
        }

        [Fact]
        public void Skills_OnlyWorkAtTheirOwnStation()
        {
            Master(SkillTree.Blacksmithing);
            Master(SkillTree.Alchemy);
            for (int i = 0; i < Times; i++)
            {
                Assert.Null(Assert.Single(Make(Items.RingOfMight)).Enchantment);
                Assert.Equal(1, Assert.Single(Make(Items.Ruby)).Quantity);
            }
        }
    }
}
