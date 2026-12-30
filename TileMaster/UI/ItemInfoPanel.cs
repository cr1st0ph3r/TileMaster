using Microsoft.Xna.Framework;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>Shows the <see cref="ItemDetails"/> of the item under the cursor, over every window.</summary>
    public class ItemInfoPanel : VerticalStackPanel
    {
        private const int TextWidth = 240;
        /// <summary>Distance to the cursor, so that the panel doesn't cover the item.</summary>
        private const int CursorOffset = 18;

        private Item _item;
        private Enchantment? _enchantment;

        public ItemInfoPanel()
        {
            Visible = false;
            // Windows are at 0
            ZIndex = 1;
            Spacing = 4;
            HorizontalAlignment = HorizontalAlignment.Left;
            VerticalAlignment = VerticalAlignment.Top;
            Padding = new Thickness(10);
            Background = new SolidBrush(CommonComponents.PanelColor);
            Border = new SolidBrush(CommonComponents.BorderColor);
            BorderThickness = new Thickness(1);
        }

        // Never in the way of what is under it
        public override bool InputFallsThrough(Point localPos) => true;

        /// <summary>Shows the item next to the cursor, or hides the panel if there is none. Call every frame.</summary>
        /// <param name="enchantment">What it is enchanted with, or null.</param>
        public void Update(Item item, IReadOnlyList<Recipe> recipes, Point cursor, Point screenSize, Enchantment? enchantment = null)
        {
            Visible = item != null;
            if (item == null) return;

            if (_item != item || _enchantment != enchantment)
            {
                _item = item;
                _enchantment = enchantment;
                Build(item, ItemDetails.For(item, Global.ReferenceItems, recipes, enchantment));
            }

            var size = Measure(screenSize);
            Left = GetPosition(cursor.X, size.X, screenSize.X);
            Top = GetPosition(cursor.Y, size.Y, screenSize.Y);
        }

        /// <summary>After the cursor or, if it doesn't fit there, before it. Always starts inside the screen.</summary>
        public static int GetPosition(int cursor, int size, int screenSize)
        {
            int position = cursor + CursorOffset;
            if (position + size > screenSize) position = cursor - CursorOffset - size;
            return Math.Max(0, position);
        }

        private void Build(Item item, ItemDetails details)
        {
            Widgets.Clear();

            var names = new VerticalStackPanel();
            names.Widgets.Add(new Label { Text = details.Name, TextColor = _enchantment == null ? CommonComponents.GetNameColor(item.Quality) : CommonComponents.EnchantedColor });
            names.Widgets.Add(new Label { Text = details.Kind, TextColor = CommonComponents.BorderColor });

            var header = new HorizontalStackPanel { Spacing = 10 };
            header.Widgets.Add(new Image
            {
                Renderable = ItemIcons.Get(item),
                Width = 32,
                Height = 32,
                VerticalAlignment = VerticalAlignment.Center
            });
            header.Widgets.Add(names);
            Widgets.Add(header);

            foreach (string stat in details.Stats) AddText(stat, Color.White);
            if (details.Description != null) AddText(details.Description, Color.LightGray);
        }

        private void AddText(string text, Color color)
        {
            Widgets.Add(new Label { Text = text, TextColor = color, Wrap = true, Width = TextWidth });
        }
    }
}
