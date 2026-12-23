using Myra.Graphics2D.UI;
using System.Linq;
using TileMaster.Entity.Tiles;

namespace TileMaster.UI
{
    public class ItemButton : Button
    {
        public int Index { get; set; }
        public System.Collections.Generic.Dictionary<int, InventoryItem> SourceInventory { get; set; }

        private static ItemButton _hovered;

        /// <summary>The slot under the cursor, or null. A slot whose window was closed or rebuilt doesn't count.</summary>
        public static ItemButton Hovered => _hovered is { Desktop: not null, IsMouseInside: true } ? _hovered : null;

        /// <summary>The item in the slot, or null if it is empty.</summary>
        public Entity.Item Item =>
            SourceInventory != null && SourceInventory.TryGetValue(Index, out var stack) && stack?.Quantity > 0 ? stack.Item : null;

        public ItemButton()
        {
            MouseEntered += (sender, args) => _hovered = this;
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
