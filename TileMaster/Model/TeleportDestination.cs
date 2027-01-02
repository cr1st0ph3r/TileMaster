namespace TileMaster.Model
{
    /// <summary>Where a <see cref="Potion"/> can take the player.</summary>
    public enum TeleportDestination
    {
        /// <summary>Any place of the world where the player can stand, see <see cref="Manager.TeleportFinder"/>.</summary>
        Random,

        /// <summary>The start of the world, see <see cref="Map.Map.SpawnPoint"/>.</summary>
        SpawnPoint
    }
}
