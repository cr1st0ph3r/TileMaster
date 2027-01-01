using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class MobAlmanacTests
    {
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly MobManager _mobs;
        private readonly List<string> _added = new();

        public MobAlmanacTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _mobs.AddedToAlmanac += mob => _added.Add(mob.Name);
        }

        private static ReferenceMob Get(Mobs mob) => Global.ReferenceMobs[(int)mob];

        private static MobDetails Describe(Mobs mob, Difficulty difficulty = Difficulty.Normal, Age age = Age.Iron) =>
            MobDetails.For(Get(mob), Global.ReferenceItems, difficulty, age);

        private void Defeat(Mobs mob)
        {
            _mobs.Spawn(Get(mob), new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
            _mobs.Update(Frame, Everywhere, Everywhere);
        }

        [Fact]
        public void Entries_AreAllTheEnemies_WithADescription_AndTheBossesAtTheEnd()
        {
            var entries = MobAlmanac.Entries.ToList();

            Assert.Equal(Global.ReferenceMobs.Count(mob => mob.MobType == MobType.Enemy), entries.Count);
            Assert.DoesNotContain(Get(Mobs.Snail), entries);
            Assert.Equal(new[] { Get(Mobs.GiantSlime), Get(Mobs.SkeletonKing) }, entries.TakeLast(2));
            Assert.All(entries, mob => Assert.False(string.IsNullOrWhiteSpace(mob.Description), mob.Name));
        }

        [Fact]
        public void Enemy_IsAdded_OnceEnoughOfItsKindAreDefeated()
        {
            _player.Records.Defeated[(int)Mobs.Zombie] = MobAlmanac.DefeatsNeeded - 2;

            Defeat(Mobs.Zombie);
            Defeat(Mobs.FrozenZombie);
            Assert.False(MobAlmanac.IsUnlocked(_player, Get(Mobs.Zombie)));
            Assert.Empty(_added);

            Defeat(Mobs.Zombie);
            Assert.True(MobAlmanac.IsUnlocked(_player, Get(Mobs.Zombie)));
            Assert.False(MobAlmanac.IsUnlocked(_player, Get(Mobs.FrozenZombie)));

            // Told only once
            Defeat(Mobs.Zombie);
            Assert.Equal(new[] { "Zombie" }, _added);
            Assert.Equal(MobAlmanac.DefeatsNeeded + 1, MobAlmanac.GetDefeats(_player, Get(Mobs.Zombie)));
        }

        [Fact]
        public void Boss_IsAdded_AfterTheFirstDefeat()
        {
            Assert.False(MobAlmanac.IsUnlocked(_player, Get(Mobs.GiantSlime)));

            Defeat(Mobs.GiantSlime);
            Assert.True(MobAlmanac.IsUnlocked(_player, Get(Mobs.GiantSlime)));

            // Told only once
            Defeat(Mobs.GiantSlime);
            Assert.Equal(new[] { "Giant Slime" }, _added);
        }

        [Fact]
        public void Critters_AreNotAdded()
        {
            _player.Records.Defeated[(int)Mobs.Snail] = MobAlmanac.DefeatsNeeded - 1;
            Defeat(Mobs.Snail);
            Assert.Empty(_added);
        }

        [Fact]
        public void Drops_HaveTheirAmountAndChance_AlsoWhatSomeCarry()
        {
            var drops = Describe(Mobs.Zombie).Drops;

            Assert.Contains(drops, drop => (drop.Name, drop.Chance) == ("Torch (1-2)", "25%"));
            Assert.Contains(drops, drop => (drop.Name, drop.Chance) == ("Ring of Might", "0.5%"));
            Assert.Contains(drops, drop => (drop.Name, drop.Chance) == ("Torch (in its hand)", "5%"));
            Assert.Equal(Get(Mobs.Zombie).Drops.Count + 1, drops.Count);
        }

        [Theory]
        [InlineData(Difficulty.Peaceful, "100%", "25%")]
        [InlineData(Difficulty.Normal, "100%", "50%")]
        [InlineData(Difficulty.Hard, "100% +50%", "75%")]
        public void Drops_FollowTheDifficulty(Difficulty difficulty, string gel, string pebble)
        {
            var drops = Describe(Mobs.Slime, difficulty).Drops;

            Assert.Equal(gel, drops.Single(drop => drop.Item.Name == "Gel").Chance);
            Assert.Equal(pebble, drops.Single(drop => drop.Item.Name == "Pebble").Chance);
        }

        [Fact]
        public void Drops_TellTheAgeTheyNeed_UntilItIsReached()
        {
            Age? AgeFor(string item, Age age) => Describe(Mobs.Slime, age: age).Drops.Single(drop => drop.Item.Name == item).NeededAge;

            Assert.Null(AgeFor("Copper Ore", Age.Copper));
            Assert.Equal(Age.Bronze, AgeFor("Tin Ore", Age.Copper));
            Assert.Equal(Age.Iron, AgeFor("Iron Ore", Age.Bronze));
            Assert.Null(AgeFor("Iron Ore", Age.Iron));
        }

        [Fact]
        public void Stats_FollowTheData_AndTheDifficulty()
        {
            var stats = Describe(Mobs.EvilSnowman).Stats;
            Assert.Contains("Health 90, attack 22, defense 5", stats);
            Assert.Contains("Hits: frozen for 4 s", stats);
            Assert.Contains("Throws: Snowball (12 damage)", stats);
            Assert.DoesNotContain("Breaks doors", stats);

            stats = Describe(Mobs.EvilSnowman, Difficulty.Hard).Stats;
            Assert.Contains("Health 90, attack 33, defense 5", stats);
            Assert.Contains("Throws: Snowball (18 damage)", stats);
            Assert.Contains("Breaks doors", stats);

            Assert.Contains("Hits: 50% chance of burning for 4 s", Describe(Mobs.LavaSlime).Stats);
        }

        [Theory]
        [InlineData(Mobs.Slime, "on the surface")]
        [InlineData(Mobs.Zombie, "anywhere, in the dark")]
        [InlineData(Mobs.CaveBat, "on the surface and in caves, in the dark")]
        [InlineData(Mobs.MinerZombie, "deep underground, in the dark")]
        [InlineData(Mobs.RaincoatZombie, "in the forest, while it rains")]
        [InlineData(Mobs.FungalBat, "in fungal caves")]
        [InlineData(Mobs.VineSpider, "in the dark forest, in the dark")]
        [InlineData(Mobs.Hornet, "in the dark forest, by day")]
        [InlineData(Mobs.GiantSlime, "never on its own")]
        public void Place_FollowsTheSpawnRule(Mobs mob, string place) => Assert.Equal(place, MobDetails.DescribePlace(Get(mob).Spawn));
    }
}
