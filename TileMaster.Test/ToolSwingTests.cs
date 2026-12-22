using TileMaster.Entity;
using TileMaster.Entity.Enums;
using Xunit;

namespace TileMaster.Test
{
    public class ToolSwingTests
    {
        private const float Dt = 1f / 60f;

        private static Item Tool(int useTime = 100, int swingTime = 250) => new Item { UseTime = useTime, SwingTime = swingTime };

        private static void Run(ToolSwing swing, float seconds)
        {
            for (float t = 0; t < seconds; t += Dt) swing.Update(Dt);
        }

        [Fact]
        public void Swing_GoesFromUpToDown_ThenStops()
        {
            var swing = new ToolSwing();
            swing.Use(Tool(), false);

            Assert.True(MathF.Sin(swing.Angle) < -0.8f, "Should start raised");
            float previous = swing.Angle;
            while (swing.Progress < 1f)
            {
                swing.Update(Dt);
                Assert.True(swing.Angle > previous);
                previous = swing.Angle;
            }
            Assert.True(MathF.Sin(swing.Angle) > 0.6f, "Should end pointing down");

            swing.Update(Dt);
            Assert.False(swing.IsActive);
        }

        [Fact]
        public void ItemWithoutSwingTime_IsNotSwung()
        {
            var swing = new ToolSwing();
            swing.Use(Tool(swingTime: 0), false);
            Assert.False(swing.IsActive);
        }

        /// <summary>The pickaxe mines several times per swing: that must not restart the swing, nor leave gaps between swings.</summary>
        [Fact]
        public void HoldingTheButton_KeepsSwinging()
        {
            var swing = new ToolSwing();
            var tool = Tool();
            float cooldown = 0f;
            int swings = 0;
            float previous = 1f;
            for (int i = 0; i < 300; i++)
            {
                if (cooldown <= 0f)
                {
                    swing.Use(tool, false);
                    cooldown = tool.UseTime / 1000f;
                }
                swing.Update(Dt);
                cooldown -= Dt;

                Assert.True(swing.IsActive, $"Gap at frame {i}");
                if (swing.Progress < previous) swings++;
                previous = swing.Progress;
            }
            Assert.InRange(swings, 15, 20); // 5 seconds
        }

        [Fact]
        public void ShortClick_SwingsOnce()
        {
            var swing = new ToolSwing();
            swing.Use(Tool(), false);
            Run(swing, 0.1f);
            swing.Use(Tool(), false); // still pressed after the first cooldown
            Run(swing, 0.2f);
            Assert.False(swing.IsActive);
        }

        [Fact]
        public void TurningAround_WaitsForTheNextSwing()
        {
            var swing = new ToolSwing();
            swing.Use(Tool(), false);
            Run(swing, 0.2f);
            swing.Use(Tool(), true);
            Assert.False(swing.FacingLeft);
            Run(swing, 0.1f);
            Assert.True(swing.IsActive);
            Assert.True(swing.FacingLeft);
        }

        [Fact]
        public void Pickaxe_HasSwing()
        {
            TestHelper.Initialize();
            Assert.True(Global.ReferenceItems[(int)Items.Pickaxe].SwingTime > 0);
        }
    }
}
