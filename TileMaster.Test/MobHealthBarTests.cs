using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Model;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class MobHealthBarTests
    {
        private static Mob CreateMob(int width = 30)
        {
            TestHelper.Initialize();
            var mob = new Mob();
            mob.Load(null, new Vector2(200, 100), new ReferenceMob { Name = "Test", Movement = "Walk", HitboxWidth = width, HitboxHeight = 40, Health = 10 });
            return mob;
        }

        [Fact]
        public void Bar_IsOnlySeen_WhileTheMobIsHurtAndAlive()
        {
            var mob = CreateMob();
            Assert.False(MobHealthBar.IsVisible(mob));

            mob.TakeDamage(1, Vector2.Zero);
            Assert.True(MobHealthBar.IsVisible(mob));

            mob.TakeDamage(100, Vector2.Zero);
            Assert.False(MobHealthBar.IsVisible(mob));
        }

        [Theory]
        [InlineData(10)]
        [InlineData(30)]
        [InlineData(100)]
        public void Bar_IsCenteredUnderTheMob(int width)
        {
            var mob = CreateMob(width);

            var bounds = MobHealthBar.GetBounds(mob);

            Assert.Equal(mob.GetRectangle().Center.X, bounds.Center.X);
            Assert.True(bounds.Top > mob.GetRectangle().Bottom);
        }

        [Fact]
        public void Color_GoesFromGreenToRed()
        {
            var healthy = MobHealthBar.GetColor(1f);
            var half = MobHealthBar.GetColor(0.5f);
            var low = MobHealthBar.GetColor(0f);

            Assert.True(healthy.G > 2 * healthy.R);
            Assert.True(half.R > 150 && half.G > 150);
            Assert.True(low.R > 2 * low.G);
        }

        [Fact]
        public void Fill_ShrinksWithTheHealth_ButIsNeverEmpty()
        {
            var bounds = new Rectangle(0, 0, 32, 6);

            Assert.Equal(30, MobHealthBar.GetFill(bounds, 1f).Width);
            Assert.Equal(15, MobHealthBar.GetFill(bounds, 0.5f).Width);
            Assert.Equal(1, MobHealthBar.GetFill(bounds, 0.001f).Width);
        }
    }
}
