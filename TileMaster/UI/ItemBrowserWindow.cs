using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>
    /// A list of every item of the game, also those the player never had, to look up what they do and where they come from. Meant for debugging.
    /// It can be searched, and only show one kind of item.
    /// </summary>
    public class ItemBrowserWindow : Window
    {
        private const int Gap = 10;
        private const int ListWidth = 400;
        private const int DetailsWidth = WindowLayout.ItemBrowserWidth - ListWidth - 3 * Gap - 10;
        /// <summary>What the content is lower than the window, for the title bar and the margins.</summary>
        private const int HeightAroundContent = 56;
        private const int ContentHeight = WindowLayout.ItemBrowserHeight - HeightAroundContent;
        private const int FilterHeight = 26;
        private const int RowHeight = 28;
        private const int IconSize = 24;
        private const int ScrollBarWidth = 20;
        private const int TextWidth = DetailsWidth - 2 * Gap - ScrollBarWidth;

        private const string AllKinds = "All kinds";
        private const string NotObtainable = "Not obtainable";
        private const string RowColor = "#3a3a3a";
        private const string HoveredRowColor = "#4a4a4a";

        private readonly TextBox _search = new TextBox { Width = 200, Height = FilterHeight, HintText = "Search" };
        private readonly ComboView _kinds = new ComboView { Width = ListWidth - 200 - Gap, Height = FilterHeight };
        private readonly Label _count = new Label { TextColor = Color.LightGray };
        private readonly VerticalStackPanel _list = new VerticalStackPanel { Spacing = 2 };
        private readonly ScrollViewer _listArea;
        private readonly VerticalStackPanel _details = new VerticalStackPanel { Spacing = 4, Padding = new Thickness(Gap) };
        private readonly ScrollViewer _detailsArea;
        private readonly Dictionary<ItemEntry, Button> _rows = new Dictionary<ItemEntry, Button>();
        private readonly List<string> _kindNames = new List<string>();

        private Difficulty? _difficulty;
        private ItemEntry _selected;

        /// <summary>Whether the keyboard writes in the search box, and so must not move the player.</summary>
        public bool IsSearching => Visible && _search.IsKeyboardFocused;

        public ItemBrowserWindow()
        {
            Title = "Items";
            Visible = false;
            Width = WindowLayout.ItemBrowserWidth;
            Height = WindowLayout.ItemBrowserHeight;
            Closed += (sender, args) => Visible = false;

            _search.TextChanged += (sender, args) => Filter();
            _kinds.SelectedIndexChanged += (sender, args) => Filter();

            var filters = new HorizontalStackPanel { Spacing = Gap };
            filters.Widgets.Add(_search);
            filters.Widgets.Add(_kinds);
            _listArea = new ScrollViewer { Content = _list, Width = ListWidth, Height = ContentHeight - FilterHeight - 40, ShowHorizontalScrollBar = false };

            var left = new VerticalStackPanel { Spacing = 8 };
            left.Widgets.Add(filters);
            left.Widgets.Add(_count);
            left.Widgets.Add(_listArea);

            _detailsArea = new ScrollViewer
            {
                Content = _details,
                Width = DetailsWidth,
                Height = ContentHeight - 2 * Gap,
                ShowHorizontalScrollBar = false,
                Background = new SolidBrush(RowColor)
            };

            var columns = new HorizontalStackPanel { Spacing = Gap, Padding = new Thickness(Gap) };
            columns.Widgets.Add(left);
            columns.Widgets.Add(_detailsArea);
            Content = columns;
        }

        /// <summary>Call before showing it. The items and the mobs are loaded after the windows are made, and the chances depend on the difficulty.</summary>
        public void Prepare(IReadOnlyList<Recipe> recipes, Difficulty difficulty)
        {
            if (_difficulty == difficulty) return;
            _difficulty = difficulty;

            int selectedId = _selected?.Item.Id ?? 0;
            _rows.Clear();
            foreach (var entry in ItemEntry.CreateAll(recipes, difficulty)) _rows.Add(entry, CreateRow(entry));

            if (_kindNames.Count == 0)
            {
                _kindNames.AddRange(_rows.Keys.Select(entry => entry.Details.Kind).Distinct().OrderBy(kind => kind).Prepend(AllKinds).Append(NotObtainable));
                foreach (string kind in _kindNames) _kinds.Widgets.Add(new Label { Text = kind });
                _kinds.SelectedIndex = 0;
            }
            Filter();
            Select(_rows.Keys.First(entry => entry.Item.Id == selectedId));
        }

        /// <summary>Gives the keyboard back to the player. What was searched stays.</summary>
        public void EndSearch()
        {
            if (IsSearching) Desktop.FocusedKeyboardWidget = null;
        }

        /// <summary>Call with each click of the left button, which ends the search anywhere else.</summary>
        public void OnClick(Point position)
        {
            if (!_search.ContainsGlobalPoint(position)) EndSearch();
        }

        private void Filter()
        {
            string kind = _kinds.SelectedIndex is int index && index >= 0 && index < _kindNames.Count ? _kindNames[index] : AllKinds;
            _list.Widgets.Clear();
            foreach (var (entry, row) in _rows)
            {
                bool isOfKind = kind == AllKinds || (kind == NotObtainable ? entry.Sources.Count == 0 : entry.Details.Kind == kind);
                if (isOfKind && entry.Matches(_search.Text)) _list.Widgets.Add(row);
            }
            _count.Text = $"{_list.Widgets.Count} of {_rows.Count} items";
            _listArea.ScrollPosition = Point.Zero;
        }

        private Button CreateRow(ItemEntry entry)
        {
            const int width = ListWidth - ScrollBarWidth;

            var name = new HorizontalStackPanel { Spacing = 8, VerticalAlignment = VerticalAlignment.Center };
            name.Widgets.Add(new Image { Renderable = ItemIcons.Get(entry.Item), Width = IconSize, Height = IconSize });
            name.Widgets.Add(new Label { Text = entry.Item.Name, TextColor = CommonComponents.GetNameColor(entry.Item.Quality), VerticalAlignment = VerticalAlignment.Center });

            var content = new Panel { Width = width - 12 };
            content.Widgets.Add(name);
            content.Widgets.Add(new Label
            {
                Text = entry.Details.Kind,
                TextColor = Color.LightGray,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            });

            var row = new Button
            {
                Content = content,
                Width = width,
                Height = RowHeight,
                Padding = new Thickness(4, 0),
                Background = new SolidBrush(RowColor),
                OverBackground = new SolidBrush(HoveredRowColor),
                PressedBackground = new SolidBrush(CommonComponents.ButtonPressedColor)
            };
            row.Click += (sender, args) => Select(entry);
            return row;
        }

        private void Select(ItemEntry entry)
        {
            if (_selected != null && _rows.TryGetValue(_selected, out var previous)) previous.Background = new SolidBrush(RowColor);
            _selected = entry;
            _rows[entry].Background = new SolidBrush(CommonComponents.ButtonPressedColor);

            _details.Widgets.Clear();
            _detailsArea.ScrollPosition = Point.Zero;

            var names = new VerticalStackPanel();
            names.Widgets.Add(new Label { Text = entry.Item.Name, TextColor = CommonComponents.GetNameColor(entry.Item.Quality) });
            names.Widgets.Add(new Label { Text = $"{entry.Details.Kind}, id {entry.Item.Id}", TextColor = CommonComponents.BorderColor });
            var header = new HorizontalStackPanel { Spacing = Gap };
            header.Widgets.Add(new Image { Renderable = ItemIcons.Get(entry.Item), Width = 32, Height = 32, VerticalAlignment = VerticalAlignment.Center });
            header.Widgets.Add(names);
            _details.Widgets.Add(header);

            if (entry.Details.Description != null) AddText(entry.Details.Description, Color.LightGray);
            foreach (string stat in entry.Details.Stats) AddText(stat, Color.White);

            if (entry.Sources.Count == 0) AddText("It can't be had by playing, only with the command \"add item\".", Color.Orange);
            foreach (var group in entry.Sources.GroupBy(source => source.Kind, source => source.Text))
            {
                AddText(group.Key, Color.Gold);
                foreach (string text in group) AddText("- " + text, Color.White);
            }
        }

        private void AddText(string text, Color color) => _details.Widgets.Add(new Label { Text = text, TextColor = color, Wrap = true, Width = TextWidth });
    }
}
