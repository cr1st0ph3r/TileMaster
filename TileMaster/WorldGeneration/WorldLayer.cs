using System;

namespace TileMaster.WorldGeneration
{
    /// <summary>
    /// Depth bands of the ground, from top to bottom. Their limits follow the terrain,
    /// see <see cref="WorldGenContext.GetLayerRange"/>.
    /// </summary>
    [Flags]
    public enum WorldLayer
    {
        /// <summary>The first few tiles under the open air.</summary>
        Surface = 1,
        /// <summary>From there to the rock line.</summary>
        Dirt = 2,
        /// <summary>The upper part of the rock.</summary>
        Rock = 4,
        /// <summary>The lower part of the rock, with the largest caverns.</summary>
        Deep = 8
    }
}
