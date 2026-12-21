using TileMaster.Entity.Enums;
using TileMaster.Util;
using Xunit;

namespace TileMaster.Test
{
    public class TerrainTests
    {
        private static int[] SurfaceOf(int seed)
        {
            // other tests shrink the map; use the size of a real one
            (int width, int height) = (Global.MapWidth, Global.MapHeight);
            try
            {
                Global.MapWidth = 48 * Global.ChunkSize;
                Global.MapHeight = 24 * Global.ChunkSize;
                var map = MapGenerator.GenerateBackgroundMap(seed);
                return Enumerable.Range(0, Global.MapWidth)
                    .Select(x => Enumerable.Range(0, Global.MapHeight).First(y => map[x, y] != (int)TileType.Air))
                    .ToArray();
            }
            finally
            {
                Global.MapWidth = width;
                Global.MapHeight = height;
            }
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

                // caves start at this depth; valleys must not cut into them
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
