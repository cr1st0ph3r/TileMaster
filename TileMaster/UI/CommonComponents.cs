using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;

namespace TileMaster.UI
{
    public static class CommonComponents
    {
        public static readonly Microsoft.Xna.Framework.Color BorderColor = Microsoft.Xna.Framework.Color.Aquamarine;
        /// <summary>Of what tells that gear is enchanted.</summary>
        public static readonly Microsoft.Xna.Framework.Color EnchantedColor = new Microsoft.Xna.Framework.Color(222, 150, 255);
        public static readonly string PanelColor = "#545454";
        public static readonly string ActionBarButtonColor = "#808080";
        public static readonly string ButtonPressedColor = "#cf5c15";
        public static readonly string MenuButtonColor = "#3a3a3a";

        /// <summary>Raised when any button or check of the menus is clicked, before it does anything.</summary>
        public static event Action MenuClicked;

        /// <summary>The color of the name of an item, wherever it is shown.</summary>
        public static Microsoft.Xna.Framework.Color GetNameColor(Entity.Enums.ItemQuality quality) => quality switch
        {
            Entity.Enums.ItemQuality.Magical => new Microsoft.Xna.Framework.Color(92, 255, 92),
            Entity.Enums.ItemQuality.Rare => new Microsoft.Xna.Framework.Color(96, 160, 255),
            _ => Microsoft.Xna.Framework.Color.White,
        };

        /// <summary>A button of the main menu, the pause menu or the settings.</summary>
        public static Button CreateMenuButton(string text) => CreateMenuButton(new Label { Text = text });

        public static Button CreateMenuButton(Label label)
        {
            var button = new Button
            {
                Content = label,
                Padding = new Thickness(10, 20),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Background = new SolidBrush(MenuButtonColor),
                OverBackground = new SolidBrush("#4a4a4a"),
                PressedBackground = new SolidBrush(ButtonPressedColor)
            };
            button.Click += (sender, args) => MenuClicked?.Invoke();
            return button;
        }

        /// <summary>A setting of the menus that is on or off.</summary>
        public static CheckButton CreateMenuCheck(string text, bool isOn)
        {
            var check = new CheckButton { Content = new Label { Text = text }, CheckContentSpacing = 10, IsChecked = isOn };
            check.IsCheckedChanged += (sender, args) => MenuClicked?.Invoke();
            return check;
        }
    }
}
