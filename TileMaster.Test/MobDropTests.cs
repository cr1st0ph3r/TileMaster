using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class MobDropTests
    {
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));

        private readonly Map.Map _map = TestHelper.CreateTestMap();

        private static List<ReferenceMob> Parse(string drops) =>
            DataLoader.ParseMobs($$"""[{ "Name": "Test", "Drops": {{drops}} }]""", Global.ReferenceItems);

        private static ReferenceMob MobWith(params MobDrop[] drops) =>
            new ReferenceMob { Name = "Test", Movement = "Walk", HitboxWidth = 16, HitboxHeight = 16, Health = 5, Drops = drops.ToList() };

        private static MobDrop Drop(Items item, double chance = 1, int min = 1, int max = 1) =>
            new MobDrop { ItemId = (int)item, Chance = chance, Min = min, Max = max };

        private List<(Item Item, int Quantity, Vector2 Position)> Defeat(ReferenceMob reference, MobManager mobs, bool? holdsItem = null)
        {
            var mob = mobs.Spawn(reference, new Vector2(100, 100), holdsItem);
            mob.TakeDamage(1000, Vector2.Zero);
            return mobs.Update(Frame, Everywhere, Everywhere);
        }

        private MobManager CreateManager() => new MobManager(_map, new Player(), null, new Random(1));

        [Fact]
        public void Parse_ReadsDrops()
        {
            var drops = Assert.Single(Parse("""[{ "Item": "Tree Seed", "Chance": 0.25, "Min": 2, "Max": 4 }, { "Item": "Wood" }]""")).Drops;

            Assert.Equal(new[] { ((int)Items.TreeSeed, 0.25, 2, 4), ((int)Items.Wood, 1.0, 1, 1) },
                drops.Select(d => (d.ItemId, d.Chance, d.Min, d.Max)));
        }

        [Theory]
        [InlineData("""[{ "Item": "Wodo" }]""", "Wodo")]
        [InlineData("""[{ "Item": "Wood", "Chance": 0 }]""", "Chance")]
        [InlineData("""[{ "Item": "Wood", "Chance": 25 }]""", "Chance")]
        [InlineData("""[{ "Item": "Wood", "Min": 0 }]""", "Min")]
        [InlineData("""[{ "Item": "Wood", "Min": 3, "Max": 2 }]""", "Max")]
        public void Parse_RejectsInvalidDrops(string drops, string problem)
        {
            var error = Assert.Throws<InvalidDataException>(() => Parse(drops));
            Assert.Contains("\"Test\"", error.Message);
            Assert.Contains(problem, error.Message);
        }

        [Theory]
        [InlineData("""[{ "Item": "Wood", "Chanse": 0.5 }]""")]
        [InlineData("""[{ "Chance": 0.5 }]""")]
        public void Parse_RejectsUnknownAndMissingProperties(string drops)
        {
            Assert.ThrowsAny<JsonException>(() => Parse(drops));
        }

        [Fact]
        public void DefeatedMob_LeavesItsDrops_OnceAndAtItsCenter()
        {
            var mobs = CreateManager();
            var drops = Defeat(MobWith(Drop(Items.Wood, min: 2, max: 2), Drop(Items.Stone)), mobs);

            Assert.Equal(new[] { ("Wood", 2), ("Stone", 1) }, drops.Select(d => (d.Item.Name, d.Quantity)));
            Assert.All(drops, d => Assert.Equal(new Vector2(108, 108), d.Position));
            Assert.Empty(mobs.Mobs);
            Assert.Empty(mobs.Update(Frame, Everywhere, Everywhere));
        }

        [Fact]
        public void Drops_FollowTheirChanceAndAmount()
        {
            var mobs = CreateManager();
            var reference = MobWith(Drop(Items.Wood, 0.25, 1, 3), Drop(Items.Stone, 0.5));
            var results = Enumerable.Range(0, 2000).Select(_ => Defeat(reference, mobs)).ToList();
            var wood = results.SelectMany(r => r).Where(d => d.Item.Name == "Wood").ToList();

            Assert.InRange(wood.Count, 400, 600);
            Assert.Equal(new[] { 1, 2, 3 }, wood.Select(d => d.Quantity).Distinct().Order());
            // Each one has its own chance
            Assert.Contains(results, r => r.Count == 0);
            Assert.Contains(results, r => r.Count == 2);
        }

        [Fact]
        public void DefeatedMob_LeavesTheItemItCarries()
        {
            var reference = MobWith();
            reference.HeldItem = new MobHeldItem { ItemId = (int)Items.Torch };
            var mobs = CreateManager();

            var drop = Assert.Single(Defeat(reference, mobs, holdsItem: true));
            Assert.Equal(("Torch", 1), (drop.Item.Name, drop.Quantity));
            Assert.Empty(Defeat(reference, mobs, holdsItem: false));
        }

        [Fact]
        public void DespawnedMob_LeavesNothing()
        {
            var mobs = CreateManager();
            mobs.Spawn(MobWith(Drop(Items.Wood)), new Vector2(100, 100));

            Assert.Empty(mobs.Update(Frame, Everywhere, new Rectangle(5000, 5000, 10, 10)));
            Assert.Empty(mobs.Mobs);
        }

        [Fact]
        public void EverySlime_AlwaysLeavesGel()
        {
            var slimes = DataLoader.LoadMobs(Global.ReferenceItems).Where(m => m.Name.EndsWith("Slime")).ToList();

            Assert.Equal(11, slimes.Count);
            Assert.All(slimes, s => Assert.Contains(Defeat(s, CreateManager()), d => d.Item.Name == "Gel"));
        }

        [Fact]
        public void Torches_AreMadeByHandFromWoodAndGel()
        {
            var player = new Player();
            var crafting = new CraftingManager();
            player.AddItem(Global.ReferenceItems[(int)Items.Wood], 1);
            player.AddItem(Global.ReferenceItems[(int)Items.Gel], 1);

            Assert.True(crafting.Craft(player, Assert.Single(crafting.GetAvailableRecipes(player), r => r.Name == "Torch")));
            var left = Assert.Single(player.ActionBar.Values.Concat(player.Inventory.Values), i => i?.Item != null);
            Assert.Equal(("Torch", 3), (left.Item.Name, left.Quantity));
        }

        [Fact]
        public void EveryEnemyInTheFile_LeavesSomething()
        {
            var enemies = DataLoader.LoadMobs(Global.ReferenceItems).Where(m => m.MobType == MobType.Enemy);
            Assert.All(enemies, m => Assert.NotEmpty(m.Drops));
        }

        /// <summary>What 1000 defeated mobs leave for a player who lost this much.</summary>
        private (int Hearts, int Stars) CountOrbs(int damage, int spentMana, MobType type = MobType.Enemy)
        {
            var random = new Random(1);
            var reference = MobWith();
            reference.MobType = type;
            for (int i = 0; i < 1000; i++)
            {
                // A new one each time, because levels give health
                var player = new Player();
                if (damage > 0) player.TakeDamage(damage, Vector2.Zero);
                Assert.True(player.TrySpendMana(spentMana));
                Assert.Empty(Defeat(reference, new MobManager(_map, player, null, random)));
            }

            var orbs = _map.pickups.GetOrbs();
            return (orbs.Count(orb => orb == Orb.Heart), orbs.Count(orb => orb == Orb.ManaStar));
        }

        [Fact]
        public void Enemies_LeaveHearts_WhileHealthIsLow()
        {
            var (hearts, stars) = CountOrbs(damage: 51, spentMana: 0);
            Assert.InRange(hearts, 150, 250);
            Assert.Equal(0, stars);
        }

        [Fact]
        public void Enemies_LeaveManaStars_WhileManaIsLow()
        {
            var (hearts, stars) = CountOrbs(damage: 0, spentMana: 51);
            Assert.Equal(0, hearts);
            Assert.InRange(stars, 150, 250);
        }

        [Fact]
        public void Enemies_LeaveNoOrbs_AtHalfOrMore() => Assert.Equal((0, 0), CountOrbs(damage: 50, spentMana: 50));

        [Fact]
        public void Critters_LeaveNoOrbs() => Assert.Equal((0, 0), CountOrbs(damage: 60, spentMana: 60, MobType.Critter));

        [Fact]
        public void Enemies_LeaveNoOrbs_ForADefeatedPlayer() => Assert.Equal((0, 0), CountOrbs(damage: 1000, spentMana: 60));
    }
}
