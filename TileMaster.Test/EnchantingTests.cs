using System.Reflection;
using System.Text.Json;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Uses the save file, like <see cref="PlayerSaveTests"/>.</summary>
    public class EnchantingTests
    {
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly StillPlayer _player = new StillPlayer();
        private readonly List<Mob> _mobs = new();
        private readonly ProjectileManager _projectiles;
        private readonly PlayerActions _actions;

        /// <summary>Player with a hitbox but no sprite.</summary>
        private class StillPlayer : Player
        {
            protected override bool HasHitbox => true;
            public ToolSwing CurrentSwing => (ToolSwing)typeof(Player).GetField("_swing", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(this)!;
            public StillPlayer() => SetPosition(new Vector2(200, 200));
        }

        public EnchantingTests()
        {
            _projectiles = new ProjectileManager(_map, _player, _mobs);
            _actions = new PlayerActions(_map, _player, _projectiles, new BombManager(_map, _player, _mobs));
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private static InventoryItem Stack(Items item, Enchantment? enchantment = null, int quantity = 1) => new(Get(item), quantity) { Enchantment = enchantment };

        // The equipment slots are the head, the chest, the legs, the feet and the hands
        private void Wear(Items item, Enchantment? enchantment) =>
            _player.Equipment[Player.EquipmentSlots.ToList().IndexOf(Get(item).EquipmentType!.Value)] = Stack(item, enchantment);

        private Mob AddMob(Mobs type = Mobs.Zombie, int level = 20)
        {
            var mob = new Mob();
            mob.Load(null, new Vector2(300, 200), DataLoader.LoadMobs(Global.ReferenceItems)[(int)type], level);
            _mobs.Add(mob);
            return mob;
        }

        private void Fly()
        {
            for (int i = 0; i < 60; i++) _projectiles.Update(Frame);
        }

        private void Put(InventoryItem? gear, InventoryItem? scroll)
        {
            _player.Enchanting.Slots[EnchantingTable.GearSlot] = gear;
            _player.Enchanting.Slots[EnchantingTable.ScrollSlot] = scroll;
        }

        // --- Enchanting ---

        [Fact]
        public void EveryEnchantment_HasItsScroll_WithAnIcon_AndSomethingToGoOn()
        {
            foreach (var enchantment in Enum.GetValues<Enchantment>())
            {
                var rules = EnchantmentRules.For(enchantment);
                var scroll = Assert.Single(Global.ReferenceItems, item => item.Enchantment == enchantment);
                Assert.Equal("Scroll of " + rules.Name, scroll.Name);
                Assert.Equal(Enum.Parse<Items>("ScrollOf" + enchantment), (Items)scroll.Id);
                Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, Global.UIIconsLocation, scroll.UIIcon + ".png")));
                Assert.Contains(Global.ReferenceItems, rules.Fits);
                Assert.True(rules.Skill != null || rules.GetKinds().Except(new[] { "Name", "Slot", "Skill" }).Any());
            }
        }

        [Fact]
        public void Scroll_EnchantsTheGear_AndIsUsedUp()
        {
            Put(Stack(Items.IronChestplate), Stack(Items.ScrollOfWard, quantity: 2));
            Assert.True(_player.Enchanting.Enchant());
            Assert.Equal((Enchantment.Ward, 1), (_player.Enchanting.Gear.Enchantment, _player.Enchanting.Scroll.Quantity));

            // The same again would only waste it
            Assert.False(_player.Enchanting.Enchant());
            Assert.Equal(1, _player.Enchanting.Scroll.Quantity);

            Put(_player.Enchanting.Gear, Stack(Items.ScrollOfThorns));
            Assert.Equal("Thorns will replace Ward", EnchantingWindow.GetMessage(_player.Enchanting));
            Assert.True(_player.Enchanting.Enchant());
            Assert.Equal(Enchantment.Thorns, _player.Enchanting.Gear.Enchantment);
            Assert.Null(_player.Enchanting.Scroll);
        }

        [Theory]
        [InlineData(Items.IronHelmet, Items.ScrollOfWard)]
        [InlineData(Items.IronBoots, Items.ScrollOfWard)]
        [InlineData(Items.IronChestplate, Items.ScrollOfEmbers)]
        [InlineData(Items.IronSword, Items.ScrollOfThrift)]
        public void Scroll_OnOtherGear_DoesNothing(Items gear, Items scroll)
        {
            Put(Stack(gear), Stack(scroll));
            Assert.False(_player.Enchanting.Enchant());
            Assert.Null(_player.Enchanting.Gear.Enchantment);
            Assert.NotNull(_player.Enchanting.Scroll);
        }

        [Theory]
        [InlineData(Items.IronSword, true)]
        [InlineData(Items.WoodenBow, true)]
        [InlineData(Items.FireTome, true)]
        [InlineData(Items.SlimeSlayer, true)]
        [InlineData(Items.IronBoots, true)]
        [InlineData(Items.IronPickaxe, false)]
        [InlineData(Items.FireArrow, false)]
        [InlineData(Items.RingOfMight, true)]
        [InlineData(Items.IronHelmet, false)]
        [InlineData(Items.ScrollOfWard, false)]
        public void GearSlot_TakesOnlyWhatCanBeEnchanted(Items item, bool isTaken)
        {
            _player.CursorItem = Stack(item);
            new ItemSlot(_player, _player.Enchanting.Slots, EnchantingTable.GearSlot, Takes: i => EnchantingTable.Takes(EnchantingTable.GearSlot, i)).MoveStack();
            Assert.Equal(isTaken, _player.Enchanting.Gear != null);
            Assert.Equal(isTaken, _player.CursorItem == null);
        }

        // --- What they do ---

        [Fact]
        public void Armor_GivesItsEnchantment_WhileItIsWorn()
        {
            int defense = Get(Items.IronChestplate).Defense;
            Wear(Items.IronChestplate, Enchantment.Ward);
            Assert.Equal((defense + 2, defense + 2), (_player.Defense, _player.ItemDefense));

            Wear(Items.IronChestplate, Enchantment.Thorns);
            Assert.Equal((defense, 3), (_player.Defense, _player.ActiveBonuses.AttackerDamage));

            Wear(Items.IronBoots, Enchantment.Swiftness);
            Assert.Equal(1.1f, _player.SpeedFactor, 3);
            Wear(Items.IronBoots, Enchantment.Leaping);
            Assert.Equal((1f, 1.25f), (_player.SpeedFactor, _player.JumpHeightFactor));

            _player.Equipment.Clear();
            Assert.Equal((0, 0, 1f), (_player.Defense, _player.ActiveBonuses.AttackerDamage, _player.JumpHeightFactor));
        }

        [Fact]
        public void SkillBoost_NeedsNoPoints_AndGoesOverTheMaximum()
        {
            Wear(Items.IronGloves, Enchantment.Thrift);
            Assert.Equal(0.1f, _player.ActiveBonuses.AmmoSaving, 3);
            Assert.Empty(_player.Skills);
            Assert.Equal(0, _player.GetSpentPoints(SkillTree.Ranged));

            _player.RestoreLevel(10);
            int points = _player.SkillPoints;
            for (int i = 0; i < 3; i++) Assert.True(_player.Learn(Skill.SteadyAim));
            for (int i = 0; i < 3; i++) Assert.True(_player.Learn(Skill.Thrift));
            Assert.Equal(points - 6, _player.SkillPoints);
            Assert.Equal(0.4f, _player.ActiveBonuses.AmmoSaving, 3);

            Wear(Items.IronGloves, Enchantment.Meditation);
            Assert.Equal(Player.BaseMana + 20, _player.MaxMana);
        }

        // The rings are in the last three slots
        private void WearRings(params Enchantment[] enchantments)
        {
            for (int i = 0; i < enchantments.Length; i++) _player.Equipment[Player.ArmorSlots + i] = Stack(Items.RingOfPeace, enchantments[i]);
        }

        [Fact]
        public void Rings_WithTheSameEnchantment_AddUp()
        {
            WearRings(Enchantment.Wrath, Enchantment.Wrath, Enchantment.Wrath);
            Assert.Equal(6, _player.ActiveBonuses.Damage);
            WearRings(Enchantment.Vitality, Enchantment.Vitality, Enchantment.Wrath);
            Assert.Equal((2, 140), (_player.ActiveBonuses.Damage, _player.MaxHealth));
            WearRings(Enchantment.Prospecting, Enchantment.Prospecting);
            Assert.Equal(10, _player.ActiveBonuses.OreGlowRadius); // only the longest reach counts
        }

        [Fact]
        public void Vitality_IsFilledWithTime_AndIsLostWithTheRing()
        {
            var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(null, 1));
            typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_player, animations);
            typeof(Player).GetField("_animationManager", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(_player, new AnimationManager(animations["Idle"]));
            for (int x = 0; x < _map.TilesWide; x++) _map.SetTile(_map.GetTileAt(x, 16), (int)TileType.Stone);
            void Run(int seconds)
            {
                for (int i = 0; i < seconds * 60; i++) _player.Update(Frame, _map, new Microsoft.Xna.Framework.Input.KeyboardState());
            }

            Assert.Equal(100, _player.Health);
            WearRings(Enchantment.Vitality);
            Assert.Equal((100, 120), (_player.Health, _player.MaxHealth));
            Run(20);
            Assert.Equal(120, _player.Health);

            _player.Equipment.Clear();
            Run(1);
            Assert.Equal((100, 100), (_player.Health, _player.MaxHealth));
        }

        [Fact]
        public void HeldWeapon_ShowsItsEnchantment_ButArmorInTheHandDoesNot()
        {
            _player.HeldItem = Get(Items.IronSword);
            _player.HeldEnchantment = Enchantment.Siphon;
            Assert.Contains("+10 mana for each defeated enemy", PlayerStats.For(_player));

            _player.HeldItem = Get(Items.IronChestplate);
            _player.HeldEnchantment = Enchantment.Thorns;
            Assert.Equal(0, _player.ActiveBonuses.AttackerDamage);
        }

        [Theory]
        [InlineData(Items.WoodenBow)]
        [InlineData(Items.ArcaneTome)]
        public void Embers_BurnsAboutAThirdOfTheTime_AlsoFromAfar(Items weapon)
        {
            var random = new Random(1);
            var mob = AddMob();
            int burned = 0;
            var zombie = DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie];
            var bonuses = _player.GetAttackBonuses(Get(weapon), enchantment: Enchantment.Embers);
            for (int i = 0; i < 1000; i++)
            {
                var other = new Mob();
                other.Load(null, new Vector2(300, 200), zombie);
                _player.FinishHit(other, true, bonuses, _map, random);
                if (other.Effects.ContainsKey(StatusEffect.Burning)) burned++;
            }
            Assert.InRange(burned, 250, 350);

            // The whole way, from using the weapon to the hit
            _player.ActionBar[0] = Stack(weapon, Enchantment.Embers);
            _player.ActionBar[1] = Stack(Items.WoodenArrow, quantity: 5);
            _actions.UseItem(new MapCursor(_map, mob.GetRectangle().Center.ToVector2()), 0, false, true);
            Assert.Equal(0.3f, Assert.Single(_projectiles.Projectiles).Bonuses.BurnChance, 3);
        }

        [Fact]
        public void Siphon_GivesManaForEachDefeatedEnemy_AlsoIfTheWeaponIsPutAway()
        {
            Assert.True(_player.TrySpendMana(50));
            var bow = Get(Items.WoodenBow);
            var arrow = new Item { AffectedByGravity = false };
            var mob = AddMob(level: 1);
            void Shoot(int health)
            {
                mob.TakeDamage(mob.Health - health, Vector2.Zero);
                _projectiles.Shoot(bow, arrow, mob.GetRectangle().Center.ToVector2(), Enchantment.Siphon);
                _player.HeldItem = null;
                Fly();
            }

            Shoot(mob.MaxHealth);
            Assert.True(mob.Health > 0);
            Assert.Equal(50, _player.Mana);
            Shoot(1);
            Assert.True(mob.Health <= 0);
            Assert.Equal(60, _player.Mana);
            Shoot(0); // it is still there until the mobs are updated
            Assert.Equal(60, _player.Mana);

            _player.FinishHit(mob, true, new Bonuses { ManaPerKill = 1000 }, _map, Random.Shared);
            Assert.Equal(_player.MaxMana, _player.Mana);
        }

        [Fact]
        public void Siphon_GivesNothingForCritters()
        {
            Assert.True(_player.TrySpendMana(50));
            int critter = DataLoader.LoadMobs(Global.ReferenceItems).FindIndex(m => m.MobType == MobType.Critter);
            var mob = AddMob((Mobs)critter, 1);
            mob.TakeDamage(1000, Vector2.Zero);
            _player.FinishHit(mob, true, new Bonuses { ManaPerKill = 10 }, _map, Random.Shared);
            Assert.Equal(50, _player.Mana);
        }

        [Fact]
        public void Swing_KeepsTheEnchantmentItStartedWith()
        {
            Assert.True(_player.TrySpendMana(50));
            var mob = new Mob();
            mob.Load(null, _player.GetPosition() + new Vector2(5, 0), DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.Zombie]);
            mob.TakeDamage(mob.Health - 1, Vector2.Zero);

            _player.Swing(Get(Items.IronSword), new Vector2(500, 200), Enchantment.Siphon);
            _player.HeldItem = null; // another slot was selected
            while (_player.CurrentSwing.IsActive)
            {
                _player.CurrentSwing.Update(1 / 60f);
                _player.HitMobs(new[] { mob }, _map);
            }
            Assert.True(mob.Health <= 0);
            Assert.Equal(60, _player.Mana);
        }

        // --- Moving enchanted gear ---

        [Fact]
        public void Enchantment_IsKept_ThroughChestsAndTheGround()
        {
            _player.Inventory[3] = Stack(Items.IronBoots, Enchantment.Leaping);
            var chest = new Container();
            chest.Store(_player.Inventory, 3);
            Assert.Null(_player.Inventory[3]);
            Assert.Equal(Enchantment.Leaping, chest.Items[0].Enchantment);

            _player.TakeAll(chest);
            Assert.Equal(Enchantment.Leaping, _player.ActionBar[0].Enchantment);

            _player.CursorItem = _player.ActionBar[0];
            _player.ActionBar[0] = null!;
            _actions.ReturnCursorItem();
            Assert.Equal(Enchantment.Leaping, _player.ActionBar[0].Enchantment);

            _player.ActionBar.Clear();
            var pickups = new PickupManager();
            pickups.Spawn(_player.GetRectangle().Center.ToVector2(), Get(Items.IronBoots), 1, _player, Enchantment.Leaping);
            var saved = pickups.GetItems();
            Assert.Equal(Enchantment.Leaping, Assert.Single(saved).Stack.Enchantment);
            pickups.SetItems(saved, _player);
            for (int i = 0; i < 120; i++) pickups.Update(Frame, _map);
            Assert.Equal(Enchantment.Leaping, _player.ActionBar[0].Enchantment);
        }

        [Fact]
        public void WearingEnchantedGear_KeepsIt()
        {
            _player.Inventory[0] = Stack(Items.IronBoots, Enchantment.Leaping);
            Wear(Items.CopperBoots, Enchantment.Swiftness);
            _actions.UseFromSlot(_player.Inventory, 0);
            Assert.Equal(Enchantment.Leaping, _player.Equipment[3].Enchantment);
            Assert.Equal(Enchantment.Swiftness, _player.Inventory[0].Enchantment);
        }

        [Theory]
        [InlineData(Enchantment.Leaping, null)]
        [InlineData(null, Enchantment.Leaping)]
        [InlineData(null, null)]
        public void TheSameGear_IsNeverStacked(Enchantment? held, Enchantment? inSlot)
        {
            _player.CursorItem = Stack(Items.IronBoots, held);
            _player.Inventory[0] = Stack(Items.IronBoots, inSlot);
            new ItemSlot(_player, _player.Inventory, 0).MoveStack();

            var both = new[] { _player.CursorItem, _player.Inventory[0] };
            Assert.All(both, stack => Assert.Equal(1, stack.Quantity));
            Assert.Equal(new[] { held, inSlot }.Count(e => e != null), both.Count(stack => stack.Enchantment != null));
            if (held != inSlot) Assert.Equal(held, _player.Inventory[0].Enchantment); // swapped
        }

        [Fact]
        public void RightClickInAStation_KeepsTheEnchantment()
        {
            _player.Inventory[0] = Stack(Items.IronSword, Enchantment.Embers);
            new ItemSlot(_player, _player.Inventory, 0).MovePart();
            Assert.Equal((Enchantment.Embers, 1), (_player.CursorItem.Enchantment, _player.CursorItem.Quantity));
            new ItemSlot(_player, _player.Inventory, 1).MovePart();
            Assert.Null(_player.CursorItem);
            Assert.Equal((Enchantment.Embers, 1), (_player.Inventory[1].Enchantment, _player.Inventory[1].Quantity));
        }

        [Fact]
        public void WhatIsInTheTable_GoesBackToThePlayer()
        {
            Put(Stack(Items.IronSword, Enchantment.Siphon), Stack(Items.ScrollOfEmbers, quantity: 3));
            _actions.ReturnEnchantingItems();
            Assert.All(_player.Enchanting.Slots.Values, Assert.Null);
            Assert.Equal(Enchantment.Siphon, _player.ActionBar[0].Enchantment);
            Assert.Equal(((int)Items.ScrollOfEmbers, 3), (_player.ActionBar[1].ItemId, _player.ActionBar[1].Quantity));
            _actions.ReturnEnchantingItems();
            Assert.Equal(2, _player.OwnedItems.Count());
        }

        [Fact]
        public void WithAFullInventory_ItFallsToTheGround_WithItsEnchantment()
        {
            for (int i = 0; i < Player.ActionBarSlots; i++) _player.ActionBar[i] = Stack(Items.Stone, quantity: Get(Items.Stone).StackSize);
            for (int i = 0; i < Player.InventorySlots; i++) _player.Inventory[i] = Stack(Items.Stone, quantity: Get(Items.Stone).StackSize);
            Put(Stack(Items.IronSword, Enchantment.Siphon), null);
            _actions.ReturnEnchantingItems();
            Assert.Equal(Enchantment.Siphon, Assert.Single(_map.pickups.GetItems()).Stack.Enchantment);
        }

        [Fact]
        public void EnchantedGear_IsNoIngredient()
        {
            var crafting = new CraftingManager();
            var recipe = Assert.Single(crafting.Recipes, r => r.OutputItemId == (int)Items.SlimeSlayer);
            _player.RestoreLevel(10);
            _player.AddItem(Get(Items.Gel), 10);
            _player.Inventory[0] = Stack(Items.WoodenSword, Enchantment.Embers);
            Assert.False(crafting.CanCraft(_player, recipe));

            _player.Inventory[1] = Stack(Items.WoodenSword);
            Assert.True(crafting.Craft(_player, recipe));
            Assert.Equal(Enchantment.Embers, _player.Inventory[0].Enchantment);
            Assert.Null(_player.Inventory[1]);
        }

        // --- Saves ---

        [Fact]
        public void Enchantment_IsSavedByItsName()
        {
            Wear(Items.IronBoots, Enchantment.Leaping);
            SaveDataManager.SavePlayerData(_player);
            var loaded = SaveDataManager.LoadPlayerData();
            Assert.Equal((Enchantment.Leaping, "Iron Boots"), (loaded.Equipment[3].Enchantment, loaded.Equipment[3].Item.Name));
            Assert.Contains("\"Leaping\"", JsonSerializer.Serialize(Stack(Items.IronBoots, Enchantment.Leaping)));
        }

        [Fact]
        public void OldSaves_HaveNoEnchantments()
        {
            var old = JsonSerializer.Deserialize<InventoryItem>("""{ "ItemId": 50, "Quantity": 1 }""")!;
            Assert.Null(old.Enchantment);
            Assert.DoesNotContain("Enchantment", JsonSerializer.Serialize(old));
        }

        // --- Getting them ---

        [Fact]
        public void Table_IsMadeAtTheCraftingTable_AndMakesTheCommonScrolls()
        {
            var crafting = new CraftingManager();
            Assert.Equal("Crafting Table", Assert.Single(crafting.Recipes, r => r.OutputItemId == (int)Items.EnchantingTable).RequiredStation);
            var made = crafting.Recipes.Where(r => r.RequiredStation == "Enchanting Table").Select(r => (Items)r.OutputItemId);
            Assert.Equal(new[] { Items.ScrollOfWard, Items.ScrollOfThorns, Items.ScrollOfSwiftness, Items.ScrollOfLeaping, Items.ScrollOfThrift, Items.ScrollOfMeditation, Items.ScrollOfWrath, Items.ScrollOfVitality, Items.ScrollOfProspecting, Items.ScrollOfCloudstep }, made);
        }

        [Fact]
        public void Table_CanBePlaced_AndOpensItsWindow()
        {
            for (int x = 14; x < 16; x++) _map.SetTile(_map.GetTileAt(x, 14), (int)TileType.Stone);
            Assert.True(_map.PlaceItem(1, 12 * _map.TilesWide + 14, Get(Items.EnchantingTable)));
            var cursor = new MapCursor(_map, new Vector2(14.5f, 12.5f) * Global.TileSize);
            Assert.Equal("Enchanting Table", _actions.Interact(cursor)?.PlacedItem.Name);
        }

        [Theory]
        [InlineData(Items.ScrollOfEmbers)]
        [InlineData(Items.ScrollOfSiphon)]
        public void RareScrolls_AreOnlyFound_InDeepChestsAndOnTheGuardian(Items scroll)
        {
            Assert.DoesNotContain(new CraftingManager().Recipes, r => r.OutputItemId == (int)scroll);
            Assert.Equal(new[] { Layer.Underground, Layer.Underworld }, Global.LootTiers.Where(tier => tier.Items.Any(i => i.ItemId == (int)scroll)).Select(tier => tier.Layer));
            Assert.Equal("Quartz Guardian", Assert.Single(DataLoader.LoadMobs(Global.ReferenceItems), mob => mob.Drops.Any(d => d.ItemId == (int)scroll)).Name);
        }

        [Fact]
        public void Details_SayWhatAScrollDoes_AndWhatGearHas()
        {
            var scroll = ItemDetails.For(Get(Items.ScrollOfThrift), Global.ReferenceItems, new List<Recipe>());
            Assert.Equal("Enchantment scroll", scroll.Kind);
            Assert.Equal(new[] { "Thrift: +1 point of the skill Thrift (10% chance to save ammunition)", "For: gloves" }, scroll.Stats);
            var chestplate = ItemDetails.For(Get(Items.IronChestplate), Global.ReferenceItems, new List<Recipe>(), Enchantment.Ward);
            Assert.Contains("Enchanted with Ward: +2 defense", chestplate.Stats);
        }
    }
}
