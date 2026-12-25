using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System.Collections.Generic;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.UI
{
    /// <summary>Shows what the player wears. Empty slots have the outline of what goes in them.</summary>
    public class EquipmentWindow : Window
    {
        private const int SlotSize = 40;
        private const int SlotSpacing = 10;
        private const int Columns = 2;

        private readonly List<(ItemButton Button, Image Outline)> _slots = new List<(ItemButton Button, Image Outline)>();

        public EquipmentWindow()
        {
            // A longer title would make the window wider than its slots, and than WindowLayout.EquipmentWidth
            Title = "Gear";
        }

        public void Build(Player player)
        {
            _slots.Clear();
            int rows = (Player.EquipmentSlots.Count + Columns - 1) / Columns;
            var slots = new Panel
            {
                Width = Columns * (SlotSize + SlotSpacing) + SlotSpacing,
                Height = rows * (SlotSize + SlotSpacing) + SlotSpacing,
                Background = new SolidBrush(CommonComponents.PanelColor)
            };

            for (int i = 0; i < Player.EquipmentSlots.Count; i++)
            {
                var type = Player.EquipmentSlots[i];
                // Down the first column, then the second
                var button = CreateSlot(player, i, type);
                button.Left = SlotSpacing + i / rows * (SlotSize + SlotSpacing);
                button.Top = SlotSpacing + i % rows * (SlotSize + SlotSpacing);
                slots.Widgets.Add(button);
            }
            Content = slots;
            Update();
        }

        private ItemButton CreateSlot(Player player, int index, EquipmentType type)
        {
            var outline = new Image { Renderable = ItemIcons.Get("UISlot" + type) };
            // No label: there is never more than one
            var panel = new Panel();
            panel.Widgets.Add(outline);
            panel.Widgets.Add(new Image { Id = "Image", Visible = false });

            var button = new ItemButton
            {
                Index = index,
                SourceInventory = player.Equipment,
                Width = SlotSize,
                Height = SlotSize,
                Padding = new Thickness(5, 5),
                Background = new SolidBrush(CommonComponents.ActionBarButtonColor),
                Content = panel
            };
            var slot = new ItemSlot(player, player.Equipment, index, Wears: type);
            button.Click += (sender, args) => slot.MoveStack();
            _slots.Add((button, outline));
            return button;
        }

        /// <summary>Call every frame.</summary>
        public void Update()
        {
            foreach (var (button, outline) in _slots)
            {
                button.RefreshSlot();
                outline.Visible = button.Item == null;
            }
        }
    }
}
