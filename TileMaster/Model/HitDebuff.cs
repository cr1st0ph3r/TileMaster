using System;
using Newtonsoft.Json;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>The status effect that the hits of a mob give to the player, or those of ammunition and spells to a mob.</summary>
    public class HitDebuff
    {
        [JsonProperty(Required = Required.Always)]
        public StatusEffect Type { get; set; }

        /// <summary>How long it lasts, above 0.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Seconds { get; set; }

        /// <summary>How likely each hit is to give it, above 0 and up to 1.</summary>
        public double Chance { get; set; } = 1;

        /// <summary>Whether its values make sense.</summary>
        [JsonIgnore]
        public bool IsValid => Seconds > 0 && Chance > 0 && Chance <= 1;

        /// <summary>Gives it to who was hit, if chance allows. Nothing catches fire while it is wet.</summary>
        public void Apply(Entity.Entity target, Map.Map map, Random random)
        {
            if (StatusEffectRules.For(Type).IsFire && target.IsTooWetToBurn(map)) return;
            if (Chance >= 1 || random.NextDouble() < Chance) target.AddEffect(Type, Seconds);
        }
    }
}
