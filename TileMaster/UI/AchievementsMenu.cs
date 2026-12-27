using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>Every achievement and how far the player is with it, opened from the pause menu.</summary>
    public class AchievementsMenu : VerticalStackPanel
    {
        /// <summary>The list scrolls when it is higher than this.</summary>
        private const int MaxListHeight = 400;

        public event Action BackClicked;

        public AchievementsMenu()
        {
            Width = 480;
            Spacing = 15;
            Padding = new Thickness(20);
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            Background = new SolidBrush(CommonComponents.PanelColor);
        }

        public void Open(Player player)
        {
            Visible = true;
            Widgets.Clear();

            int unlocked = Achievement.All.Count(achievement => achievement.IsUnlocked(player));
            Widgets.Add(new Label { Text = $"ACHIEVEMENTS ({unlocked}/{Achievement.All.Count})", HorizontalAlignment = HorizontalAlignment.Center });

            var list = new VerticalStackPanel { Spacing = 6 };
            foreach (var achievement in Achievement.All) list.Widgets.Add(CreateRow(achievement, player));
            Widgets.Add(new ScrollViewer { Content = list, MaxHeight = MaxListHeight, ShowHorizontalScrollBar = false });

            var back = CommonComponents.CreateMenuButton("BACK");
            back.Click += (sender, args) => BackClicked?.Invoke();
            Widgets.Add(back);
        }

        private static Widget CreateRow(Achievement achievement, Player player)
        {
            bool isUnlocked = achievement.IsUnlocked(player);
            var texts = new VerticalStackPanel { Spacing = 2 };
            texts.Widgets.Add(new Label { Text = achievement.Name, TextColor = isUnlocked ? Color.Gold : Color.Silver });
            texts.Widgets.Add(new Label { Text = achievement.Description, TextColor = isUnlocked ? Color.White : Color.Silver });

            string progress = achievement.GetProgressText(player);
            var row = new Panel
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                Padding = new Thickness(10, 6),
                Background = new SolidBrush(CommonComponents.MenuButtonColor)
            };
            row.Widgets.Add(texts);
            row.Widgets.Add(new Label
            {
                Text = isUnlocked ? $"{progress} Unlocked".Trim() : progress,
                TextColor = isUnlocked ? Color.Gold : Color.Silver,
                HorizontalAlignment = HorizontalAlignment.Right
            });
            return row;
        }
    }
}
