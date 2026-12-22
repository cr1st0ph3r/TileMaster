using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    public class TerrainTests
    {
        private static int[] SurfaceOf(int seed)
        {
            // other tests shrink the map; use the size of a real one
            return TerrainPass.CreateSurface(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel);
        }

        [Fact]
        public void Terrain_HasMountainsAndValleys_ButNoCliffsAndAGentleSpawn()
        {
            const int Worlds = 40;
            int mountains = 0, valleys = 0;
            var random = new Random(1);
            for (int i = 0; i < Worlds; i++)
            {
                int seed = random.Next(100000000);
                var surface = SurfaceOf(seed);
                if (surface.Min() < Global.GroundLevel - 30) mountains++;
                if (surface.Max() > Global.GroundLevel + 5) valleys++;

                for (int x = 1; x < surface.Length; x++) Assert.InRange(Math.Abs(surface[x] - surface[x - 1]), 0, 4);

                // valleys must stay above the rock
                Assert.True(surface.Max() < Global.RockLevel - 5, $"seed {seed}");
                // the player appears 20 tiles above ground level
                Assert.All(surface[(surface.Length / 2 - 30)..(surface.Length / 2 + 30)],
                    y => Assert.InRange(y, Global.GroundLevel - 16, Global.GroundLevel + 5));
            }
            Assert.True(mountains > Worlds / 2, $"{mountains} worlds with mountains");
            Assert.True(valleys > Worlds / 3, $"{valleys} worlds with valleys");
        }
    }
}
