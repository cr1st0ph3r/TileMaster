using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.TextureAtlases;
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
    /// The <see cref="MobAlmanac"/>: a card for each kind of enemy, and beside them all there is to know about the chosen one.
    /// Those that are not known yet are only shadows, with how many were defeated.
    /// </summary>
    public class AlmanacWindow : Window
    {
        private const int Columns = 6;
        private const int CardWidth = 72;
        private const int CardHeight = 94;
        private const int CardFooterHeight = 24;
        private const int CardGap = 6;
        private const int Gap = 10;
        private const int DetailsWidth = 344;
        /// <summary>What the details leave, without the borders of the window. A bit more than the cards take.</summary>
        private const int CardAreaWidth = WindowLayout.AlmanacWidth - 10 - 3 * Gap - DetailsWidth;
        private const int PortraitHeight = 122;
        private const int DropIconSize = 20;
        /// <summary>What the content is lower than the window, for the title bar and the margins.</summary>
        private const int HeightAroundContent = 56;
        private const int TextWidth = DetailsWidth - 44;

        // Like an old book
        private const string PageColor = "#b98a55";
        private const string FrameColor = "#6e3617";
        private const string PaperColor = "#f0dfb2";
        private const string CardColor = "#cfdcae";
        private const string BossCardColor = "#c9b3dc";
        private const string UnknownCardColor = "#9b8b72";
        private const string FooterColor = "#efe9d6";
        private static readonly Color TextColor = new Color(66, 38, 18);
        private static readonly Color FadedTextColor = new Color(130, 98, 66);
        private static readonly Color AccentColor = new Color(168, 38, 20);

        private readonly ContentManager _content;
        private readonly Label _progress = new Label { TextColor = TextColor, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly Panel _cardArea = new Panel();
        private readonly Panel _portrait = new Panel { Width = DetailsWidth - 2 * Gap, Height = PortraitHeight };
        private readonly Label _name = new Label { TextColor = Color.Gold, HorizontalAlignment = HorizontalAlignment.Center };
        private readonly VerticalStackPanel _text = new VerticalStackPanel { Spacing = 3, Padding = new Thickness(Gap, 8) };
        private readonly ScrollViewer _paper;
        private readonly List<Card> _cards = new List<Card>();

        private Player _player;
        private ReferenceMob _selected;
        private TextureRegion[] _frames;
        private Image _portraitImage;
        private double _time;
        // What is shown, to change it only when that does
        private (Difficulty Difficulty, Age Age, string Defeats) _shown;

        private sealed record Card(ReferenceMob Mob, Button Button, Image Image, Label Count);

        /// <param name="content">Where the sprites of the mobs are loaded from.</param>
        public AlmanacWindow(ContentManager content)
        {
            _content = content;
            Title = "Mob Almanac";
            Visible = false;
            Width = WindowLayout.AlmanacWidth;
            Height = WindowLayout.AlmanacHeight;
            Closed += (sender, args) => Visible = false;

            int height = WindowLayout.AlmanacHeight - HeightAroundContent;
            var left = new VerticalStackPanel { Spacing = 8 };
            left.Widgets.Add(_progress);
            left.Widgets.Add(new ScrollViewer { Content = _cardArea, Width = CardAreaWidth, Height = height - 28, ShowHorizontalScrollBar = false });

            _paper = new ScrollViewer
            {
                Content = _text,
                Width = DetailsWidth - 2 * Gap,
                Height = height - PortraitHeight - 2 * Gap - 38,
                ShowHorizontalScrollBar = false,
                Background = new SolidBrush(PaperColor)
            };
            var right = new VerticalStackPanel
            {
                Width = DetailsWidth,
                Height = height,
                Spacing = 8,
                Padding = new Thickness(Gap),
                Background = new SolidBrush(FrameColor)
            };
            right.Widgets.Add(_portrait);
            right.Widgets.Add(_name);
            right.Widgets.Add(_paper);

            var columns = new HorizontalStackPanel { Spacing = Gap, Padding = new Thickness(Gap), Background = new SolidBrush(PageColor) };
            columns.Widgets.Add(left);
            columns.Widgets.Add(right);
            Content = columns;
        }

        /// <summary>Call every frame.</summary>
        public void Update(Player player, Difficulty difficulty, GameTime gameTime)
        {
            if (!Visible) return;

            // The mobs are loaded after the windows are made
            if (_cards.Count == 0) CreateCards();

            var state = (difficulty, player.Age, string.Join(",", _cards.Select(card => MobAlmanac.GetDefeats(player, card.Mob))));
            if (_player != player || _shown != state)
            {
                _player = player;
                _shown = state;
                foreach (var card in _cards) Refresh(card);
                int unlocked = _cards.Count(card => MobAlmanac.IsUnlocked(player, card.Mob));
                _progress.Text = $"{unlocked} of {_cards.Count} enemies known";
                ShowDetails();
            }

            _time += gameTime.ElapsedGameTime.TotalSeconds;
            // Shadows don't move
            if (_frames != null && MobAlmanac.IsUnlocked(player, _selected))
                _portraitImage.Renderable = _frames[(int)(_time / _selected.WalkFrameSpeed) % _frames.Length];
        }

        private void CreateCards()
        {
            foreach (var mob in MobAlmanac.Entries)
            {
                var image = CreateImage(LoadFrames(mob)[0], new Point(CardWidth - 4, CardHeight - CardFooterHeight - 4), 2);
                var pictureArea = new Panel { Width = CardWidth - 4, Height = CardHeight - CardFooterHeight - 4 };
                pictureArea.Widgets.Add(image);

                var count = new Label { TextColor = TextColor, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                var footer = new Panel { Width = CardWidth - 4, Height = CardFooterHeight, Background = new SolidBrush(FooterColor) };
                footer.Widgets.Add(count);

                var content = new VerticalStackPanel();
                content.Widgets.Add(pictureArea);
                content.Widgets.Add(footer);
                var button = new Button
                {
                    Content = content,
                    Width = CardWidth,
                    Height = CardHeight,
                    Left = _cards.Count % Columns * (CardWidth + CardGap),
                    Top = _cards.Count / Columns * (CardHeight + CardGap),
                    BorderThickness = new Thickness(2)
                };
                button.Click += (sender, args) => Select(mob);
                _cardArea.Widgets.Add(button);
                _cards.Add(new Card(mob, button, image, count));
            }
            // It doesn't count where the cards are, and would be too low to scroll
            int rows = (_cards.Count + Columns - 1) / Columns;
            _cardArea.Width = Columns * (CardWidth + CardGap) - CardGap;
            _cardArea.Height = rows * (CardHeight + CardGap) - CardGap;
            _selected = _cards[0].Mob;
        }

        private void Select(ReferenceMob mob)
        {
            _selected = mob;
            foreach (var card in _cards) Refresh(card);
            ShowDetails();
        }

        private void Refresh(Card card)
        {
            int defeats = MobAlmanac.GetDefeats(_player, card.Mob);
            bool isUnlocked = MobAlmanac.IsUnlocked(_player, card.Mob);
            card.Image.Color = GetTint(isUnlocked);
            card.Count.Text = isUnlocked ? defeats.ToString() : $"{defeats} of {MobAlmanac.GetDefeatsNeeded(card.Mob)}";

            var background = new SolidBrush(!isUnlocked ? UnknownCardColor : card.Mob.IsBoss ? BossCardColor : CardColor);
            card.Button.Background = card.Button.OverBackground = card.Button.PressedBackground = background;
            card.Button.Border = new SolidBrush(card.Mob == _selected ? Color.Gold : TextColor);
            card.Button.OverBorder = new SolidBrush(Color.Gold);
        }

        private void ShowDetails()
        {
            int defeats = MobAlmanac.GetDefeats(_player, _selected);
            bool isUnlocked = MobAlmanac.IsUnlocked(_player, _selected);

            _frames = LoadFrames(_selected);
            _time = 0;
            _portraitImage = CreateImage(_frames[0], new Point(_portrait.Width.Value, PortraitHeight - 8), 3);
            _portraitImage.Color = GetTint(isUnlocked);
            _portrait.Widgets.Clear();
            _portrait.Widgets.Add(_portraitImage);
            _portrait.Background = new SolidBrush(isUnlocked ? GetBackdrop(_selected.Spawn?.Biome) : UnknownCardColor);
            // The name of what the player never defeated is also a secret
            _name.Text = defeats > 0 ? _selected.Name : "???";

            _text.Widgets.Clear();
            _paper.ScrollPosition = Point.Zero;
            if (!isUnlocked)
            {
                int needed = MobAlmanac.GetDefeatsNeeded(_selected);
                AddText(_selected.IsBoss ? "Defeat this boss to learn all about it." : $"Defeat {needed - defeats} more to learn all about it.", TextColor);
                AddText($"Defeated: {defeats} of {needed}", AccentColor);
                return;
            }

            var details = MobDetails.For(_selected, Global.ReferenceItems, _shown.Difficulty, _player.Age);
            if (_selected.Description != null) AddText(_selected.Description, FadedTextColor);
            foreach (string stat in details.Stats) AddText(stat, TextColor);
            AddText($"Drops ({_shown.Difficulty.ToString().ToLowerInvariant()} difficulty)", AccentColor);
            foreach (var drop in details.Drops) _text.Widgets.Add(CreateDropRow(drop));
            AddText("Its health and attack grow with your level and the depth.", FadedTextColor);
        }

        private void AddText(string text, Color color) => _text.Widgets.Add(new Label { Text = text, TextColor = color, Wrap = true, Width = TextWidth });

        private static Widget CreateDropRow(MobDetails.Drop drop)
        {
            var name = new HorizontalStackPanel { Spacing = 6 };
            name.Widgets.Add(new Image { Renderable = ItemIcons.Get(drop.Item), Width = DropIconSize, Height = DropIconSize, VerticalAlignment = VerticalAlignment.Center });
            name.Widgets.Add(new Label { Text = drop.Name, TextColor = drop.NeededAge == null ? TextColor : FadedTextColor, VerticalAlignment = VerticalAlignment.Center });

            var row = new Panel { Width = TextWidth };
            row.Widgets.Add(name);
            row.Widgets.Add(new Label
            {
                Text = drop.NeededAge == null ? drop.Chance : $"{drop.Chance}, {drop.NeededAge} Age",
                TextColor = drop.NeededAge == null ? AccentColor : FadedTextColor,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            });
            return row;
        }

        /// <summary>The frames of a mob while it moves or, for those that hop, while it rests. Bats would hang upside down otherwise.</summary>
        private TextureRegion[] LoadFrames(ReferenceMob mob)
        {
            bool rests = mob.IdleFrames > 1 || mob.WalkFrames <= 1;
            var texture = _content.Load<Texture2D>($"Entities/{mob.Name}/{(rests ? mob.Name : "Walk")}");
            int count = Math.Max(1, rests ? mob.IdleFrames : mob.WalkFrames);
            int width = texture.Width / count;
            return Enumerable.Range(0, count).Select(i => new TextureRegion(texture, new Rectangle(i * width, 0, width, texture.Height))).ToArray();
        }

        /// <summary>A sprite in the middle of an area, enlarged a whole number of times to keep its pixels even, or reduced if it doesn't fit.</summary>
        private static Image CreateImage(TextureRegion frame, Point area, int maxScale)
        {
            var size = new Point(frame.Bounds.Width, frame.Bounds.Height);
            int scale = Math.Min(maxScale, Math.Min(area.X / size.X, area.Y / size.Y));
            var shown = scale >= 1 ? new Point(size.X * scale, size.Y * scale) : WindowLayout.FitInside(area, size).Size;
            return new Image
            {
                Renderable = frame,
                Width = shown.X,
                Height = shown.Y,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static Color GetTint(bool isUnlocked) => isUnlocked ? Color.White : new Color(0, 0, 0, 200);

        /// <summary>The color behind the portrait, after the place where the mob lives.</summary>
        private static string GetBackdrop(Biome? biome) => biome switch
        {
            Biome.Desert => "#d9b565",
            Biome.TundraForest => "#a9cfe0",
            Biome.DarkForest => "#2f5a24",
            Biome.Fungal => "#3d4f86",
            Biome.Void => "#6a4c8c",
            Biome.Geode => "#8f6fb0",
            Biome.Underworld => "#7a3322",
            Biome.Dungeon => "#2c4e5c",
            _ => "#4f9a3c"
        };
    }
}
