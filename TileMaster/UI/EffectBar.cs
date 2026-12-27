using Microsoft.Xna.Framework;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>Shows an icon for each status effect of the player, with the time left below, above the health bar. Hidden without any.</summary>
    public class EffectBar : Panel
    {
        // A row of effects fits in the space that the windows leave free around the player. More go in another one above
        private const int MaxPerRow = 6;
        private const int BoxWidth = 32;
        private const int BoxHeight = 42;
        private const int BoxGap = 1;
        private const int IconSize = 22;
        private const int Gap = 4;

        private const string GoodColor = "#2e6b4a";
        private const string HarmfulColor = "#7d2f3a";

        private readonly Dictionary<StatusEffect, Label> _labels = new Dictionary<StatusEffect, Label>();

        public EffectBar()
        {
            Visible = false;
            UpdateLayout();
        }

        /// <summary>How wide it is with some effects.</summary>
        public static int GetWidth(int effects) => Math.Max(0, Math.Min(effects, MaxPerRow) * (BoxWidth + BoxGap) - BoxGap);

        /// <summary>How high it is with some effects.</summary>
        public static int GetHeight(int effects) => GetRows(effects) * (BoxHeight + BoxGap) - BoxGap;

        private static int GetRows(int effects) => Math.Max(1, (effects + MaxPerRow - 1) / MaxPerRow);

        /// <summary>The place of a box in the bar. The rows are filled from the bottom up, so the first one never moves.</summary>
        public static Point GetBoxPosition(int index, int effects) => new Point(
            index % MaxPerRow * (BoxWidth + BoxGap),
            (GetRows(effects) - 1 - index / MaxPerRow) * (BoxHeight + BoxGap));

        /// <summary>Call after the size of the screen changes.</summary>
        public void UpdateLayout()
        {
            Width = GetWidth(_labels.Count);
            Height = GetHeight(_labels.Count);
            Left = Global.WindowWidth / 2 - GetWidth(_labels.Count) / 2;
            Top = Global.WindowHeight - WindowLayout.BottomBarsHeight - Gap - GetHeight(_labels.Count);
        }

        public void SetEffects(IReadOnlyDictionary<StatusEffect, float> effects)
        {
            // Called every frame, but the boxes only change when an effect starts or ends, and the text once per second
            if (effects.Count != _labels.Count || !effects.Keys.All(_labels.ContainsKey)) CreateBoxes(effects.Keys.ToList());
            foreach (var (effect, seconds) in effects)
            {
                string text = FormatTime(seconds);
                if (_labels[effect].Text != text) _labels[effect].Text = text;
            }
        }

        /// <summary>Rounded up, so it never shows 0. In minutes from one minute on, e.g. "2:05".</summary>
        public static string FormatTime(float seconds)
        {
            int whole = (int)MathF.Ceiling(seconds);
            return whole < 60 ? whole.ToString() : $"{whole / 60}:{whole % 60:00}";
        }

        private void CreateBoxes(IReadOnlyCollection<StatusEffect> effects)
        {
            Widgets.Clear();
            _labels.Clear();
            // In the order of the enum, so they don't trade places when one starts over
            foreach (var effect in effects.Order())
            {
                var rules = StatusEffectRules.For(effect);
                var position = GetBoxPosition(_labels.Count, effects.Count);
                var box = new Panel
                {
                    Left = position.X,
                    Top = position.Y,
                    Width = BoxWidth,
                    Height = BoxHeight,
                    Background = new SolidBrush(rules.IsHarmful ? HarmfulColor : GoodColor)
                };
                var label = new Label { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom };
                box.Widgets.Add(new Image
                {
                    Renderable = ItemIcons.Get(rules.Icon),
                    Width = IconSize,
                    Height = IconSize,
                    Top = 1,
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                box.Widgets.Add(label);
                Widgets.Add(box);
                _labels.Add(effect, label);
            }
            Visible = _labels.Count > 0;
            UpdateLayout();
        }
    }
}
