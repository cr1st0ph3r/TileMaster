using System;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Misc;
using Xunit;

namespace TileMaster.Test
{
    public class SceneryFadeTests
    {
        private const int Steps = 30;

        private static float[] GetOpacities(SceneryFade fade) => Enum.GetValues<Biome>().Select(fade.GetOpacity).ToArray();

        private static void AssertShowsOnly(Biome biome, SceneryFade fade)
        {
            foreach (var other in Enum.GetValues<Biome>())
            {
                Assert.Equal(other == biome ? 1f : 0f, fade.GetOpacity(other));
            }
        }

        /// <summary>Checks that nothing pops in or out, and that the sky never shows through.</summary>
        private static void UpdateAndCheck(SceneryFade fade, Biome biome, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                var before = GetOpacities(fade);
                fade.Update(biome, SceneryFade.Duration / Steps);
                var after = GetOpacities(fade);

                Assert.Equal(1f, after.Max());
                for (int j = 0; j < after.Length; j++) Assert.InRange(Math.Abs(after[j] - before[j]), 0f, 0.1f);
            }
        }

        [Fact]
        public void BeforeTheFirstBiome_ShowsTheForest()
        {
            var fade = new SceneryFade();
            fade.Update(null, 1f);

            AssertShowsOnly(Biome.Forest, fade);
        }

        [Theory]
        [InlineData(Biome.Forest)]
        [InlineData(Biome.Desert)]
        [InlineData(Biome.TundraForest)]
        public void FirstBiome_ShowsItsLandscapeAtOnce(Biome biome)
        {
            var fade = new SceneryFade();
            fade.Update(null, 1f);
            fade.Update(biome, 0.01f);

            AssertShowsOnly(biome, fade);
        }

        [Theory]
        [InlineData(Biome.Forest, Biome.TundraForest)]
        [InlineData(Biome.TundraForest, Biome.Forest)]
        [InlineData(Biome.Forest, Biome.Desert)]
        [InlineData(Biome.Desert, Biome.Forest)]
        [InlineData(Biome.Desert, Biome.TundraForest)]
        public void Change_IsGradual_AndAlwaysHasAnOpaqueLandscape(Biome from, Biome to)
        {
            var fade = new SceneryFade();
            fade.Update(from, 0f);
            // Two more, for the rounding of each half
            UpdateAndCheck(fade, to, Steps + 2);

            AssertShowsOnly(to, fade);
        }

        [Theory]
        [InlineData(5)]
        [InlineData(20)]
        public void ChangeInTheMiddleOfAnother_IsAlsoGradual(int stepsBefore)
        {
            var fade = new SceneryFade();
            fade.Update(Biome.Forest, 0f);
            UpdateAndCheck(fade, Biome.TundraForest, stepsBefore);
            UpdateAndCheck(fade, Biome.Desert, stepsBefore);
            UpdateAndCheck(fade, Biome.Forest, Steps + 2);

            AssertShowsOnly(Biome.Forest, fade);
        }

        [Fact]
        public void UnknownBiome_KeepsTheLandscape()
        {
            var fade = new SceneryFade();
            fade.Update(Biome.Desert, 0f);
            fade.Update(null, 10f);

            AssertShowsOnly(Biome.Desert, fade);
        }
    }
}
