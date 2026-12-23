using Microsoft.Xna.Framework.Input;
using TileMaster.Helper;
using Xunit;

namespace TileMaster.Test
{
    public class ActionBarKeysTests
    {
        [Theory]
        [InlineData(Keys.D1, 0)]
        [InlineData(Keys.D2, 1)]
        [InlineData(Keys.D9, 8)]
        [InlineData(Keys.D0, 9)]
        public void NumberKey_SelectsItsSlot(Keys key, int slot)
        {
            Assert.Equal(slot, InputHelper.GetPressedActionBarSlot(new KeyboardState(key), new KeyboardState()));
        }

        [Fact]
        public void HeldOrOtherKeys_SelectNothing()
        {
            Assert.Null(InputHelper.GetPressedActionBarSlot(new KeyboardState(Keys.D1), new KeyboardState(Keys.D1)));
            Assert.Null(InputHelper.GetPressedActionBarSlot(new KeyboardState(Keys.E), new KeyboardState()));
        }
    }
}
