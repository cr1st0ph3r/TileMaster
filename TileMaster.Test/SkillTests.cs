using Microsoft.Xna.Framework;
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
    /// <summary>Uses the save file, so it must not run at the same time as other tests that do.</summary>
    public class SkillTests
    {
        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private void Learn(Skill skill, int points)
        {
            for (int i = 0; i < points; i++) Assert.True(_player.Learn(skill), $"{skill} {i + 1}");
        }

        private static Mob CreateMob()
        {
            var mob = new Mob();
            mob.Load(null, new Vector2(280, 200), new ReferenceMob { Name = "Test", Movement = "Walk", HitboxWidth = 16, HitboxHeight = 16, Health = 500 });
            return mob;
        }

        [Fact]
        public void EachLevel_GivesAPoint_ButTheyWaitForLevel3()
        {
            Assert.Equal((0, false), (_player.SkillPoints, _player.HasSkillTrees));
            _player.AddExperience(100);
            Assert.Equal((2, 1, false), (_player.Level, _player.SkillPoints, _player.HasSkillTrees));
            Assert.False(_player.Learn(Skill.SharpEdge));

            _player.AddExperience(200);
            Assert.Equal((3, 2, true), (_player.Level, _player.SkillPoints, _player.HasSkillTrees));
            Learn(Skill.SharpEdge, 1);
            Learn(Skill.ArcanePower, 1);
            Assert.Equal(0, _player.SkillPoints);
            Assert.False(_player.Learn(Skill.SteadyAim));
        }

        [Fact]
        public void Skills_NeedPointsInTheirOwnTree_AndHaveAMaximum()
        {
            _player.RestoreLevel(LevelRules.MaxLevel);
            Learn(Skill.SteadyAim, 5);
            Assert.False(_player.Learn(Skill.SteadyAim));
            Assert.Equal("Mastered", SkillWindow.GetHint(_player, Skill.SteadyAim));

            Assert.False(_player.Learn(Skill.Meditation));
            Assert.Equal("Needs 3 points in Magic", SkillWindow.GetHint(_player, Skill.Meditation));
            Learn(Skill.ArcanePower, 3);
            Assert.Null(SkillWindow.GetHint(_player, Skill.Meditation));
            Learn(Skill.Meditation, 1);
            Assert.Equal((0, 5, 4), (_player.GetSpentPoints(SkillTree.Melee), _player.GetSpentPoints(SkillTree.Ranged), _player.GetSpentPoints(SkillTree.Magic)));
        }

        [Fact]
        public void EverySkill_CanBeMastered_ButNotAllByOnePlayer()
        {
            foreach (var tree in Enum.GetValues<SkillTree>())
            {
                _player.RestoreLevel(1);
                _player.RestoreLevel(LevelRules.MaxLevel);
                if (PracticeRules.IsSecondary(tree)) _player.RestorePractice(tree, PracticeRules.MaxLevel);
                foreach (var skill in SkillRules.GetTree(tree)) Learn(skill, SkillRules.For(skill).MaxPoints);
                // The points of a secondary skill are just enough for its tree
                if (PracticeRules.IsSecondary(tree)) Assert.Equal(0, _player.GetSkillPoints(tree));
                Assert.NotEmpty(SkillWindow.DescribeTree(_player, tree));
            }
            var all = Enum.GetValues<Skill>();
            Assert.All(all, skill => Assert.NotEmpty(SkillWindow.Describe(SkillRules.For(skill))));
            Assert.All(all, skill => Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, Global.UIIconsLocation, SkillRules.For(skill).Icon + ".png"))));
            Assert.True(all.Where(skill => !PracticeRules.IsSecondary(SkillRules.For(skill).Tree)).Sum(skill => SkillRules.For(skill).MaxPoints) > SkillRules.GetPoints(LevelRules.MaxLevel));
        }

        [Theory]
        [InlineData(Skill.SharpEdge, CombatStyle.Melee)]
        [InlineData(Skill.SteadyAim, CombatStyle.Ranged)]
        [InlineData(Skill.ArcanePower, CombatStyle.Magic)]
        public void Damage_GrowsOnlyForItsOwnStyle(Skill skill, CombatStyle style)
        {
            _player.RestoreLevel(10);
            Learn(skill, 4);
            var mob = CreateMob();
            Assert.All(Enum.GetValues<CombatStyle>(), other =>
                Assert.Equal(other == style ? 14 : 10, _player.GetAttackBonuses(new Item()).GetDamage(10, other, mob)));
        }

        [Theory]
        [InlineData(Items.ArcaneTome, Skill.ArcanePower, Skill.Meditation, Skill.SpellMastery)]
        [InlineData(Items.WoodenBow, Skill.SteadyAim, Skill.Thrift, Skill.Deadeye)]
        public void Skills_CountForWhatWasShot(Items weapon, Skill first, Skill second, Skill third)
        {
            _player.SetPosition(new Vector2(200, 200));
            _player.RestoreLevel(10);
            Learn(first, 5);
            Learn(second, 1);
            Learn(third, 1);
            var mob = CreateMob();
            var projectiles = new ProjectileManager(_map, _player, new[] { mob });
            var arrow = Get(Items.WoodenArrow);
            var item = Get(weapon);
            if (item.ManaCost > 0) projectiles.Cast(item, mob.GetRectangle().Center.ToVector2());
            else projectiles.Shoot(item, arrow, mob.GetRectangle().Center.ToVector2());
            for (int i = 0; i < 60; i++) projectiles.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0)));

            int weaponDamage = item.WeaponDamage + (item.ManaCost > 0 ? 0 : arrow.WeaponDamage);
            Assert.Equal((int)Math.Round((weaponDamage + 5) * 1.1, MidpointRounding.AwayFromZero), mob.MaxHealth - mob.Health);
        }

        [Fact]
        public void ThickSkin_AddsDefense()
        {
            _player.RestoreLevel(10);
            Learn(Skill.SharpEdge, 3);
            Learn(Skill.ThickSkin, 2);
            Assert.Equal(2, _player.Defense);
            Assert.Equal(new[] { "2 defense", "+3 melee damage" }, PlayerStats.For(_player).Skip(1));
        }

        [Fact]
        public void Meditation_GivesMoreMana()
        {
            _player.RestoreLevel(10);
            Learn(Skill.ArcanePower, 3);
            Learn(Skill.Meditation, 2);
            Assert.Equal(Player.BaseMana + 40, _player.MaxMana);
        }

        [Fact]
        public void FishingSkills_HaveTheirOwnPoints_FromPractice()
        {
            Assert.False(_player.CanOpenSkills);
            _player.Practise(SkillTree.Fishing, 39);
            Assert.Equal((1, 0), (_player.GetPracticeLevel(SkillTree.Fishing), SkillWindow.GetPointsToSpend(_player)));
            Assert.Equal("Level 1 (39 / 40)", SkillWindow.DescribePractice(_player, SkillTree.Fishing));
            Assert.Null(SkillWindow.DescribePointsToSpend(_player, SkillTree.Fishing));

            // Also before the main skills are open
            _player.Practise(SkillTree.Fishing, 1);
            Assert.Equal((true, false, 1), (_player.CanOpenSkills, _player.HasSkillTrees, SkillWindow.GetPointsToSpend(_player)));
            Assert.Equal("1 skill point to spend", SkillWindow.DescribePointsToSpend(_player, SkillTree.Fishing));
            Assert.Equal("Needs level 3", SkillWindow.GetHint(_player, Skill.SharpEdge));
            Learn(Skill.TemptingLure, 1);
            Assert.False(_player.CanLearn(Skill.TemptingLure));

            // Neither takes points from the other
            _player.RestoreLevel(6);
            Assert.Equal(5, _player.SkillPoints);
            Learn(Skill.SharpEdge, 5);
            Assert.False(_player.CanLearn(Skill.TemptingLure));
            _player.RestoreLevel(1);
            Assert.Equal(new[] { Skill.TemptingLure }, _player.Skills.Keys);
        }

        [Fact]
        public void FishingSkills_NeedPointsInFishing_AndAddUp()
        {
            _player.RestorePractice(SkillTree.Fishing, PracticeRules.MaxLevel);
            Assert.Equal("Needs 3 points in Fishing", SkillWindow.GetHint(_player, Skill.LightNibble));
            Learn(Skill.TemptingLure, 5);
            Learn(Skill.LightNibble, 3);
            Learn(Skill.DoubleCatch, 3);

            var bonuses = _player.ActiveBonuses;
            Assert.Equal((11, 25), (_player.GetSpentPoints(SkillTree.Fishing), bonuses.FishingPower));
            Assert.Equal(0.45f, bonuses.BaitSaving, 0.001f);
            Assert.Equal(0.3f, bonuses.DoubleCatchChance, 0.001f);
        }

        [Fact]
        public void Thrift_SavesSomeOfTheAmmunition()
        {
            const int Shots = 1000;
            _player.RestoreLevel(10);
            Learn(Skill.SteadyAim, 3);
            Learn(Skill.Thrift, 3);
            var mobs = new List<Mob>();
            var actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs), new BombManager(_map, _player, mobs), new Random(1));
            _player.ActionBar[0] = new InventoryItem(Get(Items.WoodenBow), 1);
            _player.ActionBar[1] = new InventoryItem(Get(Items.WoodenArrow), Shots);
            for (int i = 0; i < Shots; i++)
            {
                _player.UseCooldown = 0;
                actions.UseItem(new MapCursor(_map, new Vector2(500, 200)), 0, false, true);
            }
            Assert.InRange(_player.ActionBar[1].Quantity / (double)Shots, 0.25, 0.35);
        }

        [Fact]
        public void Skills_AreSaved()
        {
            _player.RestoreLevel(8);
            Learn(Skill.ArcanePower, 3);
            Learn(Skill.Meditation, 1);
            _player.Practise(SkillTree.Fishing, 130);
            Learn(Skill.TemptingLure, 2);
            SaveDataManager.SavePlayerData(_player);
            var data = SaveDataManager.LoadPlayerData();

            var loaded = new Player();
            loaded.RestoreLevel(data.Level!.Value, data.Experience);
            loaded.RestoreSkills(data.Skills, data.Practice);
            Assert.Equal((3, 130), (loaded.GetPracticeLevel(SkillTree.Fishing), loaded.Practice[SkillTree.Fishing]));

            // One that has fishing skills but no practice only loses those
            var old = new Player();
            old.RestoreLevel(data.Level!.Value, data.Experience);
            old.RestoreSkills(data.Skills);
            Assert.Equal((0, 4), (old.GetSpentPoints(SkillTree.Fishing), old.GetSpentPoints(SkillTree.Magic)));
            Assert.Equal(_player.Skills, loaded.Skills);
            Assert.Equal((3, 120, 120), (loaded.SkillPoints, loaded.MaxMana, loaded.Mana));
        }

        [Fact]
        public void SavesWithoutSkills_HaveAllTheirPointsLeft()
        {
            _player.RestoreLevel(8);
            _player.RestoreSkills(null);
            Assert.Equal(7, _player.SkillPoints);
        }

        [Fact]
        public void LevelTooLowForTheSkills_GivesThePointsBack()
        {
            _player.RestoreLevel(8);
            Learn(Skill.SharpEdge, 5);
            _player.RestoreLevel(6);
            Assert.Equal((5, 0), (_player.GetSpentPoints(SkillTree.Melee), _player.SkillPoints));
            _player.RestoreLevel(4);
            Assert.Empty(_player.Skills);
            Assert.Equal(3, _player.SkillPoints);
        }
    }
}
