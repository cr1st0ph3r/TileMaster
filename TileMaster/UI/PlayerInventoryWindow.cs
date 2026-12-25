using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using TileMaster.Entity;

namespace TileMaster.UI
{
    public partial class PlayerInventoryWindow : Window
    {
        private Entity.Player _player;
        public Panel InventoryPanel;

        /// <summary>Gets each clicked slot first. Returns true if it handled the click.</summary>
        public Func<ItemButton, bool> QuickMove { get; set; }

        public PlayerInventoryWindow()
        {

        }

        public void BuildInventory(Player player)
        {
            _player = player;
            InventoryPanel = new Panel();
            int rows = Player.InventorySlots / 10;
            InventoryPanel.Height = rows * 50 + 10;
            InventoryPanel.Width = 510;
            InventoryPanel.Background = new SolidBrush(CommonComponents.PanelColor);


            int buttonWidthHeight = 40;
            for (int i = 0; i < 10; i++)
            {
                for (int j = 0; j < rows; j++)
                {
                    int index = i + (j * 10);
                    var butt = new ItemButton();
                    butt.Index = index;
                    butt.SourceInventory = player.Inventory;
                    butt.Click += inventoryItem_Click;

                    var panel = new Panel();
                    var image = new Image();
                    image.Id = "Image";
                    panel.Widgets.Add(image);

                    var label = new Label();
                    label.Id = "Label";
                    label.TextAlign = FontStashSharp.RichText.TextHorizontalAlignment.Center;
                    label.VerticalAlignment = VerticalAlignment.Center;
                    label.HorizontalAlignment = HorizontalAlignment.Center;
                    panel.Widgets.Add(label);

                    if (player.Inventory.ContainsKey(index) && player.Inventory[index] != null)
                    {
                        var invItem = player.Inventory[index];
                        label.Text = invItem.Quantity.ToString();
                        image.Renderable = ItemIcons.Get(invItem.Item);
                    }
                    else
                    {
                        image.Visible = false;
                        label.Visible = false;
                    }

                    butt.Width = buttonWidthHeight;
                    butt.Height = buttonWidthHeight;
                    butt.Top = 10 + (j * buttonWidthHeight) + ((j * buttonWidthHeight) / 4);
                    butt.Left = 10 + (i * buttonWidthHeight) + ((i * buttonWidthHeight) / 4);
                    butt.Content = panel;
                    butt.Padding = new Thickness(5, 5);
                    butt.Background = new SolidBrush(CommonComponents.ActionBarButtonColor);

                    InventoryPanel.Widgets.Add(butt);
                }
            }

            var label1 = new Label();
            label1.Text = "Inventory";
            label1.Top = -30;
            InventoryPanel.Widgets.Add(label1);

            Content = InventoryPanel;
        }

        /// <summary>Call every frame: picking up, crafting and shooting change the items without a click on their slot.</summary>
        public void Update()
        {
            // Not InventoryPanel, which can still be getting its slots: the inventory is built while the map loads, on another thread
            if (!Visible || Content is not Panel slots) return;

            foreach (var widget in slots.Widgets)
            {
                if (widget is ItemButton button) button.RefreshSlot();
            }
        }

        #region Handlers
        public override void Close()
        {
            MainPanel._openInventoryButton.IsPressed = false;
            base.Close();
        }

        private void inventoryItem_Click(object sender, System.EventArgs e)
        {
            var butt = sender as ItemButton;
            if (butt == null || QuickMove?.Invoke(butt) == true) return;

            var inventory = butt.SourceInventory;
            int index = butt.Index;

            var heldItem = _player.CursorItem;
            var slotItem = inventory.ContainsKey(index) ? inventory[index] : null;

            if (heldItem == null && slotItem != null)
            {
                // Pick up item
                _player.CursorItem = slotItem;
                inventory[index] = null;
            }
            else if (heldItem != null)
            {
                if (slotItem == null)
                {
                    // Drop item into empty slot
                    inventory[index] = heldItem;
                    _player.CursorItem = null;
                }
                else
                {
                    // Item Swap or Stacking
                    if (heldItem.ItemId == slotItem.ItemId)
                    {
                        slotItem.Quantity += heldItem.Quantity;
                        _player.CursorItem = null;
                    }
                    else
                    {
                        // Swap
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