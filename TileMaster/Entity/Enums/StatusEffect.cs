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
        VoidFlames = 10,
        /// <summary>From meals, see <see cref="Model.Potion.IsMeal"/>. Only that of the last one counts.</summary>
        WellFed = 11,
        Hearty = 12,
        Feasted = 13,
        /// <summary>From the angler potion: fish bite as if the bait was better.</summary>
        Angling = 14,
        Thorns = 15,
        Calm = 16,
        Clarity = 17,
        /// <summary>From the hunter potion: enemies give off light.</summary>
        Hunter = 18,
        /// <summary>From stings and bites. Water doesn't help, but it never kills on its own.</summary>
        Poisoned = 19,
        /// <summary>From lightning, see <see cref="Model.StatusEffectRules.IsElectric"/>.</summary>
        Shocked = 20,
        /// <summary>From being near a dreamcatcher, see <see cref="Map.Map.IsNearDreamcatcher"/>.</summary>
        Dreamless = 21
    }
}
