using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;

namespace TileMaster.UI
{
    /// <summary>Shows the <see cref="PlayerStats"/> below the inventory.</summary>
    public class StatsPanel : VerticalStackPanel
    {
        private const int Margin = 10;

        private IReadOnlyList<string> _stats = new List<string>();
        private readonly VerticalStackPanel _lines = new VerticalStackPanel { Spacing = 4 };
        /// <summary>For when there are more lines than fit.</summary>
        private readonly ScrollViewer _scrollViewer;

        public StatsPanel()
        {
            Visible = false;
            HorizontalAlignment = HorizontalAlignment.Left;
            VerticalAlignment = VerticalAlignment.Top;
            Padding = new Thickness(Margin);
            Background = new SolidBrush(CommonComponents.PanelColor);
            Border = new SolidBrush(CommonComponents.BorderColor);
            BorderThickness = new Thickness(1);

            _scrollViewer = new ScrollViewer { Content = _lines, ShowHorizontalScrollBar = false };
            Widgets.Add(_scrollViewer);
        }

        /// <summary>Call every frame while it is visible.</summary>
        public void Update(Player player, Rectangle place)
        {
            Left = place.X;
            Top = place.Y;
            Width = place.Width;
            Height = place.Height;
            // Without the margin and the border
            _scrollViewer.Height = place.Height - 2 * (Margin + 1);

            var stats = PlayerStats.For(player);
            if (stats.SequenceEqual(_stats)) return;

            _stats = stats;
            _lines.Widgets.Clear();
            foreach (string stat in stats) _lines.Widgets.Add(new Label { Text = stat, TextColor = Color.White });
        }
    }
}
