using Newtonsoft.Json;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>The status effect that a mob gives to the player with each hit.</summary>
    public class MobDebuff
    {
        [JsonProperty(Required = Required.Always)]
        public StatusEffect Type { get; set; }

        /// <summary>How long it lasts, above 0.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Seconds { get; set; }
    }
}
