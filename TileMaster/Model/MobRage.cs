using Newtonsoft.Json;

namespace TileMaster.Model
{
    /// <summary>What changes in a mob when it has little health left: it gets faster, and its eyes burn.</summary>
    public class MobRage
    {
        /// <summary>The part of its health under which it starts, from 0 to 1.</summary>
        [JsonProperty(Required = Required.Always)]
        public float BelowHealth { get; set; }

        /// <summary>Multiplies how fast it walks and charges, and how often it attacks. The warnings before the attacks take as long as always.</summary>
        [JsonProperty(Required = Required.Always)]
        public float SpeedFactor { get; set; }
    }
}
