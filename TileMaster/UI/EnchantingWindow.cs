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
    /// <summary>Enchants gear: it has a slot for the gear and one for the scroll, and says what will happen. It has the size and the place of a <see cref="StationWindow"/>.</summary>
    public class EnchantingWindow : Window
    {
        private const int SlotSize = 40;

        private readonly List<ItemButton> _slots = new List<ItemButton>();
        private readonly Label _message = new Label();
        private Button _enchantButton;
        private Player _player;

        public EnchantingWindow()
        {
            // The window of the recipes has the name of the table
            Title = "Enchant";
            Visible = false;
            Width = WindowLayout.StationWidth;
            Closed += (sender, args) => Visible = false;
        }

        public void Build(Player player)
        {
            _player = player;
            _slots.Clear();

            var row = new HorizontalStackPanel { Spacing = 10 };
            row.Widgets.Add(CreateSlot(player, EnchantingTable.GearSlot, "UISlotChest"));
            row.Widgets.Add(CreateSlot(player, EnchantingTable.ScrollSlot, "UISlotScroll"));

            _enchantButton = new Button
            {
                Content = new Label { Text = "Enchant", HorizontalAlignment = HorizontalAlignment.Center },
                Width = 100,
                VerticalAlignment = VerticalAlignment.Center
            };
            _enchantButton.Click += (sender, args) =>
            {
                player.Enchanting.Enchant();
                Update();
            };
            row.Widgets.Add(_enchantButton);

            var content = new VerticalStackPanel
            {
                // Not higher than WindowLayout.StationHeight
                Spacing = 2,
                Padding = new Thickness(8, 2),
                Background = new SolidBrush(CommonComponents.PanelColor)
            };
            content.Widgets.Add(row);
            content.Widgets.Add(_message);

            Content = content;
            Update();
        }

        private ItemButton CreateSlot(Player player, int index, string outline)
        {
            var panel = new Panel();
            panel.Widgets.Add(new Image { Id = "Outline", Renderable = ItemIcons.Get(outline) });
            panel.Widgets.Add(new Image { Id = "Image", Visible = false });

            var button = new ItemButton
            {
                Index = index,
                SourceInventory = player.Enchanting.Slots,
                UsesOnRightClick = false,
                Width = SlotSize,
                Height = SlotSize,
                Padding = new Thickness(5, 5),
                Background = new SolidBrush(CommonComponents.ActionBarButtonColor),
                Content = panel
            };
            var slot = new ItemSlot(player, player.Enchanting.Slots, index, Takes: item => EnchantingTable.Takes(index, item));
            button.Click += (sender, args) => slot.MoveStack();
            _slots.Add(button);
            return button;
        }

        /// <summary>Call every frame.</summary>
        public void Update()
        {
            foreach (var button in _slots)
            {
                button.RefreshSlot();
                ((Panel)button.Content).Widgets[0].Visible = button.Item == null;
            }
            _enchantButton.Enabled = _player.Enchanting.CanEnchant;
            _message.Text = GetMessage(_player.Enchanting);
            _message.TextColor = _player.Enchanting.CanEnchant ? CommonComponents.EnchantedColor : Color.White;
        }

        /// <summary>What enchanting would do now, or what is missing for it. Fits in one line.</summary>
        public static string GetMessage(EnchantingTable table)
        {
            if (table.Gear == null && table.Scroll == null) return "Put in some gear and a scroll";
            if (table.Scroll?.Item.Enchantment is not Enchantment enchantment) return "Put in a scroll";

            var rules = EnchantmentRules.For(enchantment);
            if (table.Gear == null || !rules.Fits(table.Gear.Item)) return $"{rules.Name} is for {ItemDetails.GetGearName(rules.Slot)}";
            if (table.Gear.Enchantment == enchantment) return $"It already has {rules.Name}";
            return table.Gear.Enchantment is Enchantment old ? $"{rules.Name} will replace {EnchantmentRules.For(old).Name}" : $"Adds {rules.Name}";
        }
    }
}
