namespace TileMaster.Entity.Enums
{
   public enum InteractionType
    {
        Crafting = 0,
        Container = 1,
        /// <summary>Turns items into others over time, see <see cref="ProcessingStation"/>.</summary>
        Processing = 2,
        /// <summary>Opens and closes, see <see cref="Map.Map.ToggleDoor"/>.</summary>
        Door = 3,
        /// <summary>Makes scrolls like a crafting station, and enchants gear with them, see <see cref="EnchantingTable"/>.</summary>
        Enchanting = 4,
        /// <summary>Wakes the <see cref="Item.Boss"/> that sits on it, see <see cref="Manager.MobManager.Wake"/>.</summary>
        Throne = 5,
        /// <summary>Sends a signal through the wires in its tile, see <see cref="Manager.WiringManager.Pull"/>.</summary>
        Lever = 6
    }
}
