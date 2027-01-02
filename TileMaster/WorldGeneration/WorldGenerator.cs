using System;
using System.Collections.Generic;
using TileMaster.WorldGeneration.Passes;

namespace TileMaster.WorldGeneration
{
    /// <summary>
    /// Builds a world by running a list of passes. New blocks usually only need a rule in <see cref="WorldGenRules"/>;
    /// new kinds of features need a pass in <see cref="CreateDefaultPasses"/>.
    /// </summary>
    public static class WorldGenerator
    {
        public static List<IWorldGenPass> CreateDefaultPasses() => new List<IWorldGenPass>
        {
            // shape and materials
            new TerrainPass(),
            new RockLayerPass(),
            new DesertPass(),
            new DepositPass("Mixing dirt and rocks", WorldGenRules.Patches),
            new TundraPass(),
            new VoidPass(), // it also takes the patches, and none of the soils that come next
            new DarkForestPass(), // where the others leave it room. Its patches stay as stone
            new DarkForestSurfacePass(), // before the caves, which open into it
            new DepositPass("Mixing clay and mud", WorldGenRules.Soils),

            // caves, drawn on WorldGenContext.Caves
            new FungalChamberPass(), // before the caverns, which leave it room
            new GeodeSitePass(), // the same, and the tunnels go around them
            new DungeonSitePass(), // the same, where the geodes leave it room
            new UnderworldPass(), // the same, and it takes all the soils of the bottom
            new CavernPass(),
            new TunnelPass(),
            new FissurePass(),
            new ShallowCavePass(),
            new EntrancePass(),
            new CaveSmoothingPass(),
            new CaveCarvingPass(),
            new GeodePass(), // with their pools, so no other lake gets in
            new DungeonPass(),

            // water and lava, which need finished caves to know where they would run to
            new SurfaceLakePass(),
            new UnderworldLakePass(),
            new LavaLakePass(), // before the water, which takes what is left of the depths
            new CaveLakePass(),
            new VoidLakePass(), // before the beds, which lava has none of
            new LakeBedPass(), // cave lakes can also rise into the open

            new FungalPass(), // on the shores of the lakes, but not in them

            // things that belong on the walls of finished caves and on the finished surface
            new DepositPass("Placing ores", WorldGenRules.Ores),
            new GrassPass(),
            new MossPocketPass(),
            new SandSupportPass(),
            new CavernWallPass()
        };

        public static WorldGenContext Generate(int seed, int width, int height, Action<string> reportProgress = null) =>
            Generate(new WorldGenContext(seed, width, height, Global.GroundLevel, Global.RockLevel),
                CreateDefaultPasses(), reportProgress);

        public static WorldGenContext Generate(WorldGenContext context, IEnumerable<IWorldGenPass> passes, Action<string> reportProgress = null)
        {
            foreach (var pass in passes)
            {
                reportProgress?.Invoke(pass.Name);
                // Seeded by name, so adding or tuning a pass leaves the random numbers of the others alone
                pass.Apply(context, new Random(GetPassSeed(context.Seed, pass.Name)));
            }
            return context;
        }

        /// <summary>string.GetHashCode changes every time the game starts, so it can't be used here.</summary>
        private static int GetPassSeed(int seed, string name)
        {
            unchecked
            {
                uint hash = 2166136261u ^ (uint)seed;
                foreach (char c in name) hash = (hash ^ c) * 16777619u;
                return (int)(hash & 0x7fffffff);
            }
        }
    }
}
