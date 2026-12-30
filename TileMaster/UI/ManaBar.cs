using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;

namespace TileMaster.UI
{
    /// <summary>Shows the player's mana at the right of the <see cref="HealthBar"/>.</summary>
    public class ManaBar : Panel
    {
        private const int BarWidth = 170;
        private const int FillMargin = 2;
        private const int Gap = 4;

        /// <summary>What it takes from the row above the action bar, with the space to the health bar.</summary>
        public const int TotalWidth = BarWidth + Gap;

        private readonly Panel _fill;
        private readonly Label _label;
        private int _mana = -1;
        private int _maxMana = -1;

        public ManaBar()
        {
            Width = BarWidth;
            Height = HealthBar.BarHeight;
            UpdateLayout();
            Background = new SolidBrush(CommonComponents.PanelColor);

            _fill = new Panel
            {
                Left = FillMargin,
                Top = FillMargin,
                Height = HealthBar.BarHeight - 2 * FillMargin,
                Background = new SolidBrush("#2f5fc4")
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
            Left = Global.WindowWidth / 2 + HealthBar.RowWidth / 2 - BarWidth;
            Top = HealthBar.GetTop();
        }

        public void SetMana(int mana, int maxMana)
        {
            // Called every frame, but the layout only has to change with the mana
            if (mana == _mana && maxMana == _maxMana) return;
            _mana = mana;
            _maxMana = maxMana;

            float fraction = Math.Clamp(mana / (float)maxMana, 0f, 1f);
            _fill.Width = (int)MathF.Ceiling((BarWidth - 2 * FillMargin) * fraction);
            _fill.Visible = fraction > 0f;
            _label.Text = $"{mana} / {maxMana}";
        }
    }
}
