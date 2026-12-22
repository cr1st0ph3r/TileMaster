using System;

namespace TileMaster.WorldGeneration
{
    /// <summary>
    /// One step of world generation. Passes run in the order of <see cref="WorldGenerator.CreateDefaultPasses"/>,
    /// each building on what the ones before it left in the <see cref="WorldGenContext"/>.
    /// </summary>
    public interface IWorldGenPass
    {
        /// <summary>Shown while loading. Also seeds the pass, so it must be unique, and renaming it changes the worlds.</summary>
        string Name { get; }

        /// <param name="random">The only source of randomness a pass may use, so a seed always gives the same world.</param>
        void Apply(WorldGenContext context, Random random);
    }
}
