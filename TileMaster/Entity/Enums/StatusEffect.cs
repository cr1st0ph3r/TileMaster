namespace TileMaster.Entity.Enums
{
    /// <summary>What helps or hinders the player for a while. Mobs only suffer those that hurt over time, like <see cref="Burning"/>, or change the speed, like <see cref="Frozen"/>. What each one does is in <see cref="Model.StatusEffectRules"/>.</summary>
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
        BrokenArmor = 7,
        /// <summary>From lava and fire arrows. Goes out in water and in the rain.</summary>
        Burning = 8,
        /// <summary>From being near a campfire, see <see cref="Map.Map.IsNearWarmth"/>.</summary>
        Warm = 9,
        /// <summary>From void arrows. The same as <see cref="Burning"/>, but hurts more.</summary>
        VoidFlames = 10
    }
}
