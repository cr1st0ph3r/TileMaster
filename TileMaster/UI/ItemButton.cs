using Myra;
using Myra.Graphics2D.UI;
using System.Linq;
using TileMaster.Entity.Tiles;

namespace TileMaster.UI
{
    /// <summary>A slot with an item. Left click selects or moves the item, and right click uses it, in every window.</summary>
    public class ItemButton : Button
    {
        public int Index { get; set; }
        public System.Collections.Generic.Dictionary<int, InventoryItem> SourceInventory { get; set; }

        /// <summary>Whether a right click uses the item. Not in stations, where it moves a part of the stack.</summary>
        public bool UsesOnRightClick { get; set; } = true;

        private static ItemButton _hovered;

        /// <summary>The slot under the cursor, or null. A slot whose window was closed or rebuilt doesn't count.</summary>
        public static ItemButton Hovered => _hovered is { Desktop: not null, IsMouseInside: true } ? _hovered : null;

        /// <summary>The item in the slot, or null if it is empty.</summary>
        public Entity.Item Item => Stack?.Item;

        /// <summary>The stack in the slot, or null if it is empty.</summary>
        public InventoryItem Stack =>
            SourceInventory != null && SourceInventory.TryGetValue(Index, out var stack) && stack?.Quantity > 0 ? stack : null;

        public ItemButton()
        {
            MouseEntered += (sender, args) => _hovered = this;
        }

        /// <summary>Buttons react to any button of the mouse, so a right click would also pick up the item.</summary>
        public override void OnTouchDown()
        {
            var mouse = MyraEnvironment.MouseInfoGetter();
            if (mouse.IsLeftButtonDown || !(mouse.IsRightButtonDown || mouse.IsMiddleButtonDown)) base.OnTouchDown();
        }

        public void RefreshSlot()
        {
            var panel = Content as Panel;
            if (panel == null) return;

            var image = panel.Widgets.FirstOrDefault(x => x.Id == "Image") as Image;
            var label = panel.Widgets.FirstOrDefault(x => x.Id == "Label") as Label;

            if (SourceInventory != null && SourceInventory.ContainsKey(Index) && SourceInventory[Index] != null)
            {
                var invItem = SourceInventory[Index];
                if(invItem.Quantity < 1)
                {
                    label.Visible = false;
                    image.Visible = false;                                      
                }
                else
                {
                    if (image != null)
                    {
                        image.Renderable = ItemIcons.Get(invItem.Item);
                        image.Visible = true;
                    }
                    if (label != null)
                    {
                        label.Text = invItem.Quantity.ToString();
                        label.TextColor = invItem.Enchantment == null ? Microsoft.Xna.Framework.Color.White : CommonComponents.EnchantedColor;
                        label.Visible = true;
                    }
                }
              
            }
            else
            {
                if (image != null) image.Visible = false;
                if (label != null) label.Visible = false;
            }
        }
    }
}
