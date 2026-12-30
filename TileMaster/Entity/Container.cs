using System;
using System.Collections.Generic;
using TileMaster.Entity.Tiles;

namespace TileMaster.Entity
{
    public class Container
    {
        public Guid Id { get; set; }
        public Dictionary<int, InventoryItem> Items { get; set; }

        public Container()
        {
            Id = Guid.NewGuid();
            Items = new Dictionary<int, InventoryItem>(40);
            for (int i = 0; i < 40; i++)
            {
                Items[i] = null;
            }
        }

        /// <summary>Puts a stack of the player in here: in the stacks of the same item first, then in empty slots. What doesn't fit stays where it was.</summary>
        /// <param name="source">The action bar or the inventory of the player.</param>
        /// <param name="index">The slot of the stack in it.</param>
        public void Store(Dictionary<int, InventoryItem> source, int index)
        {
            var stack = source.GetValueOrDefault(index);
            if (stack?.Item == null) return;

            foreach (bool useEmpty in new[] { false, true })
            {
                stack.Quantity = Player.AddTo(Items, Items.Count, stack.Item, stack.Quantity, useEmpty, enchantment: stack.Enchantment);
            }
            if (stack.Quantity <= 0) source[index] = null;
        }
    }
}
