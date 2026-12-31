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
    /// <summary>
    /// Each <see cref="SkillTree"/>, side by side: the main ones on one page, and the secondary ones, with their levels, on another.
    /// A click on a skill spends a point on it.
    /// </summary>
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
        private readonly Dictionary<SkillTree, Label> _treeLabels = new Dictionary<SkillTree, Label>();
        private readonly Dictionary<bool, (Button Button, HorizontalStackPanel Trees)> _pages = new Dictionary<bool, (Button, HorizontalStackPanel)>();
        private bool _isSecondary;
        private readonly Dictionary<Skill, SkillBox> _boxes = new Dictionary<Skill, SkillBox>();
        private Player _player;
        // What is shown, to change it only when that does
        private (int Level, int Points, string Practice, string Boosts) _shown;

        /// <param name="Line">What joins it to the skill above, or null for the first one of the tree.</param>
        private sealed record SkillBox(Button Button, Label Name, Label Points, Label Hint, Panel Line);

        public SkillWindow()
        {
            Title = "Skills";
            Visible = false;
            Width = WindowLayout.SkillsWidth;
            Closed += (sender, args) => Visible = false;

            var tabs = new HorizontalStackPanel { Spacing = Margin, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (bool isSecondary in new[] { false, true })
            {
                var trees = new HorizontalStackPanel { Spacing = Margin, HorizontalAlignment = HorizontalAlignment.Center };
                foreach (var tree in Enum.GetValues<SkillTree>().Where(tree => PracticeRules.IsSecondary(tree) == isSecondary)) trees.Widgets.Add(CreateTree(tree));

                var tab = new Button { Content = new Label { HorizontalAlignment = HorizontalAlignment.Center }, Width = TreeWidth, Padding = new Thickness(8, 4) };
                tab.Click += (sender, args) =>
                {
                    _isSecondary = isSecondary;
                    Refresh();
                };
                tabs.Widgets.Add(tab);
                _pages.Add(isSecondary, (tab, trees));
            }

            var content = new VerticalStackPanel
            {
                Spacing = Margin,
                Padding = new Thickness(Margin),
                Background = new SolidBrush(CommonComponents.PanelColor)
            };
            content.Widgets.Add(tabs);
            content.Widgets.Add(_pointsLabel);
            var pages = new Panel();
            foreach (var page in _pages.Values) pages.Widgets.Add(page.Trees);
            content.Widgets.Add(pages);
            Content = content;
        }

        private VerticalStackPanel CreateTree(SkillTree kind)
        {
            var tree = new VerticalStackPanel { Width = TreeWidth };
            var title = new Label { HorizontalAlignment = HorizontalAlignment.Center, TextColor = CommonComponents.BorderColor, Margin = new Thickness(0, 0, 0, 6) };
            _treeLabels.Add(kind, title);
            tree.Widgets.Add(title);

            Panel line = null;
            foreach (var skill in SkillRules.GetTree(kind))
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
            var content = new VerticalStackPanel();
            content.Widgets.Add(header);
            foreach (string bonus in Describe(rules)) content.Widgets.Add(new Label { Text = bonus, TextColor = Color.LightGray });
            content.Widgets.Add(hint);

            var button = new Button
            {
                Content = content,
                Width = TreeWidth,
                Height = SkillHeight,
                Padding = new Thickness(8, 4),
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
            if (!player.HasSkillTrees && !PracticeRules.IsSecondary(rules.Tree)) return $"Needs level {SkillRules.UnlockLevel}";
            return player.IsUnlocked(skill) ? null : $"Needs {rules.RequiredPoints} points in {rules.Tree}";
        }

        /// <summary>Call every frame.</summary>
        public void Update(Player player)
        {
            if (!Visible || (_player == player && _shown == GetState(player))) return;

            // At first there may only be secondary ones
            if (_player != player) _isSecondary = !player.HasSkillTrees;
            _player = player;
            Refresh();
        }

        private static (int, int, string, string) GetState(Player player) => (player.Level, GetPointsToSpend(player), string.Join(",", player.Practice), string.Join(",", player.SkillBoosts));

        private void Refresh()
        {
            _shown = GetState(_player);
            string points = DescribePointsToSpend(_player, _isSecondary);
            _pointsLabel.Text = points ?? (_isSecondary ? "The more you practise them, the more points they get" : "Each level gives a skill point");
            _pointsLabel.TextColor = points != null ? Color.Gold : Color.White;
            foreach (var (tree, label) in _treeLabels) label.Text = DescribeTree(_player, tree);
            foreach (var (isSecondary, page) in _pages)
            {
                bool isOpen = isSecondary == _isSecondary;
                page.Trees.Visible = isOpen;
                page.Button.Background = page.Button.OverBackground = new SolidBrush(isOpen ? CommonComponents.ButtonPressedColor : CommonComponents.MenuButtonColor);
                var label = (Label)page.Button.Content;
                label.Text = isSecondary ? "Secondary skills" : "Main skills";
                // Also seen from the other page
                label.TextColor = DescribePointsToSpend(_player, isSecondary) != null ? Color.Gold : Color.White;
            }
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

        /// <summary>The points that can be spent now, of the player and of all the secondary skills.</summary>
        public static int GetPointsToSpend(Player player) => (player.HasSkillTrees ? player.SkillPoints : 0)
            + Enum.GetValues<SkillTree>().Where(PracticeRules.IsSecondary).Sum(player.GetSkillPoints);

        /// <summary>E.g. "2 skill points to spend", or "Fishing: 2 skill points to spend" for the secondary skills. Null without any.</summary>
        public static string DescribePointsToSpend(Player player, bool isSecondary)
        {
            if (!isSecondary) return player.HasSkillTrees && player.SkillPoints > 0 ? $"{DescribePoints(player.SkillPoints)} to spend" : null;

            var trees = Enum.GetValues<SkillTree>().Where(tree => PracticeRules.IsSecondary(tree) && player.GetSkillPoints(tree) > 0)
                .Select(tree => $"{tree}: {DescribePoints(player.GetSkillPoints(tree))} to spend").ToList();
            return trees.Count > 0 ? string.Join("   ", trees) : null;
        }

        /// <summary>The title of a tree: the points spent in a main one, and the level of a secondary one.</summary>
        public static string DescribeTree(Player player, SkillTree tree)
        {
            if (!PracticeRules.IsSecondary(tree)) return $"{tree} ({player.GetSpentPoints(tree)})";

            int level = player.GetPracticeLevel(tree);
            return level >= PracticeRules.MaxLevel ? $"{tree}, level {level}"
                : $"{tree}, level {level} ({player.Practice.GetValueOrDefault(tree) - PracticeRules.GetTotalExperience(level)} / {PracticeRules.GetExperienceToNext(level)})";
        }

        /// <summary>E.g. "1 skill point".</summary>
        public static string DescribePoints(int points) => points == 1 ? "1 skill point" : $"{points} skill points";
    }
}
