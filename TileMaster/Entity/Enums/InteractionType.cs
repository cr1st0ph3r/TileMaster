namespace TileMaster.Entity.Enums
{
   public enum InteractionType
    {
        Crafting = 0,
        Container = 1,
        /// <summary>Turns items into others over time, see <see cref="ProcessingStation"/>.</summary>
        Processing = 2
    }
}
