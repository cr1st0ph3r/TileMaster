namespace TileMaster.Entity.Enums
{
    /// <summary>What helps or hinders the player for a while. What each one does is in <see cref="Model.StatusEffectRules"/>.</summary>
    public enum StatusEffect
    {
        Frozen = 0,
        Swiftness = 1,
        Ironskin = 2,
        Glow = 3,
        LavaWard = 4,
        /// <summary>The time after a healing potion in which no other can be drunk.</summary>
        HealingCooldown = 5,
        Spelunker = 6,
        BrokenArmor = 7
    }
}
