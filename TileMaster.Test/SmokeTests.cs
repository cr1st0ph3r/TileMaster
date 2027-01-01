using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class SmokeTests
    {
        private static readonly Rectangle Everywhere = new Rectangle(-100000, -100000, 200000, 200000);
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, FixedStepClock.Step);

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly SmokeManager _smoke = new SmokeManager(new Random(1));

        private static ReferenceMob CreateReference() =>
            new ReferenceMob { Name = "Test", Movement = "Walk", HitboxWidth = 16, HitboxHeight = 16, Health = 5 };

        private MobManager CreateManager(List<Mob> defeated)
        {
            var mobs = new MobManager(_map, new Player(), null, new Random(1));
            mobs.Defeated += defeated.Add;
            return mobs;
        }

        [Fact]
        public void DefeatedMob_IsToldOnce()
        {
            var defeated = new List<Mob>();
            var mobs = CreateManager(defeated);
            var mob = mobs.Spawn(CreateReference(), new Vector2(100, 100));
            mobs.Update(Frame, Everywhere, Everywhere);
            Assert.Empty(defeated);

            mob.TakeDamage(1000, Vector2.Zero);
            mobs.Update(Frame, Everywhere, Everywhere);
            mobs.Update(Frame, Everywhere, Everywhere);
            Assert.Same(mob, Assert.Single(defeated));
        }

        [Fact]
        public void MobsThatDespawnOrAreCleared_AreNotDefeated()
        {
            var defeated = new List<Mob>();
            var mobs = CreateManager(defeated);
            var far = mobs.Spawn(CreateReference(), new Vector2(100, 100));
            var farAway = new Rectangle(50000, 50000, 100, 100);
            mobs.Update(Frame, farAway, farAway);
            Assert.DoesNotContain(far, mobs.Mobs);

            mobs.Spawn(CreateReference(), new Vector2(100, 100));
            mobs.Clear();
            mobs.Update(Frame, Everywhere, Everywhere);
            Assert.Empty(defeated);
        }

        [Fact]
        public void Smoke_StartsWhereTheMobWas()
        {
            var area = new Rectangle(100, 200, 20, 40);
            _smoke.Add(area);

            Assert.NotEmpty(_smoke.Puffs);
            Assert.All(_smoke.Puffs, puff =>
            {
                Assert.InRange(puff.Position.X, area.Left, area.Right);
                Assert.InRange(puff.Position.Y, area.Top, area.Bottom);
            });
        }

        [Fact]
        public void LargerMobs_LeaveMoreAndBiggerPuffs()
        {
            var large = new SmokeManager(new Random(1));
            _smoke.Add(new Rectangle(0, 0, 10, 10));
            large.Add(new Rectangle(0, 0, 60, 50));

            Assert.True(large.Puffs.Count > _smoke.Puffs.Count);
            Assert.True(large.Puffs.Max(p => p.Size) > _smoke.Puffs.Max(p => p.Size));
        }

        [Fact]
        public void Smoke_RisesGrowsFadesAndDisappears()
        {
            _smoke.Add(new Rectangle(100, 200, 20, 40));
            var before = _smoke.Puffs.ToList();
            for (int i = 0; i < 12; i++) _smoke.Update(Frame);

            Assert.Equal(before.Count, _smoke.Puffs.Count);
            Assert.True(_smoke.Puffs.Average(p => p.Position.Y) < before.Average(p => p.Position.Y));
            for (int i = 0; i < before.Count; i++)
            {
                Assert.True(_smoke.Puffs[i].Size > before[i].Size);
                Assert.True(_smoke.Puffs[i].Opacity < before[i].Opacity);
            }

            for (float time = 0; time < SmokeManager.MaxLifetime; time += 1 / 60f) _smoke.Update(Frame);
            Assert.Empty(_smoke.Puffs);
        }
    }
}
