using Microsoft.Xna.Framework.Input;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using TileMaster.Entity;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;

namespace TileMaster.UI
{
    /// <summary>
    /// Shows a <see cref="ProcessingStation"/>: what goes in, how far the current craft is, and what came out.
    /// Left click moves whole stacks. Right click puts in one item, or takes half with an empty hand.
    /// </summary>
    public class StationWindow : Window
    {
        private const int SlotSize = 40;
        private const int SlotSpacing = 10;

        private readonly List<(ItemButton Button, ItemSlot Slot)> _slots = new List<(ItemButton Button, ItemSlot Slot)>();
        private StationManager _stations;
        private ProcessingStation _station;
        private HorizontalProgressBar _progress;

        public StationWindow()
        {
            Visible = false;
            Closed += (sender, args) =>
            {
                Visible = false;
                _station = null;
            };
        }

        public bool IsShowing(ProcessingStation station) => Visible && _station == station;

        public void Build(Player player, StationManager stations, ProcessingStation station, string title)
        {
            _stations = stations;
            _station = station;
            _slots.Clear();

            _progress = new HorizontalProgressBar
            {
                Width = 100,
                Height = 14,
                Minimum = 0,
                Maximum = 100,
                VerticalAlignment = VerticalAlignment.Center
            };

            var row = new HorizontalStackPanel
            {
                Spacing = 15,
                Padding = new Thickness(15),
                Background = new SolidBrush(CommonComponents.PanelColor)
            };
            row.Widgets.Add(CreateSlots(player, station.Inputs, takeOnly: false));
            row.Widgets.Add(_progress);
            row.Widgets.Add(CreateSlots(player, station.Outputs, takeOnly: true));

            Title = title;
            Content = row;
        }

        private Widget CreateSlots(Player player, Dictionary<int, InventoryItem> inventory, bool takeOnly)
        {
            var slots = new HorizontalStackPanel { Spacing = SlotSpacing };
            foreach (int index in inventory.Keys)
            {
                var panel = new Panel();
                panel.Widgets.Add(new Image { Id = "Image", Visible = false });
                panel.Widgets.Add(new Label
                {
                    Id = "Label",
                    Visible = false,
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                var button = new ItemButton
                {
                    Index = index,
                    SourceInventory = inventory,
                    UsesOnRightClick = false,
                    Width = SlotSize,
                    Height = SlotSize,
                    Padding = new Thickness(5, 5),
                    Background = new SolidBrush(CommonComponents.ActionBarButtonColor),
                    Content = panel
                };
                var slot = new ItemSlot(player, inventory, index, takeOnly);
                button.Click += (sender, args) => slot.MoveStack();
                _slots.Add((button, slot));
                slots.Widgets.Add(button);
            }
            return slots;
        }

        /// <summary>Call every frame: the station works on its own while the window is open.</summary>
        public void Update(MouseState mouse, MouseState previousMouse)
        {
            if (!Visible || _station == null) return;
            if (_stations.Get(_station.Id) != _station)
            {
                // It was removed from the world
                Close();
                return;
            }

            bool rightClick = mouse.RightButton == ButtonState.Pressed && previousMouse.RightButton == ButtonState.Released;
            foreach (var (button, slot) in _slots)
            {
                if (rightClick && button.IsMouseInside) slot.MovePart();
                button.RefreshSlot();
            }
            _progress.Value = (float)(_station.Progress * 100);
        }
    }
}
