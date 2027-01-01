using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Uses the save file, so it must not run at the same time as other tests that do. See <see cref="SaveDataManager"/>.</summary>
    public class AchievementTests
    {
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly MobManager _mobs;
        private readonly AchievementManager _achievements;
        private readonly List<string> _unlocked = new();

        public AchievementTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _achievements = new AchievementManager(_map, _player);
            _achievements.Unlocked += achievement => _unlocked.Add(achievement.Id);
        }

        private void Check() => _achievements.Update(AchievementManager.CheckInterval);

        private static Achievement Get(string id) => Achievement.All.Single(achievement => achievement.Id == id);

        private static InventoryItem Stack(Items item) => new InventoryItem(Global.ReferenceItems[(int)item], 1);

        private static InventoryItem Stack(string name) => new InventoryItem(Global.ReferenceItems.Single(item => item.Name == name), 1);

        private void Defeat(Mobs mob)
        {
            _mobs.Spawn(Global.ReferenceMobs[(int)mob], new Vector2(100, 100)).TakeDamage(1000, Vector2.Zero);
            _mobs.Update(Frame, Everywhere, Everywhere);
        }

        [Fact]
        public void Ids_AreUnique_AndEveryGoalCanBeReached()
        {
            Assert.Equal(Achievement.All.Count, Achievement.All.Select(achievement => achievement.Id).Distinct().Count());
            Assert.All(Achievement.All, achievement => Assert.True(achievement.GetGoal() > 0, achievement.Id));
            int craftable = new CraftingManager().Recipes.Select(recipe => recipe.OutputItemId).Distinct().Count();
            Assert.True(craftable >= Get("JackOfAllTrades").GetGoal());
            Assert.Contains(Global.ReferenceItems, item => item.Quality == ItemQuality.Magical);
        }

        [Fact]
        public void NewPlayer_HasNone()
        {
            _player.ActionBar[0] = Stack(Items.CopperPickaxe);
            Check();
            Assert.Empty(_unlocked);
        }

        [Theory]
        [InlineData("Wooden Sword", 0)]
        [InlineData("Slime Slayer", 1)]
        [InlineData("Ring of the Guardian", 1)]
        public void SomethingSpecial_CountsMagicalAndRareItems(string item, int progress)
        {
            _player.ActionBar[0] = Stack(item);
            Assert.Equal(progress, Get("SomethingSpecial").GetProgress(_player));
        }

        [Fact]
        public void GearUp_NeedsArmorInEverySlot_OfAnyMaterial_AndStaysUnlocked()
        {
            _player.Equipment[0] = Stack("Mining Helmet");
            _player.Equipment[1] = Stack("Iron Chestplate");
            _player.Equipment[2] = Stack("Copper Leggings");
            _player.Equipment[3] = Stack("Cactus Boots");
            Check();
            Assert.Empty(_unlocked);
            Assert.Equal("4/5", Get("GearUp").GetProgressText(_player));

            _player.Equipment[4] = Stack("Bronze Gloves");
            Check();
            Assert.Equal(new[] { "GearUp" }, _unlocked);

            // Once, whatever happens later
            _player.Equipment[4] = null;
            Check();
            _player.Equipment[4] = Stack("Bronze Gloves");
            Check();
            Assert.Single(_unlocked);
            _player.Equipment.Clear();
            Assert.Equal("5/5", Get("GearUp").GetProgressText(_player));
        }

        [Fact]
        public void PerfectMatch_NeedsACompleteSet()
        {
            string[] pieces = { "Helmet", "Chestplate", "Leggings", "Boots", "Gloves" };
            for (int i = 0; i < pieces.Length; i++) _player.Equipment[i] = Stack("Copper " + pieces[i]);
            Check();
            Assert.Equal(new[] { "GearUp", "PerfectMatch" }, _unlocked);
        }

        [Fact]
        public void ZombieSlayer_NeedsOneOfEachZombie()
        {
            Defeat(Mobs.Zombie);
            Defeat(Mobs.Zombie);
            Defeat(Mobs.MinerZombie);
            Defeat(Mobs.FungalZombie);
            Check();
            Assert.Equal(new[] { "FirstBlood" }, _unlocked);
            Assert.Equal("3/8", Get("ZombieSlayer").GetProgressText(_player));

            Defeat(Mobs.FrozenZombie);
            Defeat(Mobs.VoidZombie);
            Defeat(Mobs.RaincoatZombie);
            Defeat(Mobs.LavaZombie);
            Defeat(Mobs.OvergrownZombie);
            Check();
            Assert.Contains("ZombieSlayer", _unlocked);
        }

        [Fact]
        public void Critters_AndMobsThePlayerDidNotHurt_AreNoEnemiesDefeated()
        {
            Defeat(Mobs.Snail);
            // Cactus everywhere, over a floor
            foreach (var tile in _map.Chunks.SelectMany(chunk => chunk.Tiles))
            {
                tile.TileId = (int)TileType.Cactus;
                tile.IsOccupied = tile.IsSolid = tile.Y >= 20;
            }
            var zombie = _mobs.Spawn(Global.ReferenceMobs[(int)Mobs.Zombie], new Vector2(200, 200));
            for (int i = 0; i < 60 * 60 && _mobs.Mobs.Contains(zombie); i++) _mobs.Update(Frame, Everywhere, Everywhere);
            Assert.DoesNotContain(zombie, _mobs.Mobs);

            Check();
            Assert.Empty(_unlocked);
            Assert.DoesNotContain((int)Mobs.Zombie, _player.Records.Defeated.Keys);
        }

        [Fact]
        public void MonsterHunter_CountsEveryEnemy()
        {
            _player.Records.Defeated[(int)Mobs.Slime] = 60;
            _player.Records.Defeated[(int)Mobs.Zombie] = 39;
            _player.Records.Defeated[(int)Mobs.Snail] = 50;
            Check();
            Assert.DoesNotContain("MonsterHunter", _unlocked);

            Defeat(Mobs.EvilSnowman);
            Check();
            Assert.Contains("MonsterHunter", _unlocked);
            Assert.Contains("Meltdown", _unlocked);
        }

        [Fact]
        public void Crafting_IsRemembered_OnceForEachItem()
        {
            var crafting = new CraftingManager();
            var torch = crafting.Recipes.First(recipe => recipe.OutputItemId == (int)Items.Torch);
            _player.AddItem(Global.ReferenceItems[(int)Items.Wood], 10);
            _player.AddItem(Stack("Gel").Item, 10);

            Assert.True(crafting.Craft(_player, torch));
            Assert.True(crafting.Craft(_player, torch));

            Assert.Equal((int)Items.Torch, Assert.Single(_player.Records.Crafted));
            Assert.Equal("1/25", Get("JackOfAllTrades").GetProgressText(_player));
        }

        [Fact]
        public void Potions_OnlyCountWhenDrunk()
        {
            var potion = Global.ReferenceItems.First(item => item.Potion?.Heals > 0).Potion;
            Assert.False(_player.Drink(potion, out _)); // at full health
            Check();
            Assert.Empty(_unlocked);

            _player.TakeDamage(50, Vector2.Zero);
            Assert.True(_player.Drink(potion, out _));
            Check();
            Assert.Equal(new[] { "BottomsUp" }, _unlocked);
        }

        [Fact]
        public void Prospector_NeedsEveryOre()
        {
            var ores = Global.ReferenceItems.Where(item => item.IsTile && Global.ReferenceTiles[item.TileId].IsOre).ToList();
            foreach (var ore in ores.Skip(1)) _player.AddItem(ore, 1);
            _player.Inventory[30] = new InventoryItem(ores[1], 1); // twice the same
            Check();
            Assert.Empty(_unlocked);

            _player.AddItem(ores[0], 1);
            Check();
            Assert.Equal(new[] { "Prospector" }, _unlocked);
        }

        [Fact]
        public void Biomes_AreRemembered()
        {
            var map = TestHelper.CreateTestMap(2, 2, 20);
            int row = Enumerable.Range(0, map.TilesHigh).First(y => map.GetLayer(y) == Layer.Surface);
            foreach (var tile in map.Chunks.SelectMany(chunk => chunk.Tiles).Where(tile => tile.Y > row + 5))
            {
                tile.TileId = (int)TileType.Sand;
                tile.IsOccupied = true;
            }
            _player.GridX = 30;
            _player.GridY = row + 2;

            new AchievementManager(map, _player).Update(AchievementManager.CheckInterval);
            Assert.Equal(Biome.Desert, Assert.Single(_player.Records.VisitedBiomes));

            _player.Records.VisitedBiomes.UnionWith(Enum.GetValues<Biome>());
            Check();
            Assert.Contains("Explorer", _unlocked);
        }

        [Fact]
        public void Level_AndDepth_Unlock()
        {
            _player.RestoreLevel(LevelRules.MaxLevel);
            _player.Layer = Layer.Underworld;
            Check();
            Assert.Equal(new[] { "RockBottom", "Veteran", "Legend" }, _unlocked);
        }

        [Fact]
        public void Records_AreSavedWithThePlayer()
        {
            Defeat(Mobs.Zombie);
            _player.Records.Crafted.Add((int)Items.Torch);
            _player.Records.VisitedBiomes.Add(Biome.Fungal);
            _player.Records.PotionsDrunk = 3;
            Check();

            SaveDataManager.SavePlayerData(_player);
            var loaded = SaveDataManager.LoadPlayerData().Records;

            Assert.Equal(1, loaded.Defeated[(int)Mobs.Zombie]);
            Assert.Equal((int)Items.Torch, Assert.Single(loaded.Crafted));
            Assert.Equal(Biome.Fungal, Assert.Single(loaded.VisitedBiomes));
            Assert.Equal(3, loaded.PotionsDrunk);
            Assert.Equal(_player.Records.Achievements, loaded.Achievements);
            Assert.Contains("FirstBlood", loaded.Achievements);
        }
    }
}
