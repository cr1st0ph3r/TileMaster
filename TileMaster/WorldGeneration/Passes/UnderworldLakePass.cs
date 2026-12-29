using System;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>Fills the hollows in the floor of the underworld with lava. Must run before the other lakes.</summary>
    public class UnderworldLakePass : IWorldGenPass
    {
        public string Name => "Filling the lakes of fire";

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (var cavern in context.UnderworldCaverns)
            {
                foreach (var (x, depth) in cavern.Basins)
                {
                    var lake = Lake.FindDeepest(context, x, (int)cavern.CenterY, maxDepth: depth, maxSize: depth * depth * 5, top: context.LavaLevel);
                    lake?.Fill(context, lava: true);
                }
            }
        }
    }
}
