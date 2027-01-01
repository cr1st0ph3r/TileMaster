using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// <summary>The slimeling, the familiar, and the rules that keep companions from getting stuck. The ground is at row 60 and the player at column 96.</summary>
    public class CompanionTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;
        private const int Start = 96;
        private static readonly GameTime Step = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60f));

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;
        private readonly Map.Map _map = TestHelper.CreateTestMap(6, 4, GroundRow);
        private readonly TestPlayer _player = new TestPlayer { IsOnSolidBlock = true };
        private readonly CompanionManager _companions;
        private readonly MobManager _mobs;
        private readonly Item _bottle = Global.ReferenceItems[(int)Items.BottledSlime];

        public CompanionTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            Build(0, _map.TilesWide - 1, GroundRow, _map.TilesHigh - 1);
            PlacePlayer(Start, GroundRow);
            _companions = new CompanionManager(_map, _player, null, new Random(1));
            _mobs = new MobManager(_map, _player, null, new Random(1));
        }

        public void Dispose() => Global.ReferenceMobs = _previousMobs;

        // Without graphics there is no texture to tell that it has one
        private class TestPlayer : Player
        {
            protected override bool HasHitbox => true;
        }

        /// <param name="floor">The row the player stands on.</param>
        private void PlacePlayer(float column, int floor) => _player.SetPosition(new Vector2(column * Tile, floor * Tile - 42));

        private void Build(int left, int right, int top, int bottom, TileType type = TileType.Dirt)
        {
            for (int x = left; x <= right; x++)
                for (int y = top; y <= bottom; y++) _map.SetTile(_map.GetTileAt(x, y), (int)type);
        }

        private Companion Call(Items item = Items.BottledSlime)
        {
            Assert.True(_player.ToggleCompanion(Global.ReferenceItems[(int)item]));
            Run(1 / 60f);
            return Assert.Single(_companions.Companions);
        }

        private void Run(float seconds, Action each = null)
        {
            for (int i = 0; i < MathF.Round(seconds * 60); i++)
            {
                _companions.Update(Step, _mobs.Mobs);
                each?.Invoke();
            }
        }

        private static void Put(Companion companion, int column, int floor) => companion.Teleport(new Vector2(column * Tile, floor * Tile - companion.GetRectangle().Height));

        private float GetDistance(Companion companion) => Vector2.Distance(companion.GetRectangle().Center.ToVector2(), _player.GetRectangle().Center.ToVector2()) / Tile;

        private bool IsInBlock(Companion companion)
        {
            Rectangle bounds = companion.GetRectangle();
            for (int x = bounds.Left / Tile; x <= (bounds.Right - 1) / Tile; x++)
                for (int y = bounds.Top / Tile; y <= (bounds.Bottom - 1) / Tile; y++)
                    if (_map.GetTileAt(x, y)?.IsOccupied == true) return true;
            return false;
        }

        private void AssertIsBesidePlayer(Companion companion)
        {
            Assert.InRange(GetDistance(companion), 0, Companion.NearDistance);
            Assert.False(companion.IsReturning);
            Assert.False(IsInBlock(companion));
        }

        private Mob SpawnEnemy(Mobs kind, int column, int floor = GroundRow)
        {
            var reference = Global.ReferenceMobs[(int)kind];
            return _mobs.Spawn(reference, new Vector2(column * Tile, floor * Tile - reference.HitboxHeight));
        }

        [Fact]
        public void Player_StartsWithRoomForOne_AndAnotherReplacesIt()
        {
            Assert.Equal(1, _player.MaxCompanions);
            Assert.Empty(_player.Companions);

            var other = _bottle.Clone();
            Assert.True(_player.ToggleCompanion(_bottle));
            Assert.True(_player.ToggleCompanion(other));
            Assert.Equal(other, Assert.Single(_player.Companions));
            Assert.False(_player.ToggleCompanion(other));
            Assert.Empty(_player.Companions);
        }

        [Fact]
        public void ComesAndGoes_WithItsItem()
        {
            Call();
            _player.ToggleCompanion(_bottle);
            Run(1 / 60f);
            Assert.Empty(_companions.Companions);
        }

        [Fact]
        public void FollowsThePlayer_AndRestsBesideThem()
        {
            var companion = Call();
            Run(3, () => PlacePlayer(_player.GetPosition().X / Tile + Player.WalkSpeed / 60f / Tile, GroundRow));
            Assert.InRange(_player.GetPosition().X / Tile, Start + 40, Start + 42);
            Assert.InRange(GetDistance(companion), 0, Companion.MaxDistance);

            Run(4);
            AssertIsBesidePlayer(companion);
            Vector2 place = companion.GetPosition();
            Run(3);
            Assert.Equal(place, companion.GetPosition());
        }

        [Theory]
        [InlineData(24, false)]
        [InlineData(28, true)]
        public void Returns_AtOnce_OnlyWhenItIsFarAway(int tiles, bool returns)
        {
            var companion = Call();
            Put(companion, Start - tiles, GroundRow);
            Run(1 / 60f);
            Assert.Equal(returns, companion.IsReturning);
        }

        [Fact]
        public void FarAway_FliesThroughBlocks_UntilItSeesThePlayer()
        {
            Build(75, 85, 20, GroundRow - 1);
            var companion = Call();
            Put(companion, 60, GroundRow);

            bool wasInBlock = false;
            Run(3, () =>
            {
                wasInBlock |= IsInBlock(companion);
                if (IsInBlock(companion)) Assert.True(companion.IsReturning);
            });
            Assert.True(wasInBlock);
            AssertIsBesidePlayer(companion);
        }

        [Fact]
        public void BehindAWall_ReturnsAfterAWhile()
        {
            Build(90, 90, 20, GroundRow - 1);
            var companion = Call();
            Put(companion, 85, GroundRow);

            Run(Companion.MaxTimeApart - 0.5f, () => Assert.False(companion.IsReturning));
            Run(3);
            AssertIsBesidePlayer(companion);
            Assert.True(companion.GetPosition().X > 90 * Tile);
        }

        [Fact]
        public void InAPit_ReturnsAfterAWhile()
        {
            Build(99, 102, GroundRow, GroundRow + 15, TileType.Air);
            var companion = Call();
            Put(companion, 100, GroundRow + 16);

            Run(Companion.MaxTimeApart + 3);
            AssertIsBesidePlayer(companion);
        }

        [Fact]
        public void BelowALedge_ComesUp_AndStaysThere()
        {
            Build(Start - 4, Start + 4, GroundRow - 12, GroundRow - 12);
            var companion = Call();
            PlacePlayer(Start, GroundRow - 12);
            Put(companion, Start + 10, GroundRow); // from where it sees the player

            Run(Companion.MaxTimeApart + 3);
            Run(10, () => Assert.InRange(companion.GetRectangle().Bottom, 0, (GroundRow - 12) * Tile));
            AssertIsBesidePlayer(companion);
        }

        [Fact]
        public void WhileThePlayerHangsInTheAir_HoversInsteadOfFallingOverAndOver()
        {
            PlacePlayer(Start, GroundRow - 40);
            var companion = Call();
            Run(Companion.MaxTimeApart + 3);
            Run(20, () =>
            {
                Assert.True(companion.IsReturning);
                Assert.InRange(GetDistance(companion), 0, 2);
            });

            PlacePlayer(Start, GroundRow);
            Run(3);
            AssertIsBesidePlayer(companion);
        }

        [Fact]
        public void WhileThePlayerDives_StaysWithThem()
        {
            Build(Start - 8, Start + 8, GroundRow, GroundRow + 20, TileType.Air);
            for (int x = Start - 8; x <= Start + 8; x++)
                for (int y = GroundRow; y <= GroundRow + 20; y++) _map.GetTileAt(x, y).Water = WaterManager.Full;
            var companion = Call();
            PlacePlayer(Start, GroundRow + 20);
            Run(Companion.MaxTimeApart + 3);
            Run(10, () => Assert.InRange(GetDistance(companion), 0, 2));
        }

        [Fact]
        public void Buried_GetsOut()
        {
            var companion = Call();
            Put(companion, Start - 5, GroundRow);
            Build(Start - 7, Start - 3, GroundRow - 2, GroundRow - 1);
            Run(2);
            AssertIsBesidePlayer(companion);
        }

        [Fact]
        public void PlayerFarAway_LikeAfterARespawn_IsReachedInAFewSeconds()
        {
            var companion = Call();
            PlacePlayer(10, GroundRow);
            Run(3);
            AssertIsBesidePlayer(companion);
        }

        [Fact]
        public void AttacksEnemies_ForThreeToFiveDamage()
        {
            var companion = Call();
            var enemy = SpawnEnemy(Mobs.RedSlime, Start + 10);
            var rule = Global.ReferenceMobs[(int)Mobs.Slime];
            Assert.Equal(0, rule.Defense);
            var target = SpawnEnemy(Mobs.Slime, Start + 9);
            enemy.TakeDamage(1000, Vector2.Zero);

            var hits = new List<(int Damage, float Time)>();
            float time = 0;
            target.Damaged += (_, damage) => hits.Add((damage, time));
            Run(15, () => time += 1 / 60f);

            Assert.Equal(0, target.Health);
            Assert.True(target.WasAttacked); // so the player gets the experience
            Assert.All(hits.SkipLast(1), hit => Assert.InRange(hit.Damage, 3, 5));
            Assert.True(hits.Select(hit => hit.Damage).Distinct().Count() > 1);
            Assert.All(hits.Zip(hits.Skip(1)), pair => Assert.True(pair.Second.Time - pair.First.Time >= Companion.HitInterval - 0.02f));
            AssertIsBesidePlayer(companion);
        }

        [Fact]
        public void LeavesAlone_CrittersAndEnemiesOutOfRange()
        {
            var companion = Call();
            var critter = SpawnEnemy(Mobs.Grasshopper, Start);
            var far = SpawnEnemy(Mobs.Slime, Start + Companion.AttackRange + 2);
            Run(5, () => Assert.NotEqual(far, companion.Target));
            Assert.Equal(critter.MaxHealth, critter.Health);
            Assert.Equal(far.MaxHealth, far.Health);
        }

        [Fact]
        public void EnemyBehindAWall_DoesNotKeepItFromThePlayer()
        {
            Build(Start + 5, Start + 5, 20, GroundRow - 1);
            SpawnEnemy(Mobs.Slime, Start + 8);
            var companion = Call();
            Run(10, () => Assert.Null(companion.Target));
            AssertIsBesidePlayer(companion);
        }

        [Fact]
        public void JumpsAtEnemiesAboveIt()
        {
            Call();
            var bat = SpawnEnemy(Mobs.CaveBat, Start, GroundRow - 3);
            Run(10);
            Assert.True(bat.Health < bat.MaxHealth);
        }

        [Fact]
        public void Familiar_FliesAroundThePlayer_WithoutTouchingBlocks()
        {
            var familiar = Call(Items.FangWhistle);
            float highest = 0;
            Run(Companion.HangDelay - 0.5f);
            Run(20, () =>
            {
                Assert.False(familiar.IsReturning);
                Assert.False(familiar.IsRoosting); // there is no ceiling
                Assert.False(IsInBlock(familiar));
                highest = Math.Max(highest, GetDistance(familiar));
            });
            Assert.InRange(highest, 1, Companion.NearDistance);
        }

        [Fact]
        public void Familiar_KeepsUpWithThePlayer()
        {
            var familiar = Call(Items.FangWhistle);
            Run(4, () =>
            {
                PlacePlayer(_player.GetPosition().X / Tile + Player.WalkSpeed / 60f / Tile, GroundRow);
                Assert.False(familiar.IsReturning);
                Assert.InRange(GetDistance(familiar), 0, Companion.NearDistance + 2);
            });
        }

        [Fact]
        public void Familiar_HangsFromTheCeiling_WhileThePlayerStays()
        {
            Build(Start - 20, Start + 20, GroundRow - 8, GroundRow - 7);
            var familiar = Call(Items.FangWhistle);
            Run(Companion.HangDelay - 0.5f, () => Assert.False(familiar.IsRoosting));
            Run(6);
            Assert.True(familiar.IsRoosting);
            Assert.Equal((GroundRow - 6) * Tile, familiar.GetRectangle().Top);
            Vector2 place = familiar.GetPosition();
            Run(10);
            Assert.Equal(place, familiar.GetPosition());

            PlacePlayer(Start + Companion.StayDistance + 2, GroundRow);
            Run(0.5f);
            Assert.False(familiar.IsRoosting);
            Assert.NotEqual(place, familiar.GetPosition());
        }

        [Fact]
        public void Familiar_ThatHangs_WakesForAnEnemy()
        {
            Build(Start - 20, Start + 20, GroundRow - 8, GroundRow - 7);
            var familiar = Call(Items.FangWhistle);
            Run(Companion.HangDelay + 6);
            Assert.True(familiar.IsRoosting);
            var enemy = SpawnEnemy(Mobs.Slime, Start + 8);
            Run(8);
            Assert.Equal(0, enemy.Health);
        }

        [Fact]
        public void Familiar_ReturnsThroughWalls_AndStopsInTheAir()
        {
            Build(90, 90, 20, GroundRow - 1);
            var familiar = Call(Items.FangWhistle);
            Put(familiar, 70, GroundRow);
            Run(1 / 60f);
            Assert.True(familiar.IsReturning);
            Run(3);
            AssertIsBesidePlayer(familiar);

            // No ground is needed, unlike for those that hop
            PlacePlayer(Start, GroundRow - 35);
            Run(Companion.MaxTimeApart + 3);
            AssertIsBesidePlayer(familiar);
        }

        [Fact]
        public void Familiar_DoesMoreDamageThanTheSlimeling()
        {
            float Measure(Items item)
            {
                Call(item);
                var enemy = SpawnEnemy(Mobs.Slime, Start + 6);
                enemy.Movement = new Entity.MobMovement.Walk { CanJump = false };
                int damage = 0;
                void Count(Entity.Entity _, int amount) => damage += amount;
                enemy.Damaged += Count;
                float time = 0;
                while (enemy.Health > 0 && time < 30)
                {
                    Run(1 / 60f);
                    time += 1 / 60f;
                }
                _player.ToggleCompanion(Global.ReferenceItems[(int)item]);
                Run(1 / 60f);
                return damage / time;
            }
            float slimeling = Enumerable.Range(0, 20).Average(_ => Measure(Items.BottledSlime));
            float familiar = Enumerable.Range(0, 20).Average(_ => Measure(Items.FangWhistle));
            Assert.True(familiar > slimeling * 1.3f, $"{familiar} and {slimeling} per second");
        }

        [Fact]
        public void EveryBatLeavesAFang_AndTheWhistleCanNotBeSmelted()
        {
            var droppers = Global.ReferenceMobs.Where(mob => mob.Drops.Any(drop => drop.ItemId == (int)Items.BatFang && drop.Chance == 0.01)).Select(mob => mob.Name);
            Assert.Equal(new[] { "Cave Bat", "Fungal Bat", "Void Bat", "Lava Bat" }, droppers);

            var recipes = new CraftingManager().Recipes;
            Assert.Contains(recipes.Single(r => r.OutputItemId == (int)Items.FangWhistle).Ingredients, i => i.Accepts((int)Items.BatFang) && i.Quantity == 3);
            Assert.Null(SmeltingRules.For(Global.ReferenceItems[(int)Items.FangWhistle], recipes, Global.ReferenceItems));
        }

        [Fact]
        public void NothingHurtsIt()
        {
            var companion = Call();
            companion.TakeDamage(1000, Vector2.Zero);
            companion.AddEffect(StatusEffect.Burning, 10);
            Assert.Equal(companion.MaxHealth, companion.Health);
            Assert.Empty(companion.Effects);
        }

        [Fact]
        public void IsSaved_AndOldSavesHaveNone()
        {
            _player.ToggleCompanion(_bottle);
            SaveDataManager.SavePlayerData(_player);
            Assert.Equal(new[] { _bottle.Id }, SaveDataManager.LoadPlayerData().Companions);

            var loaded = new Player();
            loaded.RestoreCompanions(new[] { _bottle });
            Assert.Equal(_bottle, Assert.Single(loaded.Companions));
            loaded.RestoreCompanions(null);
            Assert.Empty(loaded.Companions);
        }

        [Fact]
        public void EveryItemWithACompanion_HasOneThatExists() => Assert.All(Global.ReferenceItems.Where(item => item.Companion != null),
            item => Assert.Equal(MobType.Companion, Global.ReferenceMobs.Single(mob => mob.Name == item.Companion).MobType));

        [Theory]
        [InlineData("\"Movement\": \"Hop\", \"AttackPower\": 3", "MaxAttackPower")]
        [InlineData("\"Movement\": \"Walk\", \"AttackPower\": 3, \"MaxAttackPower\": 5", "Hop")]
        public void MistakesInTheData_AreReported(string properties, string expected)
        {
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseMobs($"[{{ \"Name\": \"A\", \"MobType\": 2, {properties} }}]", Global.ReferenceItems));
            Assert.Contains(expected, error.Message);
        }
    }
}
