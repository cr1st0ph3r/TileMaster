using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.UI;
using Xunit;

namespace TileMaster.Test
{
    public class BookTests
    {
        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly PlayerActions _actions;
        private readonly List<Item> _opened = new();

        public BookTests()
        {
            var mobs = new MobManager(_map, _player, null, new Random(1));
            _actions = new PlayerActions(_map, _player, new ProjectileManager(_map, _player, mobs.Mobs), new BombManager(_map, _player, mobs.Mobs));
            _actions.BookOpened += _opened.Add;
        }

        private static Item Book => Global.ReferenceItems[(int)Items.BasicSurvivalBook];

        /// <summary>As if all letters were as wide.</summary>
        private static Func<string, bool> Letters(int count) => line => line.Length <= count;

        private void Use(bool isClick, bool onBackground = false) =>
            _actions.UseItem(new MapCursor(_map, new Vector2(900, 900)), 0, onBackground, isClick);

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Book_OpensOncePerClick_AndIsNeitherPlacedNorUsedUp(bool onBackground)
        {
            _player.ActionBar[0] = new InventoryItem(Book, 1);
            Use(isClick: true, onBackground);
            Use(isClick: false, onBackground);

            Assert.Same(Book, Assert.Single(_opened));
            Assert.Equal(1, _player.ActionBar[0].Quantity);
            Assert.DoesNotContain(_map.Chunks.SelectMany(chunk => chunk.Tiles), tile => tile.PlacedItem != null || tile.IsOccupied);
        }

        [Fact]
        public void BookInASlot_OpensWhereItIs_UnlessAnotherItemIsBeingMoved()
        {
            _player.Inventory[3] = new InventoryItem(Book, 1);
            _actions.UseFromSlot(_player.Inventory, 3);
            Assert.Same(Book, Assert.Single(_opened));
            Assert.Equal(1, _player.Inventory[3].Quantity);
            Assert.Null(_player.CursorItem);

            _player.CursorItem = new InventoryItem(Global.ReferenceItems[(int)Items.Gel], 1);
            _actions.UseFromSlot(_player.Inventory, 3);
            _actions.UseFromSlot(_player.Inventory, 4); // empty
            Assert.Single(_opened);
        }

        [Fact]
        public void OtherItems_OpenNoBook()
        {
            _player.ActionBar[0] = new InventoryItem(Global.ReferenceItems[(int)Items.Gel], 1);
            Use(isClick: true);
            Assert.Empty(_opened);
        }

        [Fact]
        public void SurvivalBook_ExplainsTheBasics_AndHasItsIcon()
        {
            string text = string.Join("\n", Book.Book);
            Assert.All(new[] { "TREE", "HAMMER", "CRAFTING TABLE", "PICKAXE" }, topic => Assert.Contains(topic, text));
            // The font has no others
            Assert.All(text.Where(c => c != '\n'), c => Assert.InRange(c, ' ', '~'));
            Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, Global.UIIconsLocation, Book.UIIcon + ".png")));
        }

        [Theory]
        [InlineData("[]")]
        [InlineData("""["", " "]""")]
        public void BookWithoutText_IsReported(string text)
        {
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems($$"""[{ "Name": "Empty", "Book": {{text}} }]"""));
            Assert.Contains("Empty", error.Message);
        }

        [Fact]
        public void ShortText_IsASinglePage()
        {
            Assert.Equal(new[] { "one two\nthree\n\nfour" }, BookPages.Divide(new[] { "one two three", "four" }, 4, Letters(7)));
            Assert.Equal(new[] { "" }, BookPages.Divide(Array.Empty<string>(), 4, Letters(7)));
        }

        [Fact]
        public void ParagraphThatDoesNotFit_StartsOnTheNextPage()
        {
            Assert.Equal(new[] { "a\nb", "c\nd" }, BookPages.Divide(new[] { "a\nb", "c\nd" }, 4, Letters(7)));
        }

        [Fact]
        public void ParagraphLongerThanAPage_IsDivided()
        {
            Assert.Equal(new[] { "x", "a\nb", "c" }, BookPages.Divide(new[] { "x", "a\nb\r\nc" }, 2, Letters(7)));
        }

        [Fact]
        public void WordWiderThanThePage_IsCut()
        {
            Assert.Equal(new[] { "a\nabc\ndef\ng h" }, BookPages.Divide(new[] { "a abcdefg h" }, 9, Letters(3)));
            // Even if not a single letter fits
            Assert.Equal(new[] { "a\nb" }, BookPages.Divide(new[] { "ab" }, 9, Letters(0)));
        }

        [Theory]
        [InlineData(5, 30)]
        [InlineData(14, 45)]
        public void Pages_LoseNoText_AndNeverHaveTooManyLines(int lines, int width)
        {
            static string[] Words(IEnumerable<string> texts) => texts.SelectMany(text => text.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries)).ToArray();

            var pages = BookPages.Divide(Book.Book, lines, Letters(width));
            Assert.True(pages.Count > 1);
            Assert.Equal(Words(Book.Book), Words(pages));
            Assert.All(pages, page => Assert.InRange(page.Split('\n').Length, 1, lines));
            Assert.All(pages.SelectMany(page => page.Split('\n')), line => Assert.True(line.Length <= width));
        }
    }
}
