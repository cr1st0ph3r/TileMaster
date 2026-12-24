using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;

namespace TileMaster.UI
{
    /// <summary>Shows the debuffs of the player and the seconds left of each, above the health bar. Hidden without any.</summary>
    public class DebuffBar : Panel
    {
        // Fits in the space that the windows leave free around the player
        private const int BarWidth = 180;
        private const int BarHeight = 22;
        private const int Gap = 4;

        private readonly Label _label;

        public DebuffBar()
        {
            Width = BarWidth;
            Height = BarHeight;
            UpdateLayout();
            Background = new SolidBrush("#2f6f9f");
            Visible = false;

            _label = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Widgets.Add(_label);
        }

        /// <summary>Call after the size of the screen changes.</summary>
        public void UpdateLayout()
        {
            Left = Global.WindowWidth / 2 - BarWidth / 2;
            Top = Global.WindowHeight - WindowLayout.BottomBarsHeight - Gap - BarHeight;
        }

        public void SetDebuffs(IReadOnlyDictionary<Debuff, float> debuffs)
        {
            Visible = debuffs.Count > 0;
            if (!Visible) return;

            // Called every frame, but the text only changes once per second
            string text = string.Join("   ", debuffs.Select(d => $"{d.Key} {(int)MathF.Ceiling(d.Value)} s"));
            if (_label.Text != text) _label.Text = text;
        }
    }
}
