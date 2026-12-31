using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using TileMaster.Manager;
using TileMaster.Map;

namespace TileMaster.UI
{
    /// <summary>What comes after START in the main menu: loading one of the saved worlds, or creating a new one.</summary>
    public class WorldMenu : VerticalStackPanel
    {
        /// <summary>The list of worlds scrolls when it is higher than this.</summary>
        private const int MaxListHeight = 400;

        /// <summary>Whether it shows the first choice, from where going back leaves this menu.</summary>
        private bool _isFirstPage;
        private WorldSize _size = WorldSize.Small;

        public event Action<SavedWorld> LoadClicked;
        public event Action<WorldSize> CreateClicked;
        /// <summary>Raised when the player goes back to the main menu.</summary>
        public event Action Closed;

        public WorldMenu()
        {
            Width = 496; // four sizes side by side
            Spacing = 15;
            Padding = new Thickness(20);
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            Background = new SolidBrush(CommonComponents.PanelColor);
        }

        public void Open()
        {
            Visible = true;
            ShowFirstPage();
        }

        public void GoBack()
        {
            if (_isFirstPage) Closed?.Invoke();
            else ShowFirstPage();
        }

        private void ShowFirstPage()
        {
            StartPage("START");
            _isFirstPage = true;

            var worlds = SaveDataManager.GetWorlds();
            var load = AddButton("LOAD WORLD", () => ShowWorlds(worlds));
            load.Enabled = worlds.Count > 0;
            AddButton("CREATE NEW WORLD", ShowCreation);
            AddButton("BACK", GoBack);
        }

        private void ShowWorlds(List<SavedWorld> worlds)
        {
            StartPage("LOAD WORLD");

            var list = new VerticalStackPanel { Spacing = 10 };
            foreach (var world in worlds)
            {
                string details = world.Data == null
                    ? "can't be read"
                    : $"{WorldSize.GetName(world.Data.WorldWidth, world.Data.WorldHeight)}, {world.LastPlayed:g}";
                var button = CommonComponents.CreateMenuButton($"{world.DisplayName} ({details})");
                button.Enabled = world.Data != null;
                button.Click += (sender, args) => LoadClicked?.Invoke(world);
                list.Widgets.Add(button);
            }
            Widgets.Add(new ScrollViewer { Content = list, MaxHeight = MaxListHeight, ShowHorizontalScrollBar = false });

            AddButton("BACK", GoBack);
        }

        private void ShowCreation()
        {
            StartPage("CREATE NEW WORLD");

            Widgets.Add(new Label { Text = "World size" });
            var sizes = new HorizontalStackPanel { Spacing = 10 };
            foreach (var size in WorldSize.All)
            {
                var button = CommonComponents.CreateMenuButton(new Label { Text = size.Name, HorizontalAlignment = HorizontalAlignment.Center });
                button.Width = 106;
                button.Click += (sender, args) =>
                {
                    _size = size;
                    HighlightSize(sizes);
                };
                sizes.Widgets.Add(button);
            }
            HighlightSize(sizes);
            Widgets.Add(sizes);

            AddButton("CREATE", () => CreateClicked?.Invoke(_size));
            AddButton("BACK", GoBack);
        }

        /// <param name="buttons">One for each of <see cref="WorldSize.All"/>, in the same order.</param>
        private void HighlightSize(HorizontalStackPanel buttons)
        {
            for (int i = 0; i < WorldSize.All.Length; i++)
            {
                bool isSelected = WorldSize.All[i] == _size;
                buttons.Widgets[i].Background = new SolidBrush(isSelected ? CommonComponents.ButtonPressedColor : CommonComponents.MenuButtonColor);
            }
        }

        private void StartPage(string title)
        {
            _isFirstPage = false;
            Widgets.Clear();
            Widgets.Add(new Label { Text = title, HorizontalAlignment = HorizontalAlignment.Center });
        }

        private Button AddButton(string text, Action onClick)
        {
            var button = CommonComponents.CreateMenuButton(text);
            button.Click += (sender, args) => onClick();
            Widgets.Add(button);
            return button;
        }
    }
}
