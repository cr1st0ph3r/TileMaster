using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class ItemDetailsTests
    {
        public ItemDetailsTests()
        {
            TestHelper.Initialize();
        }

        private static ItemDetails Get(Items item) =>
            ItemDetails.For(Global.ReferenceItems.First(i => i.Id == (int)item), Global.ReferenceItems, new CraftingManager().Recipes);

        [Theory]
        [InlineData(Items.SteelSword, "Melee weapon", "Damage: 32", "Knockback: 4", "Use time: 0.4 s", "Smelts into: 6 Iron Ingot")]
        [InlineData(Items.Slingshot, "Ranged weapon", "Damage: 5", "Knockback: 2", "Range: up to 100 blocks", "Ammo: Pebble", "Use time: 1 s")]
        [InlineData(Items.Pebble, "Ammunition", "Ammo for: Slingshot")]
        [InlineData(Items.WoodenBow, "Ranged weapon", "Damage: 6", "Knockback: 2", "Range: up to 100 blocks", "Ammo: Wooden Arrow, Fire Arrow, Void Arrow", "Use time: 0.8 s")]
        [InlineData(Items.IceBow, "Ranged weapon", "Damage: 9", "Knockback: 2", "Range: up to 100 blocks", "Frozen: 5% chance, for 3 s", "Use time: 0.8 s")]
        [InlineData(Items.VoidBow, "Ranged weapon", "Damage: 12", "Knockback: 2", "Range: up to 100 blocks", "Void flames: 5% chance, for 3 s", "Ammo: Wooden Arrow, Fire Arrow, Void Arrow", "Use time: 0.8 s")]
        [InlineData(Items.WoodenArrow, "Ammunition", "Damage: +2", "Ammo for: Wooden Bow, Void Bow", "Used to make: Fire Arrow, Scroll of Thrift")]
        [InlineData(Items.FireArrow, "Ammunition", "Damage: +6", "Burning: 50% chance, for 3 s", "Ammo for: Wooden Bow, Void Bow", "Light: orange, flickering")]
        [InlineData(Items.VoidArrow, "Ammunition", "Damage: +9", "Void flames: 5% chance, for 3 s", "Ammo for: Wooden Bow, Void Bow")]
        [InlineData(Items.Pickaxe, "Tool", "Mining power: 20", "Use time: 0.25 s")]
        [InlineData(Items.Hammer, "Tool", "Use time: 1 s")]
        [InlineData(Items.Dirt, "Block", "Hardness: 30", "Used to make: Dirt Bomb")]
        [InlineData(Items.Clay, "Block", "Hardness: 30", "Used to make: Clay Brick, Roof Tiles, Plaster, Potted Flower")]
        [InlineData(Items.Mud, "Block", "Hardness: 30", "Used to make: Mud Brick, Clay")]
        [InlineData(Items.ClayBrick, "Block", "Hardness: 50")]
        [InlineData(Items.MudBrick, "Block", "Hardness: 40")]
        [InlineData(Items.RoofTiles, "Block", "Hardness: 40")]
        [InlineData(Items.TreeSeed, "Plant")]
        [InlineData(Items.Fungus, "Plant", "Used to make: Fungus Lamp, Glow Potion, Red Glowstick, Green Glowstick, Blue Glowstick, Mushroom Stew")]
        [InlineData(Items.YellowIpeSeed, "Plant")]
        [InlineData(Items.GrassSeed, "Plant")]
        [InlineData(Items.Sandstone, "Block", "Hardness: 50", "Used to make: Sandstone Brick")]
        [InlineData(Items.SandstoneBrick, "Block", "Hardness: 70")]
        [InlineData(Items.Glass, "Block", "Hardness: 30", "Used to make: Alchemy Table, Jewelcrafting Station, Glass Bottle, Light Post, Grandfather Clock")]
        [InlineData(Items.Cactus, "Plant", "Used to make: Green Torch, Cactus Sword, Cactus Helmet, Cactus Chestplate, Cactus Leggings, Cactus Boots, Cactus Gloves, Swiftness Potion, Green Glowstick, Scroll of Thorns, Thorns Potion")]
        [InlineData(Items.CactusSword, "Melee weapon", "Damage: 8", "Knockback: 1", "Use time: 0.25 s")]
        [InlineData(Items.WoodenSword, "Melee weapon", "Damage: 5", "Knockback: 2", "Use time: 0.4 s", "Used to make: Slime Slayer")]
        [InlineData(Items.SlimeSlayer, "Melee weapon", "Damage: 5", "Knockback: 2", "Use time: 0.4 s", "+5 damage against slimes")]
        [InlineData(Items.CactusBoots, "Boots", "Defense: 1", "Cactus armor: +2 defense with all 5 pieces", "Cactus armor: attackers take 1 damage with all 5 pieces")]
        [InlineData(Items.WoodenGloves, "Gloves", "Defense: 1")]
        [InlineData(Items.WoodenHelmet, "Headgear", "Defense: 1")]
        [InlineData(Items.Torch, "Light source", "Light: orange, flickering, goes out underwater", "Used to make: Campfire, Green Torch")]
        [InlineData(Items.GreenTorch, "Light source", "Light: light green, flickering, goes out underwater")]
        [InlineData(Items.Chest, "Container", "Size: 2 x 2 blocks")]
        [InlineData(Items.Anvil, "Crafting station", "Size: 2 x 1 blocks", "Makes: Lantern, Iron Bucket, Copper Helmet, Copper Chestplate, Copper Leggings, Copper Boots, Copper Gloves, Copper Sword, Copper Pickaxe, Bronze Helmet, Bronze Chestplate, Bronze Leggings, Bronze Boots, Bronze Gloves, Bronze Sword, Bronze Pickaxe, Iron Helmet, Iron Chestplate, Iron Leggings, Iron Boots, Iron Gloves, Iron Sword, Steel Sword, Iron Pickaxe, Void Helmet, Void Chestplate, Void Leggings, Void Boots, Void Gloves, Void Sword, Void Pickaxe, Bomb, Shears, Rockfish Maul, Icefin Blade, Light Post, Green Light Post, Red Light Post, Blue Light Post, Pliers, Wire, Dart Trap, Piercing Dart Trap, Fang Whistle, Copper Grappling Hook, Bronze Grappling Hook, Iron Grappling Hook, Void Grappling Hook", "Smelts into: 10 Stone")]
        [InlineData(Items.LightPost, "Light source", "Size: 3 x 6 blocks", "Light: bright white", "Smelts into: 2 Iron Ingot, 1 Glass")]
        [InlineData(Items.Furnace, "Crafting station", "Size: 2 x 3 blocks", "Light: orange, flickering, only while working", "Makes: Stone Brick, Basalt Brick, Sandstone Brick, Glass, Clay, Roof Tiles, Iron Ingot, Copper Ingot, Tin Ingot, Bronze Ingot, Void Ingot, Coal", "Smelts into: 10 Stone")]
        [InlineData(Items.Coal, "Material", "Used to make: Bomb, Fire Tome, Scroll of Wrath")]
        [InlineData(Items.Stone, "Block", "Hardness: 50", "Used to make: Campfire, Furnace, Anvil, Alchemy Table, Wooden Arrow, Void Arrow, Stone Brick, Stone Bomb, Boulder Trap, Slate Tiles")]
        [InlineData(Items.CopperOre, "Block", "Hardness: 60", "Used to make: Spelunker Potion, Copper Ingot, Red Glowstick, Emerald, Scroll of Prospecting")]
        [InlineData(Items.TinOre, "Block", "Hardness: 60", "Mined with: Copper Pickaxe or better", "Used to make: Tin Ingot, Topaz")]
        [InlineData(Items.IronBucket, "Tool", "Use time: 0.2 s", "Smelts into: 1 Iron Ingot")]
        [InlineData(Items.IronIngot, "Material", "Used to make: Iron Bucket, Iron Helmet, Iron Chestplate, Iron Leggings, Iron Boots, Iron Gloves, Iron Sword, Steel Sword, Iron Pickaxe, Bomb, Ring of Might, Ring of Resilience, Ring of War, Enchanting Table, Scroll of Ward, Light Post, Green Light Post, Red Light Post, Blue Light Post, Pliers, Dart Trap, Piercing Dart Trap, Fang Whistle, Iron Grappling Hook")]
        [InlineData(Items.IronChestplate, "Chestpiece", "Defense: 3", "Iron armor: +5 defense with all 5 pieces", "Smelts into: 3 Iron Ingot")]
        [InlineData(Items.VoidIngot, "Material", "Used to make: Void Helmet, Void Chestplate, Void Leggings, Void Boots, Void Gloves, Void Sword, Void Pickaxe, Void Grappling Hook")]
        [InlineData(Items.VoidChestplate, "Chestpiece", "Defense: 4", "Void armor: +7 defense with all 5 pieces", "Void armor: survives explosive traps with all 5 pieces", "Smelts into: 3 Void Ingot")]
        [InlineData(Items.TinIngot, "Material", "Used to make: Bronze Ingot")]
        [InlineData(Items.BronzeSword, "Melee weapon", "Damage: 20", "Knockback: 2", "Use time: 0.4 s", "Smelts into: 3 Bronze Ingot")]
        [InlineData(Items.BronzePickaxe, "Tool", "Mining power: 40", "Use time: 0.25 s", "Smelts into: 4 Bronze Ingot")]
        [InlineData(Items.MiningHelmet, "Headgear", "Defense: 1", "Light: white, only while worn")]
        [InlineData(Items.Gel, "Material", "Used to make: Torch, Slime Slayer, Fire Arrow, Healing Potion, Bomb, Sticky Bomb, Sticky Dirt Bomb, Sticky Stone Bomb, Sticky Red Glowstick, Sticky Green Glowstick, Sticky Blue Glowstick, Arcane Tome, Fire Tome, Ice Tome, Scroll of Leaping, Bug Net, Royal Lure")]
        [InlineData(Items.Bomb, "Explosive", "Damage: up to 60", "Explodes: 3 s after it touches something", "Used to make: Sticky Bomb, Water Bomb, Dirt Bomb, Stone Bomb, Explosive Trap")]
        [InlineData(Items.StoneBomb, "Explosive", "Creates: 20 blocks of stone", "Explodes: 3 s after it touches something", "Used to make: Sticky Stone Bomb")]
        [InlineData(Items.StickyBlueGlowstick, "Glowstick", "Shines: 5 min after throwing it, also underwater")]
        [InlineData(Items.AlchemyTable, "Crafting station", "Size: 2 x 2 blocks", "Makes: Healing Potion, Swiftness Potion, Ironskin Potion, Glow Potion, Spelunker Potion, Greater Healing Potion, Lava Ward Potion, Mana Potion, Angler Potion, Thorns Potion, Calm Potion, Clarity Potion, Hunter Potion, Wanderlust Potion, Potion of Return, Nightmare Potion", "Smelts into: 2 Glass, 2 Stone")]
        [InlineData(Items.HealingPotion, "Potion", "Heals: 40", "Next healing after: 30 s")]
        [InlineData(Items.ManaPotion, "Potion", "Restores: 50 mana")]
        [InlineData(Items.WanderlustPotion, "Potion", "Takes you to: a random place of the world")]
        [InlineData(Items.PotionOfReturn, "Potion", "Takes you to: where you started")]
        [InlineData(Items.NightmarePotion, "Potion", "Brings: a nightmare at the next dusk")]
        [InlineData(Items.NightmareEssence, "Material", "Used to make: Nightmare Potion, Dreamcatcher")]
        [InlineData(Items.Dreamcatcher, "Placeable", "No enemies appear while you are within 20 blocks of it")]
        [InlineData(Items.ArcaneTome, "Spell book", "Damage: 11", "Knockback: 2", "Range: up to 60 blocks", "Mana: 6", "Use time: 0.5 s", "Used to make: Angler Tome")]
        [InlineData(Items.FireTome, "Spell book", "Damage: 10", "Knockback: 2", "Range: up to 60 blocks", "Mana: 9", "Burning: 50% chance, for 3 s", "Use time: 0.6 s")]
        [InlineData(Items.IceTome, "Spell book", "Damage: 9", "Knockback: 1", "Range: up to 60 blocks", "Mana: 8", "Frozen: for 3 s", "Use time: 0.6 s")]
        [InlineData(Items.IronskinPotion, "Potion", "Lasts: 3 min")]
        [InlineData(Items.CookedFish, "Food", "Lasts: 5 min")]
        [InlineData(Items.IcefinBlade, "Melee weapon", "Damage: 16", "Knockback: 1", "Frozen: 30% chance, for 3 s", "Use time: 0.3 s", "Smelts into: 2 Bronze Ingot")]
        [InlineData(Items.LavaWardPotion, "Potion", "Lasts: 30 s")]
        [InlineData(Items.BasicSurvivalBook, "Book")]
        public void For_OnlyHasWhatMattersForTheItem(Items item, string kind, params string[] stats)
        {
            var details = Get(item);

            Assert.Equal(kind, details.Kind);
            Assert.Equal(stats, details.Stats);
        }

        /// <summary>The game goes on without a texture, so only this tells that one is missing.</summary>
        [Fact]
        public void EveryTextureOfAnItem_IsInItsFolder()
        {
            // The list that is built, because the output folder can keep textures that were removed
            string folder = AppContext.BaseDirectory;
            while (!File.Exists(Path.Combine(folder, "TileMaster.sln"))) folder = Path.GetDirectoryName(folder)!;
            string content = Path.Combine(folder, "TileMaster", "Content");
            var built = File.ReadAllLines(Path.Combine(content, "Content.mgcb")).ToHashSet();

            foreach (var item in Global.ReferenceItems.Where(i => !i.IsTile))
            {
                var names = new[] { item.TextureName, item.ActiveTextureName, item.OpenTextureName, item.UprightTextureName };
                foreach (string name in names.Where(n => n != null))
                {
                    string path = $"Items/{item.VariantOf ?? item.Name}/{name}.png";
                    Assert.True(built.Contains("/build:" + path) && File.Exists(Path.Combine(content, path)), $"{item.Name}: {path} is missing");
                }
                // These can't be used without one
                if (item.IsPlaceable || item.SwingTime > 0 || item.IsAmmo) Assert.True(item.TextureName != null, $"{item.Name} has no texture");
            }
        }

        [Fact]
        public void EveryItem_HasADescription()
        {
            Assert.All(Enum.GetValues<Items>(), item => Assert.NotNull(Get(item).Description));
        }

        [Theory]
        [InlineData(100, 200, 1000, 118)] // after the cursor
        [InlineData(900, 200, 1000, 682)] // doesn't fit, so before it
        [InlineData(100, 950, 1000, 0)]   // fits on neither side
        public void Panel_StaysInsideTheScreen(int cursor, int size, int screenSize, int expected)
        {
            Assert.Equal(expected, ItemInfoPanel.GetPosition(cursor, size, screenSize));
        }
    }
}
