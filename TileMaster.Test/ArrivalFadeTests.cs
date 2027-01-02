using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>After a teleport the screen stays black until the new place is lit, and then clears.</summary>
    public class ArrivalFadeTests
    {
        private readonly ArrivalFade _fade = new ArrivalFade();

        [Fact]
        public void StaysBlack_UntilTheLightIsReady_ThenFades()
        {
            Assert.Equal(0f, _fade.Opacity);
            _fade.Start();
            _fade.Update(ArrivalFade.MaxWait / 2);
            Assert.Equal(1f, _fade.Opacity);

            _fade.Reveal();
            _fade.Update(ArrivalFade.FadeSeconds / 2);
            Assert.Equal(0.5f, _fade.Opacity, 3);
            _fade.Update(ArrivalFade.FadeSeconds);
            Assert.Equal(0f, _fade.Opacity);
        }

        [Fact]
        public void NeverStaysBlack_WithoutLight()
        {
            _fade.Start();
            for (float time = 0f; time < ArrivalFade.MaxWait + ArrivalFade.FadeSeconds + 0.1f; time += 0.05f) _fade.Update(0.05f);
            Assert.Equal(0f, _fade.Opacity);
        }
    }
}
