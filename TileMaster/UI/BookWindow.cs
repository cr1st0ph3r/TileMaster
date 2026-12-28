using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using TileMaster.Entity;

namespace TileMaster.UI
{
    /// <summary>Shows the text of a book. If it doesn't fit, it is divided into pages with buttons to go through them.</summary>
    public class BookWindow : Window
    {
        private const int TextWidth = 350;
        /// <summary>Everything in the window but the text: its title, the margins and the buttons.</summary>
        private const int HeightAroundText = 105;

        private readonly Label _text = new Label { Width = TextWidth };
        private readonly Label _pageNumber = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        private readonly Button _previous = CreateButton("< Previous", HorizontalAlignment.Left);
        private readonly Button _next = CreateButton("Next >", HorizontalAlignment.Right);
        private readonly Panel _controls = new Panel { HorizontalAlignment = HorizontalAlignment.Stretch };
        private Item _book;
        private List<string> _pages = new List<string>();
        private int _page;

        public BookWindow()
        {
            Visible = false;
            Width = WindowLayout.CraftingWidth;
            Closed += (sender, args) =>
            {
                Visible = false;
                _book = null;
            };

            _previous.Click += (sender, args) => ShowPage(_page - 1);
            _next.Click += (sender, args) => ShowPage(_page + 1);
            _controls.Widgets.Add(_previous);
            _controls.Widgets.Add(_pageNumber);
            _controls.Widgets.Add(_next);

            var content = new VerticalStackPanel
            {
                Spacing = 10,
                Padding = new Thickness(15, 10),
                Background = new SolidBrush(CommonComponents.PanelColor)
            };
            content.Widgets.Add(_text);
            content.Widgets.Add(_controls);
            Content = content;
        }

        public bool IsShowing(Item book) => Visible && _book == book;

        /// <summary>Fills the window with the book, from its first page.</summary>
        /// <param name="maxHeight">The height the window can have.</param>
        public void Build(Item book, int maxHeight)
        {
            _book = book;
            Title = book.Name;

            var font = _text.Font;
            int linesPerPage = Math.Max(1, (maxHeight - HeightAroundText) / font.LineHeight);
            _pages = BookPages.Divide(book.Book, linesPerPage, line => font.MeasureString(line).X <= TextWidth);

            // The same for all pages, so that the buttons stay under the cursor
            _text.Height = _pages.Count > 1 ? linesPerPage * font.LineHeight : null;
            _controls.Visible = _pages.Count > 1;
            ShowPage(0);
        }

        private void ShowPage(int page)
        {
            _page = Math.Clamp(page, 0, _pages.Count - 1);
            // Labels take a slash as the start of a command, and two as a slash
            _text.Text = _pages[_page].Replace("/", "//");
            _pageNumber.Text = $"Page {_page + 1} of {_pages.Count}";
            SetEnabled(_previous, _page > 0);
            SetEnabled(_next, _page < _pages.Count - 1);
        }

        private static void SetEnabled(Button button, bool isEnabled)
        {
            button.Enabled = isEnabled;
            ((Label)button.Content).TextColor = isEnabled ? Color.White : Color.Gray;
        }

        private static Button CreateButton(string text, HorizontalAlignment alignment)
        {
            var button = CommonComponents.CreateMenuButton(text);
            button.Padding = new Thickness(10, 6);
            button.HorizontalAlignment = alignment;
            return button;
        }
    }
}
