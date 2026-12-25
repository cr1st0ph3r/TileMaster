using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    public class CavernWallTests
    {
        private static WorldGenContext Generate(int seed, bool openWalls)
        {
            // other tests shrink the map; use the size of a real one
            var context = new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel);
            return WorldGenerator.Generate(context, WorldGenerator.CreateDefaultPasses().Where(pass => openWalls || pass is not CavernWallPass));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        public void LargeCaverns_HaveNoWallInTheMiddle_OnlyWhereTheSkyCantBeSeen(int seed)
        {
            var closed = Generate(seed, openWalls: false);
            var open = Generate(seed, openWalls: true);
            Assert.Equal(closed.Tiles, open.Tiles);

            int opened = 0;
            for (int x = 0; x < open.Width; x++)
            {
                for (int y = 0; y < open.Height; y++)
                {
                    if (closed.Walls[x, y] == open.Walls[x, y]) continue;
                    opened++;
                    Assert.Equal((int)TileType.Air, open.Walls[x, y]);
                    Assert.True(y >= open.GroundLevel + Global.OpenSkyDepth, $"({x},{y}) would show the sky");
                }
            }
            Assert.True(opened > 1000, $"only {opened} tiles without a wall");
            // Most of the depths still have theirs
            Assert.True(opened < open.Width * (open.Height - open.GroundLevel - Global.OpenSkyDepth) / 5, $"{opened} tiles without a wall");
        }

        [Fact]
        public void DistantCaves_AreAsDarkAsTheWallsAround()
        {
            byte full = (byte)(255 * Global.BackgroundBrightness);
            Assert.Equal(255, Map.Map.GetDarkness(Color.Black).A);
            Assert.InRange(Map.Map.GetDarkness(new Color(full, full, full)).A, 0, 2);
            Assert.InRange(Map.Map.GetDarkness(new Color(full / 2, 0, 0)).A, 120, 135);
            // Nothing but black, so it adds no light of its own
            Assert.Equal(0, Map.Map.GetDarkness(new Color(20, 20, 20)).R);
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(Global.OpenSkyDepth, false)]
        public void MissingWall_LetsTheSkyIn_OnlyAboveItsDepth(int rowsBelowGround, bool expected)
        {
            int ground = Global.GroundLevel;
            try
            {
                var map = TestHelper.CreateTestMap(1, 1);
                const int X = 10, Y = 20;
                Global.GroundLevel = Y - rowsBelowGround;
                // Closed all around, with a hole in the wall
                for (int x = 0; x < Global.ChunkSize; x++)
                {
                    for (int y = 0; y < Global.ChunkSize; y++)
                    {
                        map.GetBackgroundTileAt(x, y).TileId = (int)TileType.Dirt;
                        if (x != X || y != Y) map.SetTile(1, map.GetTileAt(x, y).GlobalId, (int)TileType.Stone);
                    }
                }
                map.GetBackgroundTileAt(X, Y).TileId = (int)TileType.Air;

                map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, Global.MapWidth, Global.MapHeight), Layer.Surface, 0, Color.White);
                Assert.Equal(expected, map.GetTileAt(X, Y).ColorFilter!.Value.R > 200);

                map.explored.Reset();
                map.GetTileAt(X, Y).SetColor(255, 255, 255);
                map.explored.Reveal(map, new Rectangle(X, Y, 1, 1));
                var shown = map.explored.GetColor(X, Y);
                map.GetBackgroundTileAt(X, Y).TileId = (int)TileType.Dirt;
                map.explored.Reveal(map, new Rectangle(X, Y, 1, 1));
                Assert.Equal(expected, shown != map.explored.GetColor(X, Y));
            }
            finally
            {
                Global.GroundLevel = ground;
            }
        }
    }
}
