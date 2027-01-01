using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Misc;

namespace TileMaster.UI
{
    /// <summary>
    /// The button next to the action bar that shows the color of the wire that the pliers lay and cut, and how much wire is left.
    /// It opens the <see cref="Palette"/>. Only there while the player has pliers.
    /// </summary>
    public class WirePicker : Button
    {
        private const int Size = 60; // as high as the action bar
        private const int SwatchSize = 28;
        private const int SwatchSpace = 4;
        private const int ColorsPerRow = 5;

        private readonly Panel _swatch = new Panel
        {
            Left = (Size - SwatchSize) / 2,
            Top = 6,
            Width = SwatchSize,
            Height = SwatchSize,
            Border = new SolidBrush("#2b2b2b"),
            BorderThickness = new Thickness(2)
        };
        private readonly Label _count = new Label { HorizontalAlignment = HorizontalAlignment.Center, Top = 38 };
        private readonly Dictionary<WireColor, Button> _choices = new Dictionary<WireColor, Button>();

        /// <summary>The colors to choose from, above the button. It has to be added to the same place.</summary>
        public Panel Palette { get; }

        public WireColor SelectedColor { get; private set; } = WireColor.Red;

        public WirePicker()
        {
            Width = Size;
            Height = Size;
            Padding = new Thickness(0);
            Background = OverBackground = PressedBackground = new SolidBrush(CommonComponents.PanelColor);
            Visible = false;

            var panel = new Panel { Width = Size, Height = Size };
            panel.Widgets.Add(_swatch);
            panel.Widgets.Add(_count);
            Content = panel;

            Palette = CreatePalette();
            Click += (sender, args) => Palette.Visible = !Palette.Visible;
            Select(SelectedColor);
        }

        private Panel CreatePalette()
        {
            int rows = (WiringManager.Colors.Count + ColorsPerRow - 1) / ColorsPerRow;
            var palette = new Panel
            {
                Width = ColorsPerRow * (SwatchSize + SwatchSpace) + SwatchSpace,
                Height = rows * (SwatchSize + SwatchSpace) + SwatchSpace,
                Background = new SolidBrush(CommonComponents.PanelColor),
                Visible = false
            };
            for (int i = 0; i < WiringManager.Colors.Count; i++)
            {
                var color = WiringManager.Colors[i];
                var brush = new SolidBrush(WireRenderer.GetColor(color));
                var choice = new Button
                {
                    Left = SwatchSpace + i % ColorsPerRow * (SwatchSize + SwatchSpace),
                    Top = SwatchSpace + i / ColorsPerRow * (SwatchSize + SwatchSpace),
                    Width = SwatchSize,
                    Height = SwatchSize,
                    Padding = new Thickness(0),
                    Background = brush,
                    OverBackground = brush,
                    PressedBackground = brush,
                    BorderThickness = new Thickness(2),
                    Tooltip = color.ToString()
                };
                choice.Click += (sender, args) =>
                {
                    Select(color);
                    Palette.Visible = false;
                };
                _choices.Add(color, choice);
                palette.Widgets.Add(choice);
            }
            return palette;
        }

        private void Select(WireColor color)
        {
            SelectedColor = color;
            _swatch.Background = new SolidBrush(WireRenderer.GetColor(color));
            Tooltip = $"Color of the wire: {color.ToString().ToLowerInvariant()}";
            foreach (var (other, choice) in _choices) choice.Border = choice.OverBorder = new SolidBrush(other == color ? Color.White : new Color(43, 43, 43));
        }

        /// <param name="left">In pixels of the window, like <paramref name="top"/>.</param>
        public void SetPosition(int left, int top)
        {
            Left = left;
            Top = top;
            Palette.Left = left + Size - Palette.Width.Value;
            Palette.Top = top - Palette.Height.Value - SwatchSpace;
        }

        /// <param name="isAvailable">Whether the player has pliers.</param>
        /// <param name="wires">How many the player has left.</param>
        public void Update(bool isAvailable, int wires)
        {
            Visible = isAvailable;
            if (!isAvailable) Palette.Visible = false;
            _count.Text = wires.ToString();
        }

        /// <returns>False if the colors weren't open.</returns>
        public bool ClosePalette()
        {
            bool wasOpen = Palette.Visible;
            Palette.Visible = false;
            return wasOpen;
        }
    }
}
