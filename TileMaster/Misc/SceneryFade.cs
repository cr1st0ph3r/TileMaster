using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;

namespace TileMaster.Misc
{
    /// <summary>
    /// Fades between the landscapes behind the surface, one for each biome, as the player goes from one to another.
    /// </summary>
    public class SceneryFade
    {
        /// <summary>Seconds a whole change takes: half for the new landscape to appear, and half for the old one to go away.</summary>
        public const float Duration = 3f;

        private static readonly Biome[] Biomes = Enum.GetValues<Biome>();

        private readonly Dictionary<Biome, float> _opacities = new Dictionary<Biome, float>();
        /// <summary>The landscape to show. Null until the first biome is known.</summary>
        private Biome? _target;

        /// <summary>From 0 to 1. The forest is the one shown before the first biome is known.</summary>
        public float GetOpacity(Biome landscape)
        {
            return _target == null ? (landscape == Biome.Forest ? 1f : 0f) : _opacities[landscape];
        }

        /// <param name="biome">Where the player is. Null, as in caves and in the sky, keeps the last landscape.</param>
        public void Update(Biome? biome, float seconds)
        {
            if (_target == null)
            {
                if (biome == null) return;
                // The game starts with the right landscape, without a fade
                foreach (var landscape in Biomes) _opacities[landscape] = landscape == biome ? 1f : 0f;
            }
            _target = biome ?? _target;

            // The others wait for the new one to be opaque. One always is, so the sky and the layers behind
            // never show through the hills
            float step = seconds * 2f / Duration;
            var target = _target.Value;
            if (_opacities[target] < 1f)
            {
                _opacities[target] = Math.Min(1f, _opacities[target] + step);
                return;
            }
            foreach (var landscape in Biomes)
            {
                if (landscape != target) _opacities[landscape] = Math.Max(0f, _opacities[landscape] - step);
            }
        }
    }
}
