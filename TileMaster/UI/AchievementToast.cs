using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System.Collections.Generic;
using TileMaster.Misc;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>Tells the player about unlocked achievements and new entries of the almanac, one after the other, at the top right corner and above the windows.</summary>
    public class AchievementToast : VerticalStackPanel
    {
        private readonly Queue<Banner> _waiting = new Queue<Banner>();
        private readonly Label _title = new Label { TextColor = Color.Gold };
        private readonly Label _description = new Label { TextColor = Color.White };
        private Banner _shown;

        public AchievementToast()
        {
            Visible = false;
            HorizontalAlignment = HorizontalAlignment.Right;
            VerticalAlignment = VerticalAlignment.Top;
            Left = -10;
            Top = 10;
            Spacing = 2;
            Padding = new Thickness(12, 6);
            Background = new SolidBrush(CommonComponents.PanelColor);
            Border = new SolidBrush(Color.Gold);
            BorderThickness = new Thickness(1);
            Widgets.Add(_title);
            Widgets.Add(_description);
        }

        public void Add(Achievement achievement) =>
            Add($"Achievement unlocked: {achievement.Name}", achievement.Description);

        public void Add(string title, string description) => _waiting.Enqueue(new Banner(title, description));

        /// <summary>Forgets those of the last world.</summary>
        public void Clear()
        {
            _waiting.Clear();
            _shown = null;
            Visible = false;
        }

        /// <summary>Call every frame.</summary>
        public void Update(float seconds)
        {
            _shown?.Update(seconds);
            if (_shown == null || _shown.IsOver)
            {
                _waiting.TryDequeue(out _shown);
                _title.Text = _shown?.Title;
                _description.Text = _shown?.Subtitle;
            }
            Visible = _shown != null;
            if (Visible) Opacity = _shown.Opacity;
        }
    }
}
