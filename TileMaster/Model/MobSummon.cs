using System.Collections.Generic;
using Newtonsoft.Json;

namespace TileMaster.Model
{
    /// <summary>How a mob calls others to help it. They come out of it, and are normal enemies from then on, also after it is defeated.</summary>
    public class MobSummon
    {
        /// <summary>Names of the mobs that can come, all as likely. Not bosses.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Mobs { get; set; }

        /// <summary>The mobs of <see cref="Mobs"/>, found by <see cref="Data.DataLoader.ParseMobs"/>.</summary>
        [JsonIgnore]
        public List<ReferenceMob> References { get; set; }

        /// <summary>Seconds from one call to the next, and until the first one. Above 0.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Interval { get; set; }

        /// <summary>How many come with each call, at least and at most.</summary>
        public int Min { get; set; } = 1;
        public int Max { get; set; } = 1;

        /// <summary>The most called mobs that can be alive at once, whoever called them. Fewer on the easier difficulties, but never more. A call only brings those that fit.</summary>
        [JsonProperty(Required = Required.Always)]
        public int MaxAlive { get; set; }

        /// <summary>Whether it only calls while it has little health, see <see cref="MobRage"/>. The first <see cref="Interval"/> starts then.</summary>
        public bool OnlyEnraged { get; set; }
    }
}
