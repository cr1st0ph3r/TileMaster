using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The ground is at row 40. The player stands on it at column 10, at the shore of a lake from column 16 on.</summary>
    public class FishingTests : IDisposable
    {
        private const int Ground = 40;
        private const int Shore = 16;
        private const int Tile = 16;
        private class TestPlayer : Player
        {
            public ToolSwing CurrentSwing => (ToolSwing)typeof(Player).GetField("_swing", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(this)!;
        }

        private static readonly GameTime Step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly List<string> _messages = new();
        private Map.Map _map;
        private TestPlayer _player;
        private FishingManager _fishing;
        private PlayerActions _actions;

        public FishingTests()
        {
            TestHelper.Initialize();
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            SetUp(20, 6);
        }

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        private void SetUp(int width, int depth, TileType ground = TileType.Dirt, bool lava = false, int groundLevel = Ground)
        {
            _map = TestHelper.CreateTestMap(3, 2, groundLevel);
            for (int x = 0; x < _map.TilesWide; x++)
                for (int y = Ground; y < _map.TilesHigh; y++)
                {
                    var tile = _map.GetTileAt(x, y);
                    bool isLake = x >= Shore && x < Shore + width && y < Ground + depth;
                    if (isLake) _map.water.SetWater(tile, WaterManager.Full, lava);
                    else _map.SetTile(tile, (int)ground);
                }

            _messages.Clear();
            _map.Notified += (message, _, _) => _messages.Add(message);
            _player = new TestPlayer();
            _player.Teleport(new Vector2(10 * Tile, Ground * Tile - 42));
            var mobs = new MobManager(_map, _player, null, new Random(1));
            _fishing = new FishingManager(_map, _player, new Random(1));
            _actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs.Mobs), new BombManager(_map, _player, mobs.Mobs), new Random(1), _fishing);
            Give(0, Items.FishingRod, 1);
            Give(1, Items.Snail, 50);
            _player.HeldItem = Get(Items.FishingRod);
        }

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private void Give(int slot, Items item, int quantity) => _player.ActionBar[slot] = new InventoryItem(Get(item), quantity);

        private int Count(Items item) => _player.ActionBar.Values.Concat(_player.Inventory.Values).Where(s => s?.Item.Id == (int)item).Sum(s => s.Quantity);

        /// <summary>Clicks on the lake, or on another column.</summary>
        private void Click(int x = Shore + 6, bool isClick = true)
        {
            _player.UseCooldown = 0;
            _actions.UseItem(new MapCursor(_map, new Vector2(x + 0.5f, Ground - 8) * Tile), 0, false, isClick);
        }

        private bool RunUntil(Func<bool> condition, float seconds)
        {
            for (int i = 0; i < seconds * 60; i++)
            {
                if (condition()) return true;
                _fishing.Update(Step);
            }
            return condition();
        }

        private bool WaitForBite(float seconds = 300) => RunUntil(() => _fishing.State == FishingState.Biting, seconds);

        [Fact]
        public void Line_LandsInTheLake_AndFloatsAtTheSurface()
        {
            int splashes = 0;
            _fishing.Splashed += _ => splashes++;
            Click();

            Assert.Equal(FishingState.Flying, _fishing.State);
            Assert.True(RunUntil(() => _fishing.State == FishingState.Floating, 3));
            RunUntil(() => false, 1);
            Assert.Equal(1, splashes);
            Assert.InRange(_fishing.Position.Y, Ground * Tile - 1, Ground * Tile + 1);
            Assert.True(_fishing.Position.X > Shore * Tile);
            Assert.Equal(_fishing.Position, _player.LineEnd);
        }

        [Fact]
        public void Bite_IsCaught_WhenTheLineIsPulledInAtOnce()
        {
            Click();
            Assert.True(WaitForBite());
            Assert.Equal(49, Count(Items.Snail));

            Click();

            Assert.Equal(FishingState.None, _fishing.State);
            Assert.Null(_player.LineEnd);
            var caught = Assert.Single(_map.pickups.GetItems());
            Assert.Contains(Global.FishingCatches, c => c.ItemId == caught.Stack.ItemId && c.LivesIn(Biome.Forest, Layer.Surface));
        }

        [Fact]
        public void Bite_GetsAway_WhenThePlayerIsSlow_AndTheBaitIsGone()
        {
            Click();
            Assert.True(WaitForBite());
            Assert.True(RunUntil(() => _fishing.State == FishingState.Floating, FishingRules.BiteSeconds + 0.1f));
            Assert.Contains("It got away.", _messages);

            Click();
            Assert.Empty(_map.pickups.GetItems());
            Assert.Equal(49, Count(Items.Snail));
        }

        [Fact]
        public void PullingInTooEarly_CatchesNothing_AndKeepsTheBait()
        {
            Click();
            RunUntil(() => _fishing.State == FishingState.Floating, 3);
            Click();

            Assert.Equal(FishingState.None, _fishing.State);
            Assert.Empty(_map.pickups.GetItems());
            Assert.Equal(50, Count(Items.Snail));
        }

        [Fact]
        public void HoldingTheButton_CastsOnlyOnce()
        {
            Click();
            for (int i = 0; i < 10; i++) Click(isClick: false);
            Assert.Equal(FishingState.Flying, _fishing.State);
        }

        [Fact]
        public void WithoutBait_TheLineIsNotCast_AndItIsPulledInWhenItRunsOut()
        {
            _player.ActionBar[1] = null;
            Click();
            Assert.Equal(FishingState.None, _fishing.State);
            Assert.Single(_messages);

            // The last one can still catch something
            Give(1, Items.Snail, 1);
            Click();
            Assert.True(WaitForBite());
            Assert.Equal(0, Count(Items.Snail));
            Assert.True(RunUntil(() => _fishing.State == FishingState.None, FishingRules.BiteSeconds + 0.1f));
            Assert.Contains("You are out of bait.", _messages);
        }

        [Fact]
        public void Bait_OfTheActionBarGoesFirst()
        {
            _player.ActionBar[1] = null;
            _player.Inventory[0] = new InventoryItem(Get(Items.Snail), 5);
            Give(3, Items.GlowingSnail, 5);
            Click();
            Assert.True(WaitForBite());

            Assert.Equal((4, 5), (Count(Items.GlowingSnail), Count(Items.Snail)));
        }

        [Fact]
        public void Puddles_HaveNoFish()
        {
            SetUp(14, 1);
            Click();
            Assert.False(WaitForBite());
            Assert.Single(_messages, "There is too little water here for fish.");
        }

        [Fact]
        public void Lava_BurnsTheLine()
        {
            SetUp(20, 6, lava: true);
            Click();
            Assert.True(RunUntil(() => _fishing.State == FishingState.None, 3));
            Assert.Equal(50, Count(Items.Snail));
        }

        [Fact]
        public void OnTheGround_NothingBites()
        {
            Click(0);
            Assert.False(WaitForBite(60));
            Assert.True(_player.LineEnd!.Value.X < _player.GetPosition().X);
            Click();
            Assert.Equal(FishingState.None, _fishing.State);
        }

        [Fact]
        public void Line_IsGone_WhenAnotherItemIsSelected_OrThePlayerGoesAway()
        {
            Click();
            _player.HeldItem = Get(Items.Torch);
            _fishing.Update(Step);
            Assert.Equal(FishingState.None, _fishing.State);

            _player.HeldItem = Get(Items.FishingRod);
            Click();
            RunUntil(() => _fishing.State == FishingState.Floating, 3);
            _player.Teleport(_fishing.Position + new Vector2((FishingManager.LineTiles + 2) * Tile, 0));
            _fishing.Update(Step);
            Assert.Equal(FishingState.None, _fishing.State);
        }

        [Fact]
        public void Float_FollowsTheWater()
        {
            Click();
            RunUntil(() => _fishing.State == FishingState.Floating, 3);
            for (int x = Shore; x < Shore + 20; x++)
                for (int y = Ground; y < Ground + 3; y++) _map.water.SetWater(_map.GetTileAt(x, y), 0);

            RunUntil(() => false, 2);
            Assert.Equal(FishingState.Floating, _fishing.State);
            Assert.InRange(_fishing.Position.Y, (Ground + 3) * Tile - 1, (Ground + 3) * Tile + 2);
        }

        [Fact]
        public void Volume_CountsConnectedWaterUpToTheLimit()
        {
            Assert.Equal(120, _map.water.GetVolume(_map.GetTileAt(Shore, Ground), 1000));
            Assert.Equal(50, _map.water.GetVolume(_map.GetTileAt(Shore, Ground), 50));
            Assert.Equal(0, _map.water.GetVolume(_map.GetTileAt(0, 0), 50));

            // A wall across the lake
            for (int y = Ground; y < Ground + 6; y++) _map.SetTile(_map.GetTileAt(Shore + 5, y), (int)TileType.Stone);
            Assert.Equal(30, _map.water.GetVolume(_map.GetTileAt(Shore, Ground), 1000));
        }

        [Fact]
        public void BiteChance_GrowsWithTheWaterAndTheBait()
        {
            Assert.Equal(0f, FishingRules.GetBiteChance(100, FishingRules.MinWater - 1));
            Assert.True(FishingRules.GetBiteChance(20, FishingRules.MinWater) > 0f);
            Assert.True(FishingRules.GetBiteChance(20, 150) > FishingRules.GetBiteChance(20, 50));
            Assert.True(FishingRules.GetBiteChance(50, 50) > FishingRules.GetBiteChance(20, 50));
            Assert.Equal(FishingRules.GetBiteChance(20, FishingRules.MaxWater), FishingRules.GetBiteChance(20, 5000));
            Assert.InRange(FishingRules.GetBiteChance(100, 5000), 0.9f, 1f);
        }

        private static HashSet<Items> GetCatches(Biome? biome, Layer layer, int water = 300, int bait = 100)
        {
            var random = new Random(1);
            return Enumerable.Range(0, 5000).Select(_ => FishingRules.Pick(Global.FishingCatches, biome, layer, water, bait, random))
                .Where(c => c != null).Select(c => (Items)c.ItemId).ToHashSet();
        }

        [Theory]
        [InlineData(Biome.Forest, Layer.Surface, Items.Trout)]
        [InlineData(Biome.Desert, Layer.Surface, Items.Sandfish)]
        [InlineData(Biome.TundraForest, Layer.Surface, Items.Icefin)]
        [InlineData(Biome.Fungal, Layer.Underground, Items.Sporefish)]
        [InlineData(Biome.Geode, Layer.Underground, Items.CrystalTetra)]
        [InlineData(Biome.Void, Layer.Surface, Items.VoidAngler)]
        public void EachBiome_HasAFishOfItsOwn(Biome biome, Layer layer, Items fish)
        {
            Assert.Contains(fish, GetCatches(biome, layer));
            foreach (var other in Enum.GetValues<Biome>().Where(b => b != biome))
                foreach (var otherLayer in Enum.GetValues<Layer>()) Assert.DoesNotContain(fish, GetCatches(other, otherLayer));
        }

        [Fact]
        public void PlainCaves_HaveTheirFish_AndTheVoidOnlyItsOwn()
        {
            Assert.Superset(new HashSet<Items> { Items.BlindCavefish, Items.Rockfish }, GetCatches(null, Layer.Caverns));
            Assert.DoesNotContain(Items.Carp, GetCatches(null, Layer.Caverns));
            Assert.DoesNotContain(Items.Rockfish, GetCatches(Biome.Forest, Layer.Surface));
            Assert.Equal(new HashSet<Items> { Items.VoidAngler }, GetCatches(Biome.Void, Layer.Underground));
        }

        [Fact]
        public void GoldenCarp_NeedsALargeLakeAndGoodBait()
        {
            Assert.Contains(Items.GoldenCarp, GetCatches(Biome.Forest, Layer.Surface, 100, Get(Items.GlowingSnail).BaitPower));
            Assert.DoesNotContain(Items.GoldenCarp, GetCatches(Biome.Forest, Layer.Surface, 99, Get(Items.GlowingSnail).BaitPower));
            Assert.DoesNotContain(Items.GoldenCarp, GetCatches(Biome.Forest, Layer.Surface, 300, Get(Items.Snail).BaitPower));
        }

        [Fact]
        public void MostCatches_AreFish()
        {
            var random = new Random(1);
            int fish = Enumerable.Range(0, 10000)
                .Count(_ => Global.ReferenceItems[FishingRules.Pick(Global.FishingCatches, Biome.Forest, Layer.Surface, 300, 20, random).ItemId].IsFish);
            Assert.InRange(fish / 10000f, 0.88f, 0.92f);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void AnglerPotion_MakesTheBaitGoodEnoughForTheGoldenCarp(bool drinks)
        {
            Give(1, Items.Snail, 1000);
            if (drinks) Assert.True(_player.Drink(Get(Items.AnglerPotion).Potion, out _));
            var hooked = typeof(FishingManager).GetField("_hooked", BindingFlags.Instance | BindingFlags.NonPublic)!;

            Click();
            var bites = new HashSet<Item>();
            for (int i = 0; i < 300; i++)
            {
                Assert.True(WaitForBite());
                bites.Add((Item)hooked.GetValue(_fishing)!);
                RunUntil(() => _fishing.State != FishingState.Biting, 5);
            }
            Assert.Equal(drinks, bites.Contains(Get(Items.GoldenCarp)));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Skills_SaveBait_AndCatchTwoFishAtOnce(bool isSkilled)
        {
            const int Bites = 400;
            Give(1, Items.Snail, 1000);
            _player.RestoreLevel(LevelRules.MaxLevel);
            if (isSkilled)
            {
                foreach (var skill in SkillRules.GetTree(SkillTree.Fishing))
                    while (_player.Learn(skill)) { }
            }

            int fish = 0, others = 0;
            var before = _map.pickups.GetItems().Count;
            for (int i = 0; i < Bites; i++)
            {
                Click();
                Assert.True(WaitForBite());
                Click();
                var items = _map.pickups.GetItems().Skip(before).ToList();
                before += items.Count;
                Assert.Single(items.Select(item => item.Stack.Item).Distinct());
                if (items[0].Stack.Item.IsFish) fish += items.Count - 1;
                else others += items.Count - 1;
            }

            Assert.Equal(0, others);
            if (isSkilled)
            {
                Assert.InRange((1000 - Count(Items.Snail)) / (double)Bites, 0.47, 0.63);
                Assert.InRange(fish / (double)Bites, 0.2, 0.35);
            }
            else Assert.Equal((Bites, 0), (1000 - Count(Items.Snail), fish));
        }

        [Fact]
        public void EveryFish_CanBeCaught() =>
            Assert.All(Global.ReferenceItems.Where(item => item.IsFish), fish => Assert.Contains(Global.FishingCatches, c => c.ItemId == fish.Id));

        [Theory]
        [InlineData("""[{ "Item": "Nessie", "Weight": 1 }]""")]
        [InlineData("""[{ "Item": "Carp", "Weight": 0 }]""")]
        [InlineData("""[{ "Item": "Carp", "Weight": 1, "MinWater": 5000 }]""")]
        [InlineData("""[{ "Item": "Carp", "Weight": 1, "MinBait": 99 }]""")]
        [InlineData("""[{ "Item": "Carp", "Weight": 1, "TopLayer": "Caverns", "BottomLayer": "Surface" }]""")]
        public void Mistakes_AreReported(string json) =>
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseFishingCatches(json, Global.ReferenceItems));

        [Theory]
        [InlineData(Mobs.Snail, Items.Snail)]
        [InlineData(Mobs.GlowingSnail, Items.GlowingSnail)]
        [InlineData(Mobs.Worm, Items.Worm)]
        [InlineData(Mobs.Grasshopper, Items.Grasshopper)]
        [InlineData(Mobs.Butterfly, Items.Butterfly)]
        [InlineData(Mobs.Firefly, Items.Firefly)]
        [InlineData(Mobs.Scarab, Items.Scarab)]
        [InlineData(Mobs.FrostMoth, Items.FrostMoth)]
        [InlineData(Mobs.CaveCricket, Items.CaveCricket)]
        [InlineData(Mobs.FungusBeetle, Items.FungusBeetle)]
        [InlineData(Mobs.VoidMoth, Items.VoidMoth)]
        public void BugNet_CatchesCritters(Mobs critter, Items item)
        {
            var mobs = new MobManager(_map, _player, null, new Random(1));
            // In front of the shoulder, because nothing has a texture here to be longer
            var place = _player.GetPosition() + new Vector2(8, 5);
            mobs.Spawn(Global.ReferenceMobs[(int)critter], place);
            mobs.Spawn(Global.ReferenceMobs[(int)Mobs.Slime], place);
            Give(0, Items.BugNet, 1);
            Click();

            var caught = new List<Item>();
            for (int i = 0; i < 30; i++)
            {
                _player.CurrentSwing.Update(1 / 60f);
                caught.AddRange(mobs.CatchCritters().Select(c => c.Item));
                _player.HitMobs(mobs.Mobs, _map);
            }

            Assert.Same(Get(item), Assert.Single(caught));
            var left = Assert.Single(mobs.Mobs);
            Assert.Equal((int)Mobs.Slime, left.ReferenceId);
            Assert.Equal(left.MaxHealth, left.Health);
            Assert.Empty(_player.Records.Defeated);
        }

        [Fact]
        public void EveryCritter_CanBeCaught_AndIsBait() => Assert.All(Global.ReferenceMobs.Where(mob => mob.MobType == MobType.Critter), mob =>
            Assert.InRange(Global.ReferenceItems[mob.CaughtItemId].BaitPower, 1, 100));

        [Fact]
        public void Swords_CatchNothing()
        {
            var mobs = new MobManager(_map, _player, null, new Random(1));
            var snail = mobs.Spawn(Global.ReferenceMobs[(int)Mobs.Snail], _player.GetPosition() + new Vector2(8, 5));
            Give(0, Items.Rockfish, 1);
            Click();
            for (int i = 0; i < 30; i++)
            {
                _player.CurrentSwing.Update(1 / 60f);
                Assert.Empty(mobs.CatchCritters());
                _player.HitMobs(mobs.Mobs, _map);
            }
            Assert.True(snail.Health < snail.MaxHealth); // a rockfish hits like a sword
        }
    }
}
