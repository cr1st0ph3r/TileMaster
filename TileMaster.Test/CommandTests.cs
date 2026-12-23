using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using Xunit;

namespace TileMaster.Test
{
    public class CommandTests
    {
        public CommandTests()
        {
            TestHelper.Initialize();
        }

        [Theory]
        [InlineData("torch", Items.Torch)]
        [InlineData("lantern", Items.Lantern)]
        [InlineData("stone", Items.Stone)]
        [InlineData("stone brick", Items.StoneBrick)]
        [InlineData("StoneBrick", Items.StoneBrick)]
        [InlineData("16", Items.Lantern)]
        public void FindItem_TakesNamesAndIds(string text, Items expected)
        {
            Assert.Same(Global.ReferenceItems[(int)expected], CommandHelper.FindItem(text, Global.ReferenceItems));
        }

        [Theory]
        [InlineData("lantren")]
        [InlineData("999")]
        [InlineData("")]
        public void FindItem_FindsNothingForUnknownItems(string text)
        {
            Assert.Null(CommandHelper.FindItem(text, Global.ReferenceItems));
        }

        [Theory]
        [InlineData("cur", 3, 4)]
        [InlineData("cursor", 3, 4)]
        [InlineData("c", 3, 4)]
        [InlineData("(10,25)", 10, 25)]
        public void Coordinates_AreReadOrTakenFromTheCursor(string text, int x, int y)
        {
            Assert.True(CommandHelper.TryParseCoordinates(text, new Point(3, 4), out var coordinates));
            Assert.Equal(new Point(x, y), coordinates);
        }

        [Theory]
        [InlineData("brick")]
        [InlineData("(10,)")]
        [InlineData("(99999999999,1)")]
        public void Coordinates_ThatMakeNoSense_AreRejected(string text)
        {
            Assert.False(CommandHelper.TryParseCoordinates(text, new Point(3, 4), out _));
        }
    }
}
