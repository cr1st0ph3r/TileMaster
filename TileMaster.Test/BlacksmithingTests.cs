using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class BlacksmithingTests
    {
        private readonly Player _player = new Player();
        private readonly CraftingManager _crafting;

        public BlacksmithingTests()
        {
            TestHelper.Initialize();
            _crafting = new CraftingManager(new Random(1));
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private Recipe GetRecipe(Items item) => _crafting.Recipes.Single(recipe => recipe.OutputItemId == (int)item);

        private IEnumerable<InventoryItem> Stacks => _player.ActionBar.Values.Concat(_player.Inventory.Values).Where(stack => stack?.Item != null);

        /// <summary>Makes it with just enough, and empties the inventory.</summary>
        /// <returns>What was in it.</returns>
        private List<InventoryItem> Make(Items item)
        {
            foreach (var ingredient in GetRecipe(item).Ingredients) _player.AddItem(Global.ReferenceItems[ingredient.ItemId], ingredient.Quantity);
            Assert.True(_crafting.Craft(_player, GetRecipe(item)));
            var stacks = Stacks.ToList();
            _player.ActionBar.Clear();
            _player.Inventory.Clear();
            return stacks;
        }

        private void Master()
        {
            _player.RestorePractice(SkillTree.Blacksmithing, PracticeRules.MaxLevel);
            foreach (var skill in SkillRules.GetTree(SkillTree.Blacksmithing))
                while (_player.CanLearn(skill)) _player.Learn(skill);
        }

        [Fact]
        public void TheAnvil_TeachesBlacksmithing_MoreForBetterMetal()
        {
            Make(Items.CopperHelmet);
            Assert.Equal(20, _player.Practice[SkillTree.Blacksmithing]);
            Assert.Equal(new[] { SkillTree.Blacksmithing }, _player.Practice.Keys);

            Assert.All(_crafting.Recipes.Where(recipe => recipe.RequiredStation == "Anvil"), recipe => Assert.True(recipe.Experience > 0));
            var helmets = new[] { Items.CopperHelmet, Items.BronzeHelmet, Items.IronHelmet, Items.VoidHelmet }.Select(helmet => GetRecipe(helmet).Experience).ToList();
            Assert.Equal(helmets.Distinct().Order(), helmets);
        }

        [Fact]
        public void WithoutSkills_AllIngotsAreUsed_AndNothingIsEnchanted()
        {
            for (int i = 0; i < 100; i++)
            {
                var made = Assert.Single(Make(Items.IronBoots));
                Assert.Null(made.Enchantment);
            }
        }

        [Fact]
        public void CarefulHammer_SavesIngots_ButNoWood()
        {
            const int Swords = 500;
            Master();
            int told = 0, saved = 0;
            _crafting.Saved += (_, ingots) => told += ingots;
            for (int i = 0; i < Swords; i++)
            {
                var stacks = Make(Items.IronSword);
                Assert.DoesNotContain(stacks, stack => stack.Item.MaterialGroup == "Any Wood");
                saved += stacks.Where(stack => stack.Item == Get(Items.IronIngot)).Sum(stack => stack.Quantity);
            }
            Assert.Equal(saved, told);
            Assert.InRange(saved / (Swords * 6.0), 0.21, 0.29);
        }

        [Theory]
        [InlineData(Items.IronChestplate, true)]
        [InlineData(Items.VoidSword, true)]
        [InlineData(Items.IronHelmet, false)] // nothing for helmets and tools
        [InlineData(Items.IronPickaxe, false)]
        [InlineData(Items.Bomb, false)]
        public void Masterwork_EnchantsWhatCanBeEnchanted(Items item, bool canBe)
        {
            const int Times = 500;
            Master();
            var told = new List<Enchantment>();
            _crafting.MadeMasterwork += (made, enchantment) => told.Add(enchantment);
            var enchanted = Enumerable.Range(0, Times).Select(_ => Make(item).Single(stack => stack.Item == Get(item)).Enchantment).Where(e => e != null).Select(e => e!.Value).ToList();

            Assert.Equal(enchanted, told);
            Assert.All(enchanted, enchantment => Assert.True(EnchantmentRules.For(enchantment).Fits(Get(item))));
            if (canBe)
            {
                Assert.InRange(enchanted.Count / (double)Times, 0.24, 0.36);
                Assert.Equal(EnchantmentRules.GetFitting(Get(item)).Order(), enchanted.Distinct().Order());
            }
            else Assert.Empty(enchanted);
        }

        [Fact]
        public void Masterwork_KeepsItsEnchantment_WhenThereIsNoRoom()
        {
            Master();
            var dropped = new List<Enchantment?>();
            int made = 0;
            _crafting.NoRoom += (_, _, _, enchantment) => dropped.Add(enchantment);
            _crafting.MadeMasterwork += (_, _) => made++;
            for (int i = 0; i < 100; i++)
            {
                for (int slot = 0; slot < Player.ActionBarSlots; slot++) _player.ActionBar[slot] = new InventoryItem(Get(Items.Pickaxe), 1);
                for (int slot = 0; slot < Player.InventorySlots; slot++) _player.Inventory[slot] = new InventoryItem(Get(Items.Pickaxe), 1);
                // More than it takes, so the slot stays taken
                _player.Inventory[0] = new InventoryItem(Get(Items.IronIngot), 50);
                Assert.True(_crafting.Craft(_player, GetRecipe(Items.IronBoots)));
            }
            Assert.Equal(100, dropped.Count);
            Assert.True(made > 0);
            Assert.Equal(made, dropped.Count(enchantment => enchantment != null));
        }

        [Fact]
        public void OtherStations_AreNotChanged()
        {
            Master();
            for (int i = 0; i < 200; i++) Assert.All(Make(Items.EnchantingTable), stack => Assert.Same(Get(Items.EnchantingTable), stack.Item));
        }

        [Theory]
        [InlineData(Items.IronPickaxe, true)]
        [InlineData(Items.IronSword, false)]
        public void SharpTools_WorkFaster_ButNotWeapons(Items item, bool isFaster)
        {
            var map = TestHelper.CreateTestMap();
            var mobs = new List<Mob>();
            var actions = new PlayerActions(map, _player, new ProjectileManager(map, _player, mobs), new BombManager(map, _player, mobs));
            _player.Teleport(new Vector2(200, 200));
            var tile = map.GetTileAt(14, 13);
            map.SetTile(tile, (int)TileType.Stone);
            _player.ActionBar[0] = new InventoryItem(Get(item), 1);
            var cursor = new MapCursor(map, new Vector2(14.5f, 13.5f) * Global.TileSize);

            int Use()
            {
                _player.UseCooldown = 0;
                actions.UseItem(cursor, 0, false, true);
                return (int)_player.UseCooldown;
            }

            Assert.Equal(Get(item).UseTime, Use());
            Master();
            Assert.Equal(isFaster ? (int)MathF.Round(Get(item).UseTime / 1.3f) : Get(item).UseTime, Use());
        }
    }
}
