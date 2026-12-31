using Newtonsoft.Json;

namespace TileMaster.Model
{
    /// <summary>How a mob hits with a weapon from further than its body, for its <see cref="ReferenceMob.AttackPower"/>.</summary>
    public class MobSwing
    {
        /// <summary>How far from its body it hits, in tiles, to the side it faces and above its head.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Reach { get; set; }

        /// <summary>Seconds from the start of a blow to the next.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Interval { get; set; }

        /// <summary>Seconds it stands with the weapon up before the blow, for the player to get away.</summary>
        [JsonProperty(Required = Required.Always)]
        public float WindUp { get; set; }

        /// <summary>Seconds the blow itself takes.</summary>
        public const float Duration = 0.3f;
    }
}
