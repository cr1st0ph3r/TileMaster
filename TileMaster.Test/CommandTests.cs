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
        [InlineData("bronze ingot", "bronze ingot", null, false)]
        [InlineData("bronze ingot 20", "bronze ingot", 20, false)]
        [InlineData("stone brick cur", "stone brick", null, true)]
        [InlineData("stone 5 cur", "stone", 5, true)]
        [InlineData("stone (3,4) 5", "stone", 5, true)]
        [InlineData("16", "16", null, false)]
        [InlineData("16 5", "16", 5, false)]
        public void AddArguments_HaveAnOptionalAmountAndPosition(string text, string expectedName, int? expectedAmount, bool hasPosition)
        {
            Assert.True(CommandHelper.TryParseAddArguments(text.Split(' '), new Point(3, 4), out var name, out var amount, out var position));
            Assert.Equal((expectedName, expectedAmount), (name, amount));
            Assert.Equal(hasPosition ? new Point(3, 4) : null, position);
        }

        [Theory]
        [InlineData("")]
        [InlineData("stone 0")]
        [InlineData("stone -5")]
        public void AddArguments_NeedANameAndAPositiveAmount(string text)
        {
            Assert.False(CommandHelper.TryParseAddArguments(text.Split(' '), new Point(3, 4), out _, out _, out _));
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
