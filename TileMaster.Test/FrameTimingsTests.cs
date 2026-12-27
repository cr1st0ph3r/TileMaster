using TileMaster.Helper;
using Xunit;

namespace TileMaster.Test
{
    public class FrameTimingsTests
    {
        [Fact]
        public void SlowestFrame_IsKeptForAFewSeconds_ThenForgotten()
        {
            var timings = new FrameTimings();
            // Several times in the same frame, like the steps of the game
            timings.Add(TimedPart.Plants, 4);
            timings.Add(TimedPart.Plants, 5);
            timings.EndFrame(30);

            void Run(double seconds)
            {
                for (int i = 0; i < seconds * 100; i++)
                {
                    timings.Add(TimedPart.Plants, 1);
                    timings.EndFrame(10);
                }
            }

            Run(FrameTimings.Seconds - 1.5);
            Assert.Equal(9, timings.GetSlowest(TimedPart.Plants));
            Assert.Equal(30, timings.GetSlowest(TimedPart.Frame));

            Run(2);
            Assert.Equal(1, timings.GetSlowest(TimedPart.Plants));
            Assert.Equal(10, timings.GetSlowest(TimedPart.Frame));
        }
    }
}
