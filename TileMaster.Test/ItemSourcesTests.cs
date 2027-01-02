using TileMaster.Data;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class ItemSourcesTests
    {
        public ItemSourcesTests()
        {
            TestHelper.Initialize();
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
        }

        private static List<ItemEntry> GetEntries(Difficulty difficulty = Difficulty.Normal) => ItemEntry.CreateAll(new CraftingManager().Recipes, difficulty);

        private static List<string> GetSources(Items item, Difficulty difficulty = Difficulty.Normal) =>
            GetEntries(difficulty)[(int)item].Sources.Select(source => source.ToString()).ToList();

        [Fact]
        public void EveryItem_ComesFromSomewhere()
        {
            // A new item that is in no recipe, drop, chest nor block is probably a mistake. If the code gives it, add it to ItemSources
            var missing = GetEntries().Where(entry => entry.Sources.Count == 0).Select(entry => (Items)entry.Item.Id);

            Assert.Equal(new[] { Items.Pickaxe, Items.Dart, Items.Boulder }, missing);
        }

        [Theory]
        [InlineData(Items.CopperPickaxe, "Carried: from the start of a new world", "Made: at the Anvil from 8 Copper Ingot, 3 Any Wood")]
        [InlineData(Items.Torch, "Made: 3 by hand from 1 Any Wood, 1 Gel", "Dropped by: Zombie (in its hand), 5% (anywhere, in the dark)", "In chests: on the surface (10-20), 100%")]
        [InlineData(Items.CactusHelmet, "Made: at the Crafting Table from 5 Cactus, from level 5 on")]
        [InlineData(Items.IronIngot, "Made: at the Furnace from 2 Iron Ore")]
        [InlineData(Items.KingsGreatsword, "Dropped by: Skeleton King, 50%, from the Iron Age on (asleep on a bone throne)")]
        [InlineData(Items.IceBow, "Dropped by: any enemy in the tundra forest, 0.5%")]
        [InlineData(Items.NightmareEssence, "Dropped by: any enemy during a nightmare, 10%", "Dropped by: Witch, 30% (on the surface, during a nightmare)")]
        [InlineData(Items.Butterfly, "Caught: Butterfly, with a bug net (in the forest, by day)")]
        [InlineData(Items.SteelSword, "In chests: in the underworld, 8%", "In chests: behind secret doors of the dungeon, 10%")]
        [InlineData(Items.CopperHelmet, "In chests: in the caverns, 12.5%")]
        [InlineData(Items.Sandfish, "Fished: in the desert")]
        [InlineData(Items.Rockfish, "Fished: from the caverns down")]
        [InlineData(Items.WaterBucket, "Filled: with an empty bucket, from water")]
        [InlineData(Items.CopperOre, "Mined: the dirt below the surface, the upper part of the rock")]
        [InlineData(Items.Ruby, "Mined: ruby ore (the depths), with the Bronze Pickaxe or better")]
        [InlineData(Items.TreeSeed, "Mined: tree trunk, 10% (the forest, the dark forest)")]
        [InlineData(Items.Leaves, "Cut: leaves of trees, with shears")]
        [InlineData(Items.Chest, "Picked up: buildings, the dungeon")]
        public void Sources_TellWhereItComesFrom(Items item, params string[] expected)
        {
            var sources = GetSources(item);
            Assert.All(expected, source => Assert.Contains(source, sources));
        }

        [Fact]
        public void SmeltedGear_IsASourceOfItsMaterials()
        {
            Assert.Contains("Iron Sword", Assert.Single(GetSources(Items.IronIngot), source => source.StartsWith("Smelted from: ")));
        }

        [Fact]
        public void BlocksThatAreOnlyCrafted_AreNotMined()
        {
            // They would only give back the one that was placed
            Assert.DoesNotContain(GetSources(Items.IpeWoodBlock), source => source.StartsWith("Mined"));
        }

        [Fact]
        public void DropChances_FollowTheDifficulty()
        {
            static List<string> Drops(Difficulty difficulty) => GetSources(Items.RingOfWar, difficulty).Where(source => source.StartsWith("Dropped by")).ToList();

            Assert.NotEqual(Drops(Difficulty.Normal), Drops(Difficulty.Hard));
        }

        [Theory]
        [InlineData("", Items.Dirt, true)]
        [InlineData("  ", Items.Dirt, true)]
        [InlineData("iron SWORD", Items.IronSword, true)]
        [InlineData("iron sword", Items.CopperSword, false)]
        [InlineData("zombie", Items.RingOfWar, true)]  // who drops it
        [InlineData("zombie", Items.Dirt, false)]
        [InlineData("campfire", Items.Torch, true)]    // what it is for
        [InlineData("114", Items.RingOfWar, true)]
        [InlineData("114", Items.Dirt, false)]
        public void Search_LooksAtEverythingAboutTheItem(string search, Items item, bool isFound)
        {
            Assert.Equal(isFound, GetEntries()[(int)item].Matches(search));
        }
    }
}
