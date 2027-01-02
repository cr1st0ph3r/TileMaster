using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>What a status effect does to the player while it lasts. Mobs only get the light, the damage, the tint and the change of speed. Without anything else it does nothing on its own.</summary>
    /// <param name="icon">Name of the file of its icon, see <see cref="UI.ItemIcons"/>.</param>
    public sealed class StatusEffectRules(string icon) : Bonuses
    {
        public string Icon { get; } = icon;

        /// <summary>Whether it is bad for the player, a debuff.</summary>
        public bool IsHarmful { get; private init; }

        /// <summary>The light that who has it gives off, as an item with only that, or null for none.</summary>
        public Item Light { get; private init; }

        /// <summary>Health lost each second. Neither armor nor having just been hit helps.</summary>
        public int DamagePerSecond { get; private init; }

        /// <summary>Whether its <see cref="DamagePerSecond"/> never takes the last point of health.</summary>
        public bool LeavesAlive { get; private init; }

        /// <summary>For fires: the name of the texture of the flames over who has it, see <see cref="Manager.FlameManager"/>. Null for the rest.</summary>
        public string Flames { get; private init; }

        /// <summary>Whether it is a fire, which water and rain put out.</summary>
        public bool IsFire => Flames != null;

        /// <summary>Whether it is a shock. Who is wet always gets it, whatever the chance of the hit.</summary>
        public bool IsElectric { get; private init; }

        /// <summary>Whether it does something to mobs besides its light and its tint.</summary>
        public bool AffectsMobs => DamagePerSecond > 0 || SpeedFactor != 1f;

        /// <summary>Multiplies the colors of who has it.</summary>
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
            [StatusEffect.HealingCooldown] = new StatusEffectRules("UIHealingCooldown") { IsHarmful = true },
            [StatusEffect.BrokenArmor] = new StatusEffectRules("UIBrokenArmor") { IsHarmful = true, DefenseFactor = 0.5f },
            [StatusEffect.Burning] = new StatusEffectRules("UIBurning")
            {
                IsHarmful = true,
                DamagePerSecond = 4,
                Flames = "Flame",
                Light = new Item { Name = "Flames", IsLightSource = true, IsFlickeringLight = true, LightColor = Color.Orange, LightIntensity = 0.8f }
            },
            [StatusEffect.Warm] = new StatusEffectRules("UICampfire") { Regeneration = 2 },
            [StatusEffect.VoidFlames] = new StatusEffectRules("UIVoidFlames")
            {
                IsHarmful = true,
                DamagePerSecond = 8,
                Flames = "VoidFlame",
                Light = new Item { Name = "Void Flames", IsLightSource = true, IsFlickeringLight = true, LightColor = Color.MediumPurple, LightIntensity = 0.8f }
            },
            [StatusEffect.WellFed] = new StatusEffectRules("UICookedFish") { Regeneration = 1 },
            [StatusEffect.Hearty] = new StatusEffectRules("UIMushroomStew") { Regeneration = 2, Health = 20 },
            [StatusEffect.Feasted] = new StatusEffectRules("UIGoldenRoast") { Regeneration = 3, Health = 40, Damage = 3 },
            [StatusEffect.Angling] = new StatusEffectRules("UIAnglerPotion") { FishingPower = 25 },
            [StatusEffect.Thorns] = new StatusEffectRules("UIThornsPotion") { AttackerDamage = 6 },
            [StatusEffect.Calm] = new StatusEffectRules("UICalmPotion") { SpawnRateFactor = 0.5f },
            [StatusEffect.Clarity] = new StatusEffectRules("UIClarityPotion") { ManaRegeneration = 3, MagicDamage = 3 },
            [StatusEffect.Hunter] = new StatusEffectRules("UIHunterPotion") { RevealsEnemies = true },
            [StatusEffect.Poisoned] = new StatusEffectRules("UIPoisoned") { IsHarmful = true, DamagePerSecond = 2, LeavesAlive = true, Tint = new Color(170, 255, 120) },
            [StatusEffect.Shocked] = new StatusEffectRules("UIShocked") { IsHarmful = true, IsElectric = true, SpeedFactor = 0.4f, JumpHeightFactor = 0.5f, Tint = new Color(190, 220, 255) },
            [StatusEffect.Dreamless] = new StatusEffectRules("UIDreamcatcher") { SpawnRateFactor = 0f }
        };

        public static StatusEffectRules For(StatusEffect effect) => Rules[effect];
    }
}
