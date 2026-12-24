using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;

namespace TileMaster.UI
{
    /// <summary>Shows the player's health right above the action bar.</summary>
    public class HealthBar : Panel
    {
        private const int BarWidth = 510; // same as the action bar
        private const int BarHeight = 22;
        private const int FillMargin = 2;
        private const int ActionBarHeight = 60;
        private const int Gap = 4;

        private readonly Panel _fill;
        private readonly Label _label;
        private int _health = -1;
        private int _maxHealth = -1;

        public HealthBar()
        {
            Width = BarWidth;
            Height = BarHeight;
            UpdateLayout();
            Background = new SolidBrush(CommonComponents.PanelColor);

            _fill = new Panel
            {
                Left = FillMargin,
                Top = FillMargin,
                Height = BarHeight - 2 * FillMargin,
                Background = new SolidBrush("#b3261e")
            };
            _label = new Label
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Widgets.Add(_fill);
            Widgets.Add(_label);
        }

        /// <summary>Call after the size of the screen changes.</summary>
        public void UpdateLayout()
        {
            Left = Global.WindowWidth / 2 - BarWidth / 2;
            Top = Global.WindowHeight - ActionBarHeight - Gap - BarHeight;
        }

        public void SetHealth(int health, int maxHealth)
        {
            // Called every frame, but the layout only has to change with the health
            if (health == _health && maxHealth == _maxHealth) return;
            _health = health;
            _maxHealth = maxHealth;

            float fraction = maxHealth > 0 ? Math.Clamp(health / (float)maxHealth, 0f, 1f) : 0f;
            _fill.Width = (int)MathF.Ceiling((BarWidth - 2 * FillMargin) * fraction);
            _fill.Visible = fraction > 0f;
            _label.Text = $"{health} / {maxHealth}";
        }
    }
}
