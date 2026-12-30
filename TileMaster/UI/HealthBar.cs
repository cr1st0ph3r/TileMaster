using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>Shows the player's health right above the action bar, with their level and, in a line at the bottom, the experience towards the next one.</summary>
    public class HealthBar : Panel
    {
        /// <summary>The width of the row with this and the <see cref="ManaBar"/>, the same as the action bar.</summary>
        public const int RowWidth = 510;
        private const int BarWidth = RowWidth - ManaBar.TotalWidth;
        public const int BarHeight = 22;
        private const int FillMargin = 2;
        private const int ActionBarHeight = 60;
        private const int Gap = 4;
        private const int ExperienceHeight = 3;

        private readonly Panel _fill;
        private readonly Label _label;
        private readonly Panel _experienceFill;
        private readonly Label _levelLabel;
        private int _health = -1;
        private int _maxHealth = -1;
        private int _level = -1;
        private int _experience = -1;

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
            _experienceFill = new Panel
            {
                Left = FillMargin,
                Top = BarHeight - FillMargin - ExperienceHeight,
                Height = ExperienceHeight,
                Background = new SolidBrush("#e0b030")
            };
            _levelLabel = new Label
            {
                Left = 8,
                VerticalAlignment = VerticalAlignment.Center
            };
            Widgets.Add(_fill);
            Widgets.Add(_experienceFill);
            Widgets.Add(_label);
            Widgets.Add(_levelLabel);
        }

        /// <summary>Call after the size of the screen changes.</summary>
        public void UpdateLayout()
        {
            Left = Global.WindowWidth / 2 - RowWidth / 2;
            Top = GetTop();
        }

        /// <summary>Where the row starts, right above the action bar.</summary>
        public static int GetTop() => Global.WindowHeight - ActionBarHeight - Gap - BarHeight;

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

        public void SetLevel(int level, int experience)
        {
            if (level == _level && experience == _experience) return;
            _level = level;
            _experience = experience;

            float fraction = Math.Clamp(experience / (float)LevelRules.GetExperienceToNext(level), 0f, 1f);
            _experienceFill.Width = (int)((BarWidth - 2 * FillMargin) * fraction);
            _experienceFill.Visible = _experienceFill.Width > 0;
            _levelLabel.Text = $"Level {level}";
        }
    }
}
