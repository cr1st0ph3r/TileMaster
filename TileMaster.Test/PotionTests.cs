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
    public class PotionTests
    {
        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly PlayerActions _actions;
        private readonly List<string> _messages = new();

        public PotionTests()
        {
            var mobs = new MobManager(_map, _player, null, new Random(1));
            _actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs.Mobs), new BombManager(_map, _player, mobs.Mobs));
            _map.Notified += (message, _, _) => _messages.Add(message);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private void Select(Items item, int quantity) => _player.ActionBar[0] = new InventoryItem(Get(item), quantity);

        private int Left => _player.ActionBar.GetValueOrDefault(0)?.Quantity ?? 0;

        /// <summary>Clicks far away from the player, where nothing can be reached.</summary>
        private void Click(bool isClick = true)
        {
            _player.UseCooldown = 0;
            _actions.UseItem(new MapCursor(_map, new Vector2(900, 900)), 0, false, isClick);
        }

        private void Hurt(int damage) => _player.TakeDamage(damage, Vector2.Zero);

        [Theory]
        [InlineData(Items.HealingPotion, 90, 50)]
        [InlineData(Items.GreaterHealingPotion, 90, 90)]
        [InlineData(Items.GreaterHealingPotion, 30, 100)] // never above the maximum
        public void HealingPotion_HealsAtOnce(Items potion, int damage, int expected)
        {
            Hurt(damage);
            Select(potion, 3);
            Click();
            Assert.Equal(expected, _player.Health);
            Assert.Equal(2, Left);
            Assert.Empty(_messages);
        }

        [Fact]
        public void HealingPotions_ShareACooldown_ThatKeepsThePotion()
        {
            Hurt(90);
            Select(Items.HealingPotion, 2);
            Click();
            Assert.Equal(Potion.HealingCooldown, _player.Effects[StatusEffect.HealingCooldown]);

            Select(Items.GreaterHealingPotion, 2);
            Click();
            Assert.Equal(50, _player.Health);
            Assert.Equal(2, Left);
            Assert.Contains("30 s", Assert.Single(_messages));
        }

        [Fact]
        public void HealingPotion_IsNotWasted_AtFullHealth()
        {
            Select(Items.HealingPotion, 2);
            Click();
            Assert.Equal(2, Left);
            Assert.Empty(_player.Effects);
            Assert.Single(_messages);
        }

        [Fact]
        public void HealingPotion_DoesNotReviveThePlayer()
        {
            Hurt(1000);
            Select(Items.HealingPotion, 2);
            Click();
            Assert.Equal(0, _player.Health);
            Assert.Equal(2, Left);
        }

        [Theory]
        [InlineData(Items.SwiftnessPotion, StatusEffect.Swiftness, 120)]
        [InlineData(Items.IronskinPotion, StatusEffect.Ironskin, 180)]
        [InlineData(Items.GlowPotion, StatusEffect.Glow, 240)]
        [InlineData(Items.SpelunkerPotion, StatusEffect.Spelunker, 180)]
        [InlineData(Items.HunterPotion, StatusEffect.Hunter, 180)]
        [InlineData(Items.LavaWardPotion, StatusEffect.LavaWard, 30)]
        public void OtherPotions_GiveTheirEffect_AlsoAtFullHealth(Items potion, StatusEffect effect, float seconds)
        {
            Select(potion, 1);
            Click();
            Assert.Equal((effect, seconds), (Assert.Single(_player.Effects).Key, _player.Effects[effect]));
            Assert.Equal(0, Left);
        }

        [Fact]
        public void Drinking_IsHeard_ButNotWhenThePotionIsKept()
        {
            int heard = 0;
            _player.Drank += () => heard++;
            Select(Items.HealingPotion, 3);
            Click(); // at full health
            Assert.Equal(0, heard);
            Hurt(90);
            Click();
            Assert.Equal(1, heard);
            Click(); // during the cooldown
            Assert.Equal(1, heard);
            Select(Items.GlowPotion, 1);
            Click();
            Assert.Equal(2, heard);
        }

        [Fact]
        public void PotionInASlot_IsDrunkFromThere()
        {
            _player.Inventory[7] = new InventoryItem(Get(Items.HealingPotion), 1);
            _actions.UseFromSlot(_player.Inventory, 7); // at full health
            Assert.Equal(1, _player.Inventory[7].Quantity);
            Assert.Single(_messages);

            Hurt(90);
            _actions.UseFromSlot(_player.Inventory, 7);
            Assert.Equal(50, _player.Health);
            Assert.Null(_player.Inventory[7]);
        }

        [Fact]
        public void OtherItemInASlot_StaysAsItIs()
        {
            _player.Inventory[7] = new InventoryItem(Get(Items.Torch), 5);
            _actions.UseFromSlot(_player.Inventory, 7);
            Assert.Equal(5, _player.Inventory[7].Quantity);
            Assert.Null(_player.CursorItem);
        }

        [Fact]
        public void HoldingTheButton_DrinksNothingMore()
        {
            Select(Items.SwiftnessPotion, 5);
            Click();
            for (int i = 0; i < 10; i++) Click(isClick: false);
            Assert.Equal(4, Left);
        }

        [Theory]
        [InlineData(Items.HealingPotion, Items.Sunpetal, 2, Items.Gel, 1)]
        [InlineData(Items.SwiftnessPotion, Items.Sunpetal, 2, Items.Cactus, 1)]
        [InlineData(Items.IronskinPotion, Items.Paleroot, 2, Items.IronOre, 1)]
        [InlineData(Items.GlowPotion, Items.Paleroot, 2, Items.Fungus, 1)]
        [InlineData(Items.SpelunkerPotion, Items.Paleroot, 2, Items.CopperOre, 1)]
        [InlineData(Items.HunterPotion, Items.Paleroot, 2, Items.Firefly, 1)]
        [InlineData(Items.ManaPotion, Items.Sunpetal, 1, Items.Paleroot, 1)]
        [InlineData(Items.WanderlustPotion, Items.Paleroot, 2, Items.Amethyst, 1)]
        [InlineData(Items.PotionOfReturn, Items.Sunpetal, 2, Items.Quartz, 1)]
        [InlineData(Items.NightmarePotion, Items.Paleroot, 2, Items.NightmareEssence, 3)]
        [InlineData(Items.GreaterHealingPotion, Items.Emberbloom, 1, Items.Sunpetal, 2)]
        [InlineData(Items.LavaWardPotion, Items.Emberbloom, 2, Items.Paleroot, 1)]
        public void Potions_AreBrewedAtTheAlchemyTable_FromPlantsAndABottle(Items potion, Items plant, int plants, Items other, int others)
        {
            var crafting = new CraftingManager();
            // Some need a level
            _player.RestoreLevel(10);
            _player.AddItem(Get(plant), plants);
            _player.AddItem(Get(other), others);
            Assert.DoesNotContain(crafting.GetAvailableRecipes(_player, "Alchemy Table"), r => r.OutputItemId == (int)potion);
            _player.AddItem(Get(Items.GlassBottle), 1);
            Assert.DoesNotContain(crafting.GetAvailableRecipes(_player, "Crafting Table"), r => r.OutputItemId == (int)potion);

            Assert.True(crafting.Craft(_player, Assert.Single(crafting.GetAvailableRecipes(_player, "Alchemy Table"), r => r.OutputItemId == (int)potion)));
            var made = Assert.Single(_player.ActionBar.Values.Concat(_player.Inventory.Values), s => s != null);
            Assert.Equal((Get(potion).Name, 1, 20), (made.Item.Name, made.Quantity, made.Item.StackSize));
        }

        [Fact]
        public void AlchemyTableAndBottles_AreMadeAtTheCraftingTable()
        {
            var crafting = new CraftingManager();
            _player.AddItem(Get(Items.Wood), 10);
            _player.AddItem(Get(Items.Stone), 5);
            _player.AddItem(Get(Items.Glass), 6);
            foreach (var item in new[] { Items.AlchemyTable, Items.GlassBottle })
                Assert.True(crafting.Craft(_player, Assert.Single(crafting.GetAvailableRecipes(_player, "Crafting Table"), r => r.OutputItemId == (int)item)));

            var made = _player.ActionBar.Values.Concat(_player.Inventory.Values).Where(s => s != null).ToDictionary(s => s.Item.Name, s => s.Quantity);
            Assert.Equal(new Dictionary<string, int> { ["Alchemy Table"] = 1, ["Glass Bottle"] = 2 }, made);
        }

        [Fact]
        public void Icons_Exist()
        {
            string folder = Path.Combine(AppContext.BaseDirectory, Global.UIIconsLocation);
            var icons = Global.ReferenceItems.Select(i => i.UIIcon).Concat(Enum.GetValues<StatusEffect>().Select(e => StatusEffectRules.For(e).Icon));
            Assert.All(icons, icon => Assert.True(File.Exists(Path.Combine(folder, icon + ".png")), icon));
        }
    }
}
