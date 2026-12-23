using Newtonsoft.Json;

namespace TileMaster.Model
{
    /// <summary>An item that a mob can leave when it is defeated. Each drop of a mob has its own chance, so it can leave several or none.</summary>
    public class MobDrop
    {
        /// <summary>Name in Items.json.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Item { get; set; }

        /// <summary>Id of <see cref="Item"/>, found by <see cref="Data.DataLoader.ParseMobs"/>.</summary>
        [JsonIgnore]
        public int ItemId { get; set; }

        /// <summary>Chance to leave it, above 0 and up to 1.</summary>
        public double Chance { get; set; } = 1;

        /// <summary>The fewest and the most it leaves at once.</summary>
        public int Min { get; set; } = 1;
        public int Max { get; set; } = 1;
    }
}
