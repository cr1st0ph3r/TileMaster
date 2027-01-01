namespace TileMaster.Entity.Enums
{
    /// <summary>What defeated enemies can leave for a player who is running low. It is used as soon as it gets to the player, and never goes into the inventory.</summary>
    public enum Orb
    {
        /// <summary>Gives health.</summary>
        Heart,
        /// <summary>Gives mana.</summary>
        ManaStar
    }
}
