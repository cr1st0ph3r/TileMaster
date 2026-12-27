using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What a status effect does to the player while it lasts. Without anything else it does nothing on its own.</summary>
    /// <param name="Icon">Name of the file of its icon, see <see cref="UI.ItemIcons"/>.</param>
    public sealed record StatusEffectRules(string Icon)
    {
        /// <summary>Whether it is bad for the player, a debuff.</summary>
        public bool IsHarmful { get; private init; }

        /// <summary>Multiplies how fast the player walks.</summary>
        public float SpeedFactor { get; private init; } = 1f;

        /// <summary>Multiplies how high the player jumps.</summary>
        public float JumpHeightFactor { get; private init; } = 1f;

        /// <summary>Added to that of what the player wears.</summary>
        public int Defense { get; private init; }

        /// <summary>Whether lava does nothing to the player.</summary>
        public bool StopsLava { get; private init; }

        /// <summary>The light that the player gives off, as an item with only that, or null for none.</summary>
        public Item Light { get; private init; }

        /// <summary>How many tiles around the player the ores glow, see <see cref="OreGlow"/>. 0 for not at all.</summary>
        public int OreGlowRadius { get; private init; }

        /// <summary>Multiplies the colors of the player.</summary>
        public Color Tint { get; private init; } = Color.White;

        private static readonly Dictionary<StatusEffect, StatusEffectRules> Rules = new Dictionary<StatusEffect, StatusEffectRules>
        {
            // Half the height and not half the takeoff speed, which would leave a quarter of the height
            [StatusEffect.Frozen] = new StatusEffectRules("UIIce") { IsHarmful = true, SpeedFactor = 0.5f, JumpHeightFactor = 0.5f, Tint = new Color(120, 190, 255) },
            [StatusEffect.Swiftness] = new StatusEffectRules("UISwiftnessPotion") { SpeedFactor = 1.25f },
            [StatusEffect.Ironskin] = new StatusEffectRules("UIIronskinPotion") { Defense = 4 },
            [StatusEffect.Glow] = new StatusEffectRules("UIGlowPotion")
            {
                Light = new Item { Name = "Glow", IsLightSource = true, LightColor = new Color(255, 250, 214), LightIntensity = 1f }
            },
            [StatusEffect.LavaWard] = new StatusEffectRules("UILavaWardPotion") { StopsLava = true },
            [StatusEffect.Spelunker] = new StatusEffectRules("UISpelunkerPotion") { OreGlowRadius = 20 },
            [StatusEffect.HealingCooldown] = new StatusEffectRules("UIHealingCooldown") { IsHarmful = true }
        };

        public static StatusEffectRules For(StatusEffect effect) => Rules[effect];
    }
}
