using System;
using System.Collections.Generic;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.UI
{
    /// <summary>What clicking a slot does with the item in the hand of the player, <see cref="Entity.Player.CursorItem"/>.</summary>
    /// <param name="Player">Who clicks it.</param>
    /// <param name="Inventory">The items the slot belongs to.</param>
    /// <param name="Index">Its position in them.</param>
    /// <param name="TakeOnly">Whether items can only be taken out of it, like the output of a furnace.</param>
    /// <param name="Wears">For slots of what the player wears: the only kind of item that fits, one at a time.</param>
    /// <param name="Takes">For slots that only take some items, one at a time: which ones. Null for any.</param>
    public sealed record ItemSlot(Entity.Player Player, Dictionary<int, InventoryItem> Inventory, int Index, bool TakeOnly = false, EquipmentType? Wears = null, Func<Item, bool> Takes = null)
    {
        private bool TakesOne => Wears != null || Takes != null;

        private InventoryItem Slot
        {
            get => Inventory.GetValueOrDefault(Index);
            set => Inventory[Index] = value;
        }

        /// <summary>Takes, puts down, merges or swaps the whole stack in the hand of the player.</summary>
        public void MoveStack()
        {
            var held = Player.CursorItem;
            if (held != null && TakesOne)
            {
                PutOne(held);
            }
            else if (held == null || (TakeOnly && Slot == null))
            {
                Player.CursorItem = Slot ?? held;
                Slot = null;
            }
            else if (TakeOnly)
            {
                // More of what is in the hand can be taken along
                if (held.ItemId == Slot.ItemId) Transfer(Slot, held, Slot.Quantity);
                if (Slot.Quantity <= 0) Slot = null;
            }
            else if (Slot?.ItemId == held.ItemId && Slot.Enchantment == held.Enchantment)
            {
                Transfer(held, Slot, held.Quantity);
                if (held.Quantity <= 0) Player.CursorItem = null;
            }
            else
            {
                Player.CursorItem = Slot;
                Slot = held;
            }
        }

        /// <summary>Puts in one of the held items, taking out what was there. Does nothing if it doesn't fit, or if there is no hand free for the old one.</summary>
        private void PutOne(InventoryItem held)
        {
            if (Wears != null ? held.Item.EquipmentType != Wears : !Takes(held.Item)) return;

            if (held.Quantity == 1)
            {
                Player.CursorItem = Slot;
                Slot = held;
            }
            else if (Slot == null)
            {
                Slot = new InventoryItem(held.Item, 1);
                held.Quantity--;
            }
        }

        /// <summary>Puts down one of the held items or, with an empty hand, takes half of the stack.</summary>
        public void MovePart()
        {
            var held = Player.CursorItem;
            if (held == null)
            {
                if (Slot == null) return;
                if (Slot.Quantity == 1)
                {
                    // The same one, which can be enchanted
                    Player.CursorItem = Slot;
                    Slot = null;
                    return;
                }
                Player.CursorItem = new InventoryItem(Slot.Item, 0);
                Transfer(Slot, Player.CursorItem, (Slot.Quantity + 1) / 2);
                if (Slot.Quantity <= 0) Slot = null;
            }
            else if (TakesOne)
            {
                PutOne(held);
            }
            else if (!TakeOnly && Slot == null && held.Quantity == 1)
            {
                Slot = held;
                Player.CursorItem = null;
            }
            else if (!TakeOnly && (Slot == null || Slot.ItemId == held.ItemId))
            {
                Slot ??= new InventoryItem(held.Item, 0);
                Transfer(held, Slot, 1);
                if (held.Quantity <= 0) Player.CursorItem = null;
            }
        }

        /// <summary>Moves items between two stacks of the same kind, as many as fit.</summary>
        private static void Transfer(InventoryItem from, InventoryItem to, int quantity)
        {
            quantity = Math.Max(0, Math.Min(quantity, to.Item.StackSize - to.Quantity));
            from.Quantity -= quantity;
            to.Quantity += quantity;
        }
    }
}
