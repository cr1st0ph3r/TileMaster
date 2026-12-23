using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;

namespace TileMaster.UI
{
    /// <summary>
    /// The button next to the action bar that switches between placing blocks in front and in the background.
    /// It shows two overlapping squares, one for each layer, with the one in use highlighted.
    /// </summary>
    public class BackgroundModeToggle : Button
    {
        private const int Size = 60; // as high as the action bar
        private const int SquareSize = 26;

        private readonly Panel _backSquare = CreateSquare(8);
        private readonly Panel _frontSquare = CreateSquare(22);

        public bool IsOn { get; private set; }

        public BackgroundModeToggle()
        {
            Width = Size;
            Height = Size;
            Padding = new Thickness(0);
            Background = OverBackground = PressedBackground = new SolidBrush(CommonComponents.PanelColor);
            Tooltip = "Place blocks in the background (B)";

            var panel = new Panel { Width = Size, Height = Size };
            panel.Widgets.Add(_backSquare);
            panel.Widgets.Add(_frontSquare);
            panel.Widgets.Add(new Label { Text = "B", Left = 6, Top = 36 });
            Content = panel;

            Click += (sender, args) => Toggle();
            UpdateSquares();
        }

        public void Toggle()
        {
            IsOn = !IsOn;
            UpdateSquares();
        }

        private void UpdateSquares()
        {
            _backSquare.Background = new SolidBrush(IsOn ? CommonComponents.ButtonPressedColor : CommonComponents.ActionBarButtonColor);
            _frontSquare.Background = new SolidBrush(IsOn ? CommonComponents.ActionBarButtonColor : CommonComponents.ButtonPressedColor);
        }

        private static Panel CreateSquare(int position) => new Panel
        {
            Left = position,
            Top = position,
            Width = SquareSize,
            Height = SquareSize,
            Border = new SolidBrush("#2b2b2b"),
            BorderThickness = new Thickness(2)
        };
    }
}
