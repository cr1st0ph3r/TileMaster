using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Uses the save file, so it must not run at the same time as other tests that do.</summary>
    public class EquipmentTests
    {
        private const int HeadSlot = 0;

        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        private readonly StillPlayer _player = new StillPlayer();

        public EquipmentTests()
        {
            TestHelper.Initialize();
        }

        private static Item Reference(Items item) => Global.ReferenceItems[(int)item];
        private static Item Helmet => Reference(Items.MiningHelmet);

        private void RightClick(int index)
        {
            var map = TestHelper.CreateTestMap();
            new PlayerActions(map, _player, new ProjectileManager(map, _player, new List<Mob>()), new BombManager(map, _player, new List<Mob>())).UseFromSlot(_player.Inventory, index);
        }

        [Fact]
        public void RightClick_PutsItOn_InExchangeForWhatIsWorn()
        {
            int head = Player.EquipmentSlots.ToList().IndexOf(EquipmentType.Head);
            _player.Inventory[2] = new InventoryItem(Global.ReferenceItems[(int)Items.WoodenHelmet], 1);
            _player.Inventory[5] = new InventoryItem(Global.ReferenceItems[(int)Items.IronHelmet], 1);

            RightClick(2);
            Assert.Equal("Wooden Helmet", _player.Equipment[head].Item.Name);
            Assert.Null(_player.Inventory[2]);

            RightClick(5);
            Assert.Equal("Iron Helmet", _player.Equipment[head].Item.Name);
            Assert.Equal("Wooden Helmet", _player.Inventory[5].Item.Name);
            Assert.Null(_player.CursorItem);
        }

        [Fact]
        public void RightClick_UsesTheFreeSlotsOfAccessories_BeforeReplacingOne()
        {
            var accessories = Enumerable.Range(0, Player.EquipmentSlots.Count).Where(i => Player.EquipmentSlots[i] == EquipmentType.Accessory).ToList();
            Item Accessory(string name) => new Item { Name = name, EquipmentType = EquipmentType.Accessory, StackSize = 1 };
            for (int i = 0; i <= accessories.Count; i++)
            {
                _player.Inventory[0] = new InventoryItem(Accessory("Ring " + i), 1);
                RightClick(0);
            }

            Assert.Equal(new[] { "Ring 3", "Ring 1", "Ring 2" }, accessories.Select(i => _player.Equipment[i].Item.Name));
            Assert.Equal("Ring 0", _player.Inventory[0].Item.Name);
        }

        private void Click(int slot) => new ItemSlot(_player, _player.Equipment, slot, Wears: Player.EquipmentSlots[slot]).MoveStack();

        [Fact]
        public void Helmet_IsPutOnAndTakenOff()
        {
            _player.CursorItem = new InventoryItem(Helmet, 1);
            Click(HeadSlot);
            Assert.Null(_player.CursorItem);
            Assert.Equal(Helmet, _player.Equipment[HeadSlot].Item);

            Click(HeadSlot);
            Assert.Equal(Helmet, _player.CursorItem!.Item);
            Assert.Null(_player.Equipment[HeadSlot]);
        }

        [Fact]
        public void Items_OnlyFitWhereTheyAreWorn()
        {
            foreach (var item in new[] { Helmet, Reference(Items.Torch) })
            {
                var held = _player.CursorItem = new InventoryItem(item, 1);
                for (int slot = item == Helmet ? 1 : 0; slot < Player.EquipmentSlots.Count; slot++) Click(slot);

                Assert.Same(held, _player.CursorItem);
                Assert.Equal(1, held.Quantity);
                Assert.Empty(_player.Equipment);
            }
        }

        [Fact]
        public void OnlyOneOfAStack_IsWorn_AndNoneIsLost()
        {
            // The slots of the inventory put them together
            _player.CursorItem = new InventoryItem(Helmet, 3);
            Click(HeadSlot);
            Assert.Equal((1, 2), (_player.Equipment[HeadSlot].Quantity, _player.CursorItem!.Quantity));

            Click(HeadSlot);
            Assert.Equal((1, 2), (_player.Equipment[HeadSlot].Quantity, _player.CursorItem!.Quantity));
        }

        [Fact]
        public void AnotherItem_TakesThePlaceOfTheWornOne()
        {
            var other = new Item { Id = 1000, EquipmentType = EquipmentType.Head };
            _player.Equipment[HeadSlot] = new InventoryItem(Helmet, 1);
            _player.CursorItem = new InventoryItem(other, 1);
            Click(HeadSlot);

            Assert.Equal((other, Helmet), (_player.Equipment[HeadSlot].Item, _player.CursorItem!.Item));
        }

        [Fact]
        public void EveryKindOfEquipment_HasASlot_AndSomeAccessories()
        {
            Assert.Equal(Enum.GetValues<EquipmentType>(), Player.EquipmentSlots.Distinct());
            Assert.Equal(3, Player.EquipmentSlots.Count(type => type == EquipmentType.Accessory));
        }

        [Fact]
        public void Helmet_LightsOnlyWhileWorn_AlsoWithATorchInTheHand()
        {
            _player.HeldItem = Helmet;
            Assert.Empty(_player.GetLights());

            _player.Equipment[HeadSlot] = new InventoryItem(Helmet, 1);
            Assert.Equal(new[] { Helmet }, _player.GetLights().Select(l => l.Item));

            _player.HeldItem = Reference(Items.Torch);
            Assert.Equal(new[] { Reference(Items.Torch), Helmet }, _player.GetLights().Select(l => l.Item));

            _player.Equipment[HeadSlot] = null;
            Assert.Equal(new[] { Reference(Items.Torch) }, _player.GetLights().Select(l => l.Item));
        }

        [Fact]
        public void Helmet_GivesWhiteLight()
        {
            var map = TestHelper.CreateTestMap();
            _player.SetPosition(new Vector2(20 * Global.TileSize, 20 * Global.TileSize));
            _player.Equipment[HeadSlot] = new InventoryItem(Helmet, 1);
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Caverns, 0, Color.Black, _player.GetLights().ToList());

            var light = map.GetTileAt(23, 20).GetLight();
            Assert.InRange(light.R, 100, 254);
            Assert.Equal((light.R, light.R), (light.G, light.B));
        }

        [Theory]
        [InlineData(0, 0, 10, 10)]
        [InlineData(3, 0, 10, 7)]
        [InlineData(3, 4, 10, 3)] // adds up
        [InlineData(8, 8, 10, 1)] // a hit always hurts
        public void WornDefense_ReducesEachHit(int head, int chest, int damage, int expected)
        {
            _player.Equipment[HeadSlot] = new InventoryItem(new Item { EquipmentType = EquipmentType.Head, Defense = head }, 1);
            _player.Equipment[1] = new InventoryItem(new Item { EquipmentType = EquipmentType.Chest, Defense = chest }, 1);
            _player.TakeDamage(damage, Vector2.Zero);

            Assert.Equal(_player.MaxHealth - expected, _player.Health);
        }

        [Fact]
        public void Defense_EndsWhenTheItemIsTakenOff_AndDoesNothingInTheHand()
        {
            _player.HeldItem = Helmet;
            Assert.Equal(0, _player.Defense);
            _player.Equipment[HeadSlot] = new InventoryItem(Helmet, 1);
            Assert.Equal(1, _player.Defense);
            _player.Equipment[HeadSlot] = null;
            Assert.Equal(0, _player.Defense);
        }

        /// <summary>From the ingots to wearing the whole set.</summary>
        [Theory]
        [InlineData("Copper", new[] { 1, 2, 2, 1, 1 }, 8)]
        [InlineData("Bronze", new[] { 2, 2, 2, 1, 1 }, 11)]
        [InlineData("Iron", new[] { 2, 3, 2, 1, 1 }, 14)]
        [InlineData("Void", new[] { 3, 4, 3, 2, 2 }, 21)]
        public void MetalArmor_IsMadeFromTwentyIngots_AndProtectsMoreAsASet(string metal, int[] piecesDefense, int setDefense)
        {
            Item Find(string name) => Assert.Single(Global.ReferenceItems, i => i.Name == $"{metal} {name}");
            var pieces = new[] { "Helmet", "Chestplate", "Leggings", "Boots", "Gloves" }.Select(Find).ToList();
            var crafting = new CraftingManager();
            _player.AddItem(Find("Ingot"), 20);

            for (int slot = 0; slot < pieces.Count; slot++)
            {
                var recipe = Assert.Single(crafting.Recipes, r => r.OutputItemId == pieces[slot].Id);
                Assert.Equal("Anvil", recipe.RequiredStation);
                Assert.True(crafting.Craft(_player, recipe));

                _player.CursorItem = new InventoryItem(pieces[slot], 1);
                Click(slot);
                Assert.Null(_player.CursorItem);
            }

            Assert.Equal(0, crafting.GetTotalItemQuantity(_player, Find("Ingot").Id));
            Assert.Equal(piecesDefense, pieces.Select(p => p.Defense));
            Assert.Equal(setDefense, _player.Defense);
            Assert.Equal($"{metal} armor", Assert.Single(_player.CompleteSets).Name);

            // A piece of something else breaks the set
            _player.Equipment[HeadSlot] = new InventoryItem(Helmet, 1);
            Assert.Empty(_player.CompleteSets);
            Assert.Equal(piecesDefense.Skip(1).Sum() + Helmet.Defense, _player.Defense);
        }

        /// <summary>The first gear: only wood and a crafting table are needed.</summary>
        [Fact]
        public void WoodenGear_IsMadeFromWoodAlone_AndHelpsAgainstSlimes_ButLessThanCopper()
        {
            var crafting = new CraftingManager();
            _player.AddItem(Reference(Items.Wood), 35);
            foreach (var item in new[] { Items.WoodenSword, Items.WoodenHelmet, Items.WoodenChestplate, Items.WoodenLeggings, Items.WoodenBoots, Items.WoodenGloves })
            {
                var recipe = Assert.Single(crafting.GetAvailableRecipes(_player, "Crafting Table"), r => r.OutputItemId == (int)item);
                Assert.True(crafting.Craft(_player, recipe));
                Assert.Equal(1, crafting.GetTotalItemQuantity(_player, (int)item));
            }
            Assert.Equal(0, crafting.GetTotalItemQuantity(_player, (int)Items.Wood));

            var armor = new[] { Items.WoodenHelmet, Items.WoodenChestplate, Items.WoodenLeggings, Items.WoodenBoots, Items.WoodenGloves };
            for (int slot = 0; slot < armor.Length; slot++)
            {
                _player.CursorItem = new InventoryItem(Reference(armor[slot]), 1);
                Click(slot);
                Assert.Null(_player.CursorItem);
            }
            Assert.Equal(5, _player.Defense);

            var slime = DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Slime];
            _player.TakeDamage(slime.AttackPower, Vector2.Zero);
            Assert.Equal(_player.MaxHealth - 1, _player.Health);

            int damage = Reference(Items.WoodenSword).WeaponDamage;
            Assert.InRange(slime.Health, damage * 4 + 1, damage * 5); // five hits
            Assert.True(damage < Reference(Items.CopperSword).WeaponDamage);
        }

        [Fact]
        public void Equipment_IsSaved()
        {
            _player.Equipment[HeadSlot] = new InventoryItem(Helmet, 1);
            _player.Equipment[1] = null;
            SaveDataManager.SavePlayerData(_player);

            var loaded = SaveDataManager.LoadPlayerData().Equipment;
            Assert.Equal(Helmet, loaded[HeadSlot].Item);
            Assert.Null(loaded[1]);
        }

        /// <summary>Saves from before there was equipment.</summary>
        [Fact]
        public void SavesWithoutEquipment_CanBeLoaded()
        {
            _player.Equipment = null;
            SaveDataManager.SavePlayerData(_player);
            Assert.Null(SaveDataManager.LoadPlayerData().Equipment);
        }
    }
}
