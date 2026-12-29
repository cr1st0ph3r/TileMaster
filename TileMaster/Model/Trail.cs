using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using System.Collections.Generic;
using System.Linq;

namespace TileMaster.Model
{
    /// <summary>The particles that a projectile leaves on its path. See <see cref="Manager.TrailManager"/>.</summary>
    public class Trail
    {
        /// <summary>Names of colors, like those of the lights. Each particle has one of them.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Colors { get; set; }

        /// <summary>How thick it is, in pixels.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Width { get; set; }

        /// <summary>How long the particles that last the most are seen.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Seconds { get; set; }

        /// <summary>Pixels of the path for each particle: the fewer, the denser it is.</summary>
        [JsonProperty(Required = Required.Always)]
        public float Spacing { get; set; }

        private List<Color?> _palette;

        /// <summary>The colors, with null for each name that is not one.</summary>
        [JsonIgnore]
        public IReadOnlyList<Color?> Palette =>
            _palette ??= Colors.Select(name => (Color?)typeof(Color).GetProperty(name ?? "")?.GetValue(null)).ToList();

        /// <summary>Whether its values make sense.</summary>
        [JsonIgnore]
        public bool IsValid => Width > 0 && Seconds > 0 && Spacing > 0 && Colors.Count > 0 && Palette.All(color => color != null);
    }
}
