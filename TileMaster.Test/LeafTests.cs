using System;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    public class LeafTests
    {
        private const int GroundRow = 60;
        private const int CrownRow = 52;
        private const int Tile = 16;

        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 25f));

        /// <summary>A map with ground, and a wide crown over it.</summary>
        private static Map.Map CreateMap(TileType leaf)
        {
            var map = TestHelper.CreateTestMap(6, 4);
            for (int x = 0; x < map.TilesWide; x++)
            {
                for (int y = GroundRow; y < map.TilesHigh; y++) SetGround(map, x, y);
            }
            for (int x = 85; x < 107; x++)
            {
                map.GetTileAt(x, CrownRow - 1).TileId = (int)leaf;
                map.GetTileAt(x, CrownRow).TileId = (int)leaf;
            }
            return map;
        }

        private static void SetGround(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            tile.TileId = (int)TileType.Dirt;
            tile.IsOccupied = tile.IsSolid = true;
        }

        [Theory]
        [InlineData(TileType.TreeLeaf)]
        [InlineData(TileType.SnowyPineLeaf)]
        [InlineData(TileType.PinkIpeBlossom)]
        public void Leaves_FallNowAndThen_AndRestOnTheGroundUntilTheyFade(TileType type)
        {
            var map = CreateMap(type);
            var manager = new LeafManager(map, new Random(1));
            int most = 0;
            bool rested = false;
            for (int i = 0; i < 25 * 120; i++)
            {
                manager.Update(Frame, Screen);
                most = Math.Max(most, manager.Leaves.Count);
                foreach (var leaf in manager.Leaves)
                {
                    Assert.InRange(leaf.Position.Y, CrownRow * Tile, GroundRow * Tile);
                    if (leaf.Rested == 0f) continue;
                    rested = true;
                    Assert.InRange(leaf.Position.Y, GroundRow * Tile - 2, GroundRow * Tile); // on the ground, not above it
                }
            }
            Assert.True(rested);
            Assert.InRange(most, 1, 15);

            // Nothing new without the tree, and what was there goes away
            foreach (var tile in map.Chunks.SelectMany(chunk => chunk.Tiles).Where(tile => tile.TileId == (int)type)) tile.TileId = 0;
            for (int i = 0; i < 25 * 30; i++) manager.Update(Frame, Screen);
            Assert.Empty(manager.Leaves);
        }

        [Fact]
        public void GiantMushrooms_HaveNoLeaves()
        {
            var manager = new LeafManager(CreateMap(TileType.FungalCap), new Random(1));
            for (int i = 0; i < 25 * 120; i++)
            {
                manager.Update(Frame, Screen);
                Assert.Empty(manager.Leaves);
            }
        }

        [Fact]
        public void Leaves_RestOnTheSurfaceOfSlopes()
        {
            var map = CreateMap(TileType.TreeLeaf);
            for (int x = 80; x < 112; x++)
            {
                SetGround(map, x, GroundRow - 1);
                map.GetTileAt(x, GroundRow - 1).IsSlope = true; // rises to the right
            }

            var manager = new LeafManager(map, new Random(1));
            bool insideSlope = false;
            for (int i = 0; i < 25 * 120; i++)
            {
                manager.Update(Frame, Screen);
                foreach (var leaf in manager.Leaves.Where(leaf => leaf.Rested > 0f))
                {
                    float surface = GroundRow * Tile - leaf.Position.X % Tile;
                    Assert.InRange(leaf.Position.Y, surface - 2, surface + 0.01f);
                    insideSlope |= surface > (GroundRow - 1) * Tile + 4;
                }
            }
            Assert.True(insideSlope);
        }

        [Fact]
        public void Leaves_AreLostInWater()
        {
            var map = CreateMap(TileType.TreeLeaf);
            for (int x = 0; x < map.TilesWide; x++) map.GetTileAt(x, GroundRow - 2).Water = 1;

            var manager = new LeafManager(map, new Random(1));
            bool any = false;
            for (int i = 0; i < 25 * 120; i++)
            {
                manager.Update(Frame, Screen);
                any |= manager.Leaves.Count > 0;
                Assert.All(manager.Leaves, leaf => Assert.True(leaf.Position.Y < (GroundRow - 2) * Tile));
            }
            Assert.True(any);
        }
    }
}
