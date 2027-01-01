namespace TileMaster.Entity.Enums
{
   public enum MobType
    {
        /// <summary>Chases the player and hurts it on contact.</summary>
        Enemy = 0,
        /// <summary>Harmless. Only the player hurts it: enemies leave it alone.</summary>
        Critter = 1,
        /// <summary>Follows the player and attacks enemies, see <see cref="Companion"/>. Nothing hurts it, and it is not one of the mobs of <see cref="Manager.MobManager"/>.</summary>
        Companion = 2
    }
}
