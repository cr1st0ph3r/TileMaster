using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using TileMaster.Entity;
using TileMaster.Manager;

namespace TileMaster.UI
{
    public partial class ContainerInventoryWindow : Window
    {
        public Panel InventoryPanel;
        private Entity.Container _container;
        private Player _player;
        private ContainerManager _containers;

        public ContainerInventoryWindow()
        {
            this.Closed += (sender, args) =>
            {
                Console.WriteLine("Window has been closed!");
                this.Visible = false;
            };

            var takeAllButton = new Button
            {
                Content = new Label { Text = "Take all" },
                Padding = new Thickness(6, 0),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            takeAllButton.Click += (sender, args) => TakeAll();
            TitlePanel.Widgets.Insert(TitlePanel.Widgets.IndexOf(CloseButton), takeAllButton);
        }

        /// <summary>Call every frame. Closes the window once its container is gone, or items put in it would be lost.</summary>
        public void Update()
        {
            if (Visible && _container != null && _containers.GetContainer(_container.Id) != _container) Close();
        }

        public void BuildInventory(ContainerManager containers, Entity.Container container, string title, Player player)
        {
            _containers = containers;
            _player = player;
            _container = container;
            var items = container.Items;
            InventoryPanel = new Panel();
            // Default chest size is 40 (4 rows of 10)
            int rows = 4;
            int calculatedHeight = rows * 50 + 10;
            
            InventoryPanel.Height = calculatedHeight;
            InventoryPanel.Width = 510;
            InventoryPanel.Background = new SolidBrush(CommonComponents.PanelColor);

            int buttonWidthHeight = 40;
            for (int j = 0; j < rows; j++)
            {
                for (int i = 0; i < 10; i++)
                {
                    int index = j * 10 + i;
                    var butt = new ItemButton();
                    butt.Id = "ContainerButton" + index;
                    var panel = new Panel();
                    var image = new Image();
                    image.Id = "Image";
                    panel.Widgets.Add(image);

                    if (items.ContainsKey(index) && items[index] != null)
                    {
                        var label = new Label();
                        label.Text = items[index].Quantity.ToString();
                        label.TextAlign = FontStashSharp.RichText.TextHorizontalAlignment.Center;
                        label.VerticalAlignment = VerticalAlignment.Center;
                        label.HorizontalAlignment = HorizontalAlignment.Center;
                        label.Id = "Label";
                        panel.Widgets.Add(label);
                        image.Renderable = ItemIcons.Get(items[index].Item);
                    }
                    else
                    {
                        var label = new Label();
                        label.Id = "Label";
                        label.Visible = false;
                        panel.Widgets.Add(label);
                        image.Visible = false;
                    }

                    butt.Index = index;
                    butt.SourceInventory = items;
                    butt.Click += containerItem_Click;

                    butt.Width = buttonWidthHeight;
                    butt.Background = new SolidBrush(CommonComponents.ActionBarButtonColor);

                    butt.Height = buttonWidthHeight;
                    butt.Top = 10 + (j * 50);
                    butt.Left = 10 + (i * 50);
                    butt.Content = panel;
                    butt.Padding = new Thickness(5, 5);
                    butt.Background = new SolidBrush(CommonComponents.ActionBarButtonColor);

                    InventoryPanel.Widgets.Add(butt);
                }
            }

            Title = title;
            Content = InventoryPanel;
        }

        #region Handlers
        public override void Close()
        {
            base.Close();
        }

        private void TakeAll()
        {
            if (_container == null) return;

            _player.TakeAll(_container);
            RefreshSlots();
        }

        /// <summary>Moves the stack of a clicked slot of the player into the container, if it is open and shift is held.</summary>
        /// <returns>False if it is a normal click.</returns>
        public bool TryQuickStore(ItemButton button)
        {
            if (!Visible || _container == null || !IsQuickMove(button)) return false;

            _container.Store(button.SourceInventory, button.Index);
            button.RefreshSlot();
            RefreshSlots();
            return true;
        }

        /// <summary>Whether a click moves the stack to the other side. With an item in the hand it is a normal click, to put that down.</summary>
        private bool IsQuickMove(ItemButton button)
        {
            var keyboard = Keyboard.GetState();
            return _player.CursorItem == null && button.Item != null
                && (keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift));
        }

        private void RefreshSlots()
        {
            foreach (var widget in InventoryPanel.Widgets)
            {
                if (widget is ItemButton button) button.RefreshSlot();
            }
        }

        private void containerItem_Click(object sender, System.EventArgs e)
        {
            var butt = sender as ItemButton;
            if (butt == null) return;

            if (IsQuickMove(butt))
            {
                _player.TakeFrom(_container, butt.Index);
                butt.RefreshSlot();
                return;
            }

            var inventory = butt.SourceInventory;
            int index = butt.Index;

            var heldItem = _player.CursorItem;
            var slotItem = inventory.ContainsKey(index) ? inventory[index] : null;

            if (heldItem == null && slotItem != null)
            {
                _player.CursorItem = slotItem;
                inventory[index] = null;
            }
            else if (heldItem != null)
            {
                if (slotItem == null)
                {
                    inventory[index] = heldItem;
                    _player.CursorItem = null;
                }
                else
                {
                    if (heldItem.ItemId == slotItem.ItemId)
                    {
                        slotItem.Quantity += heldItem.Quantity;
                        _player.CursorItem = null;
                    }
                    else
                    {
                        inventory[index] = heldItem;
                        _player.CursorItem = slotItem;
                    }
                }
            }

            butt.RefreshSlot();
        }

        #endregion
    }
}