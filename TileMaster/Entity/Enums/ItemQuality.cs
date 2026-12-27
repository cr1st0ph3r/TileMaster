namespace TileMaster.Entity.Enums
{
    /// <summary>How special an item is. It gives the color of its name, see <see cref="UI.CommonComponents.GetNameColor"/>.</summary>
    public enum ItemQuality
    {
        Normal = 0,
        /// <summary>Has a special attribute that normal items don't, like more damage against some mobs.</summary>
        Magical = 1
    }
}
