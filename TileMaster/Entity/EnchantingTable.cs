using System.Collections.Generic;
using TileMaster.Entity.Tiles;
using TileMaster.Model;

namespace TileMaster.Entity
{
    /// <summary>
    /// What the player has put in an enchanting table: a piece of gear and a scroll. It only stays there while the window is
    /// open, and then goes back to the player, see <see cref="Manager.PlayerActions.ReturnEnchantingItems"/>.
    /// </summary>
    public class EnchantingTable
    {
        public const int GearSlot = 0;
        public const int ScrollSlot = 1;

        public Dictionary<int, InventoryItem> Slots { get; } = new Dictionary<int, InventoryItem> { [GearSlot] = null, [ScrollSlot] = null };

        public InventoryItem Gear => Slots[GearSlot];
        public InventoryItem Scroll => Slots[ScrollSlot];

        /// <summary>Whether something can be put in a slot.</summary>
        public static bool Takes(int slot, Item item) => slot == GearSlot ? EnchantmentRules.CanEnchant(item) : item.Enchantment != null;

        /// <summary>Whether the scroll can be used on the gear. Not if it already has the same enchantment, which would waste the scroll.</summary>
        public bool CanEnchant => Gear != null && Scroll?.Item.Enchantment is Enums.Enchantment enchantment
            && EnchantmentRules.For(enchantment).Fits(Gear.Item) && Gear.Enchantment != enchantment;

        /// <summary>Uses up the scroll to enchant the gear. The enchantment it had is lost.</summary>
        /// <returns>False if that is not possible, see <see cref="CanEnchant"/>.</returns>
        public bool Enchant()
        {
            if (!CanEnchant) return false;

            Gear.Enchantment = Scroll.Item.Enchantment;
            Scroll.Quantity--;
            if (Scroll.Quantity <= 0) Slots[ScrollSlot] = null;
            return true;
        }
    }
}
