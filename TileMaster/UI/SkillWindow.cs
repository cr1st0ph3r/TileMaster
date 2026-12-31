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
    /// The trees of skills. The main ones are side by side on one page. The other has a list of the secondary ones, with their levels, and the tree of the selected one.
    /// A click on a skill spends a point on it.
    /// </summary>
    public class SkillWindow : Window
    {
        private const int TreeWidth = 270;
        /// <summary>Of a secondary tree, which has the rest of the page beside the list.</summary>
        private const int SelectedTreeWidth = WindowLayout.SkillsWidth - TreeWidth - 4 * Margin;
        /// <summary>Of each secondary skill in the list. There is room for six.</summary>
        private const int EntryHeight = 52;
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
        private readonly Dictionary<bool, (Button Button, HorizontalStackPanel Content)> _pages = new Dictionary<bool, (Button, HorizontalStackPanel)>();
        private bool _isSecondary;
        private readonly Dictionary<SkillTree, SecondaryEntry> _entries = new Dictionary<SkillTree, SecondaryEntry>();
        private SkillTree _selected = SkillTree.Fishing;
        private readonly Dictionary<Skill, SkillBox> _boxes = new Dictionary<Skill, SkillBox>();
        private Player _player;
        // What is shown, to change it only when that does
        private (int Level, int Points, string Practice, string Boosts) _shown;

        /// <param name="Line">What joins it to the skill above, or null for the first one of the tree.</param>
        private sealed record SkillBox(Button Button, Label Name, Label Points, Label Hint, Panel Line);

        /// <summary>A secondary skill in the list, and its tree.</summary>
        private sealed record SecondaryEntry(Button Button, Label Name, Label Level, Widget Tree);

        public SkillWindow()
        {
            Title = "Skills";
            Visible = false;
            Width = WindowLayout.SkillsWidth;
            Closed += (sender, args) => Visible = false;

            var tabs = new HorizontalStackPanel { Spacing = Margin, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (bool isSecondary in new[] { false, true })
            {
                var page = isSecondary ? CreateSecondaryPage() : CreateMainPage();

                var tab = new Button { Content = new Label { HorizontalAlignment = HorizontalAlignment.Center }, Width = TreeWidth, Padding = new Thickness(8, 4) };
                tab.Click += (sender, args) =>
                {
                    _isSecondary = isSecondary;
                    Refresh();
                };
                tabs.Widgets.Add(tab);
                _pages.Add(isSecondary, (tab, page));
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
            foreach (var page in _pages.Values) pages.Widgets.Add(page.Content);
            content.Widgets.Add(pages);
            Content = content;
        }

        private static IEnumerable<SkillTree> GetTrees(bool isSecondary) => Enum.GetValues<SkillTree>().Where(tree => PracticeRules.IsSecondary(tree) == isSecondary);

        private HorizontalStackPanel CreateMainPage()
        {
            var page = new HorizontalStackPanel { Spacing = Margin, HorizontalAlignment = HorizontalAlignment.Center };
            foreach (var tree in GetTrees(false)) page.Widgets.Add(CreateTree(tree, TreeWidth));
            return page;
        }

        private HorizontalStackPanel CreateSecondaryPage()
        {
            var list = new VerticalStackPanel { Spacing = Margin, Width = TreeWidth };
            var trees = new Panel();
            foreach (var tree in GetTrees(true))
            {
                var entry = CreateEntry(tree);
                _entries.Add(tree, entry);
                list.Widgets.Add(entry.Button);
                trees.Widgets.Add(entry.Tree);
            }

            var page = new HorizontalStackPanel { Spacing = Margin, HorizontalAlignment = HorizontalAlignment.Center };
            page.Widgets.Add(list);
            page.Widgets.Add(trees);
            return page;
        }

        private SecondaryEntry CreateEntry(SkillTree tree)
        {
            var name = new Label();
            var level = new Label();
            var labels = new VerticalStackPanel();
            labels.Widgets.Add(name);
            labels.Widgets.Add(level);

            var content = new HorizontalStackPanel { Spacing = 8 };
            // That of its first skill
            content.Widgets.Add(new Image { Renderable = ItemIcons.Get(SkillRules.For(SkillRules.GetTree(tree).First()).Icon), Width = IconSize, Height = IconSize, VerticalAlignment = VerticalAlignment.Center });
            content.Widgets.Add(labels);

            var button = new Button { Content = content, Width = TreeWidth, Height = EntryHeight, Padding = new Thickness(8, 6) };
            button.Click += (sender, args) =>
            {
                _selected = tree;
                Refresh();
            };
            return new SecondaryEntry(button, name, level, CreateTree(tree, SelectedTreeWidth));
        }

        private VerticalStackPanel CreateTree(SkillTree kind, int width)
        {
            var tree = new VerticalStackPanel { Width = width };
            var title = new Label { HorizontalAlignment = HorizontalAlignment.Center, TextColor = CommonComponents.BorderColor, Margin = new Thickness(0, 0, 0, 6) };
            _treeLabels.Add(kind, title);
            tree.Widgets.Add(title);

            Panel line = null;
            foreach (var skill in SkillRules.GetTree(kind))
            {
                if (line != null) tree.Widgets.Add(line);
                var box = CreateBox(skill, line, width);
                _boxes.Add(skill, box);
                tree.Widgets.Add(box.Button);
                line = new Panel { Width = 4, Height = LineHeight, HorizontalAlignment = HorizontalAlignment.Center };
            }
            return tree;
        }

        private SkillBox CreateBox(Skill skill, Panel line, int width)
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
                Width = width,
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

            if (_player != player)
            {
                // At first there may only be secondary ones
                _isSecondary = !player.HasSkillTrees;
                _selected = GetTrees(true).OrderByDescending(player.GetSkillPoints).First();
            }
            _player = player;
            Refresh();
        }

        private static (int, int, string, string) GetState(Player player) => (player.Level, GetPointsToSpend(player), string.Join(",", player.Practice), string.Join(",", player.SkillBoosts));

        private void Refresh()
        {
            _shown = GetState(_player);
            string points = _isSecondary ? DescribePointsToSpend(_player, _selected) : _player.HasSkillTrees ? DescribePointsToSpend(_player, SkillTree.Melee) : null;
            _pointsLabel.Text = points ?? (_isSecondary ? "Each of its levels gives a skill point" : "Each level gives a skill point");
            _pointsLabel.TextColor = points != null ? Color.Gold : Color.White;
            foreach (var (tree, label) in _treeLabels) label.Text = DescribeTree(_player, tree);
            foreach (var (isSecondary, page) in _pages)
            {
                bool isOpen = isSecondary == _isSecondary;
                page.Content.Visible = isOpen;
                page.Button.Background = page.Button.OverBackground = new SolidBrush(isOpen ? CommonComponents.ButtonPressedColor : CommonComponents.MenuButtonColor);
                var label = (Label)page.Button.Content;
                label.Text = isSecondary ? "Secondary skills" : "Main skills";
                // Also seen from the other page
                label.TextColor = GetPointsToSpend(_player, isSecondary) > 0 ? Color.Gold : Color.White;
            }
            foreach (var (tree, entry) in _entries)
            {
                int left = _player.GetSkillPoints(tree);
                entry.Tree.Visible = tree == _selected;
                entry.Button.Background = entry.Button.OverBackground = new SolidBrush(tree == _selected ? CommonComponents.ButtonPressedColor : CommonComponents.MenuButtonColor);
                entry.Name.Text = left > 0 ? $"{tree} ({left})" : tree.ToString();
                entry.Name.TextColor = left > 0 ? Color.Gold : Color.White;
                entry.Level.Text = DescribePractice(_player, tree);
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
        public static int GetPointsToSpend(Player player) => GetPointsToSpend(player, false) + GetPointsToSpend(player, true);

        /// <summary>Those that can be spent on one of the pages.</summary>
        private static int GetPointsToSpend(Player player, bool isSecondary) =>
            isSecondary ? GetTrees(true).Sum(player.GetSkillPoints) : player.HasSkillTrees ? player.SkillPoints : 0;

        /// <summary>E.g. "2 skill points to spend", or null without any.</summary>
        public static string DescribePointsToSpend(Player player, SkillTree tree) =>
            player.GetSkillPoints(tree) > 0 ? $"{DescribePoints(player.GetSkillPoints(tree))} to spend" : null;

        /// <summary>The title of a tree: the points spent in a main one, and how to learn a secondary one.</summary>
        public static string DescribeTree(Player player, SkillTree tree) =>
            PracticeRules.IsSecondary(tree) ? PracticeRules.GetPractice(tree) : $"{tree} ({player.GetSpentPoints(tree)})";

        /// <summary>The level of a secondary skill and how far it is to the next, e.g. "Level 2 (30 / 80)".</summary>
        public static string DescribePractice(Player player, SkillTree tree)
        {
            int level = player.GetPracticeLevel(tree);
            return level >= PracticeRules.MaxLevel ? $"Level {level}"
                : $"Level {level} ({player.Practice.GetValueOrDefault(tree) - PracticeRules.GetTotalExperience(level)} / {PracticeRules.GetExperienceToNext(level)})";
        }

        /// <summary>E.g. "1 skill point".</summary>
        public static string DescribePoints(int points) => points == 1 ? "1 skill point" : $"{points} skill points";
    }
}
