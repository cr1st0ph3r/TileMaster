using System;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Leaves the middle of the large caverns without a wall, so the caves in the distance show through. Only from
    /// <see cref="Global.OpenSkyDepth"/> down: further up a missing wall is a hole to the sky.
    /// </summary>
    public class CavernWallPass : IWorldGenPass
    {
        public string Name => "Opening cavern walls";

        /// <summary>Caverns narrower than this keep their whole wall.</summary>
        private const int MinRadiusX = 17;

        public void Apply(WorldGenContext context, Random random)
        {
            int top = context.GroundLevel + Global.OpenSkyDepth;
            foreach (var cavern in context.Caverns)
            {
                if (cavern.RadiusX < MinRadiusX) continue;

                // Smaller than the cavern, to leave a frame of wall around
                Brush.Blob(cavern.X, cavern.Y, cavern.RadiusX * 0.75f, cavern.RadiusY * 0.8f, 0.3f, random.Next(), (x, y) =>
                {
                    // The frozen walls of the tundra, those of mud of the fungal biome and those of the void stay
                    if (y >= top && context.Contains(x, y) && context.Walls[x, y] == (int)TileType.Dirt) context.Walls[x, y] = (int)TileType.Air;
                }, floor: 0.7f);
            }
        }
    }
}
