using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>The trees of skills, one for each <see cref="CombatStyle"/>, side by side. A click on a skill spends a point on it.</summary>
    public class SkillWindow : Window
    {
        private const int TreeWidth = 270;
        private const int SkillHeight = 104;
        private const int LineHeight = 12;
        private const int IconSize = 32;
        private const int Margin = 10;

        private const string LearnableColor = "#3d5a45";
        private const string LockedColor = "#2e2e2e";
        private const string LineColor = "#808080";
        private const string DoneLineColor = "#e0b030";

        private readonly Label _pointsLabel = new Label { HorizontalAlignment = HorizontalAlignment.Center };
        private readonly Dictionary<CombatStyle, Label> _treeLabels = new Dictionary<CombatStyle, Label>();
        private readonly Dictionary<Skill, SkillBox> _boxes = new Dictionary<Skill, SkillBox>();
        private Player _player;
        // What is shown, to change it only when that does
        private (int Level, int Points, string Boosts) _shown;

        /// <param name="Line">What joins it to the skill above, or null for the first one of the tree.</param>
        private sealed record SkillBox(Button Button, Label Name, Label Points, Label Hint, Panel Line);

        public SkillWindow()
        {
            Title = "Skills";
            Visible = false;
            Width = WindowLayout.SkillsWidth;
            Closed += (sender, args) => Visible = false;

            var trees = new HorizontalStackPanel { Spacing = Margin, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var style in Enum.GetValues<CombatStyle>()) trees.Widgets.Add(CreateTree(style));

            var content = new VerticalStackPanel
            {
                Spacing = Margin,
                Padding = new Thickness(Margin),
                Background = new SolidBrush(CommonComponents.PanelColor)
            };
            content.Widgets.Add(_pointsLabel);
            content.Widgets.Add(trees);
            Content = content;
        }

        private VerticalStackPanel CreateTree(CombatStyle style)
        {
            var tree = new VerticalStackPanel { Width = TreeWidth };
            var title = new Label { HorizontalAlignment = HorizontalAlignment.Center, TextColor = CommonComponents.BorderColor, Margin = new Thickness(0, 0, 0, 6) };
            _treeLabels.Add(style, title);
            tree.Widgets.Add(title);

            Panel line = null;
            foreach (var skill in SkillRules.GetTree(style))
            {
                if (line != null) tree.Widgets.Add(line);
                var box = CreateBox(skill, line);
                _boxes.Add(skill, box);
                tree.Widgets.Add(box.Button);
                line = new Panel { Width = 4, Height = LineHeight, HorizontalAlignment = HorizontalAlignment.Center };
            }
            return tree;
        }

        private SkillBox CreateBox(Skill skill, Panel line)
        {
            var rules = SkillRules.For(skill);
            var name = new Label { Text = rules.Name };
            var points = new Label();
            var names = new VerticalStackPanel();
            names.Widgets.Add(name);
            names.Widgets.Add(points);

            var header = new HorizontalStackPanel { Spacing = 8 };
            header.Widgets.Add(new Image { Renderable = ItemIcons.Get(rules.Icon), Width = IconSize, Height = IconSize, VerticalAlignment = VerticalAlignment.Center });
            header.Widgets.Add(names);

            var hint = new Label();
            var content = new VerticalStackPanel { Spacing = 2 };
            content.Widgets.Add(header);
            foreach (string bonus in Describe(rules)) content.Widgets.Add(new Label { Text = bonus, TextColor = Color.LightGray });
            content.Widgets.Add(hint);

            var button = new Button
            {
                Content = content,
                Width = TreeWidth,
                Height = SkillHeight,
                Padding = new Thickness(8, 6),
                PressedBackground = new SolidBrush(CommonComponents.ButtonPressedColor)
            };
            button.Click += (sender, args) =>
            {
                if (_player.Learn(skill)) Refresh();
            };
            return new SkillBox(button, name, points, hint, line);
        }

        /// <summary>What each point spent on a skill gives, one line for each bonus.</summary>
        public static IEnumerable<string> Describe(SkillRules rules)
        {
            // The descriptions leave it out
            if (rules.Defense != 0) yield return $"{rules.Defense:+0;-0} defense";
            foreach (string bonus in BonusDetails.Describe(rules)) yield return BonusDetails.ToLine(bonus);
        }

        /// <summary>Why no point can be spent on a skill, or null if one can or none are left.</summary>
        public static string GetHint(Player player, Skill skill)
        {
            var rules = SkillRules.For(skill);
            if (player.Skills.GetValueOrDefault(skill) >= rules.MaxPoints) return "Mastered";
            return player.IsUnlocked(skill) ? null : $"Needs {rules.RequiredPoints} points in {rules.Style}";
        }

        /// <summary>Call every frame.</summary>
        public void Update(Player player)
        {
            if (!Visible || (_player == player && _shown == GetState(player))) return;

            _player = player;
            Refresh();
        }

        private static (int, int, string) GetState(Player player) => (player.Level, player.SkillPoints, string.Join(",", player.SkillBoosts));

        private void Refresh()
        {
            _shown = GetState(_player);
            _pointsLabel.Text = _player.SkillPoints > 0 ? $"{DescribePoints(_player.SkillPoints)} to spend" : "Each level gives a skill point";
            _pointsLabel.TextColor = _player.SkillPoints > 0 ? Color.Gold : Color.White;
            foreach (var (style, label) in _treeLabels) label.Text = $"{style} ({_player.GetSpentPoints(style)})";
            foreach (var (skill, box) in _boxes) Refresh(skill, box);
        }

        private void Refresh(Skill skill, SkillBox box)
        {
            var rules = SkillRules.For(skill);
            int points = _player.Skills.GetValueOrDefault(skill);
            bool isUnlocked = _player.IsUnlocked(skill);
            bool canLearn = _player.CanLearn(skill);

            box.Name.TextColor = points > 0 ? Color.Gold : isUnlocked ? Color.White : Color.Gray;
            int boosts = _player.SkillBoosts.Count(boosted => boosted == skill);
            box.Points.Text = $"{points} / {rules.MaxPoints}{(boosts > 0 ? $" (+{boosts} from gear)" : "")}";
            box.Points.TextColor = isUnlocked ? Color.White : Color.Gray;
            string hint = GetHint(_player, skill);
            box.Hint.Text = hint ?? string.Empty;
            box.Hint.TextColor = isUnlocked ? Color.Gold : Color.IndianRed;

            var background = new SolidBrush(canLearn ? LearnableColor : isUnlocked ? CommonComponents.MenuButtonColor : LockedColor);
            box.Button.Enabled = canLearn;
            box.Button.Background = box.Button.DisabledBackground = background;
            box.Button.OverBackground = new SolidBrush(canLearn ? "#4f7559" : CommonComponents.MenuButtonColor);
            if (box.Line != null) box.Line.Background = new SolidBrush(isUnlocked ? DoneLineColor : LineColor);
        }

        /// <summary>E.g. "1 skill point".</summary>
        public static string DescribePoints(int points) => points == 1 ? "1 skill point" : $"{points} skill points";
    }
}
