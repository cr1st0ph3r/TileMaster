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
        Enchanting = 4
    }
}
