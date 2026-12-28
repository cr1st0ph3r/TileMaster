using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class CaveSlopeTests
    {
        private const int Seeds = 12;

        /// <summary>Rock with a cave from side to side. Its first and last rows of air in each column are given by functions.</summary>
        private static Map.Map CreateCave(Func<int, int> ceiling, Func<int, int> floor, TileType rock = TileType.Stone)
        {
            var map = TestHelper.CreateTestMap(2, 2, groundLevel: 0);
            for (int x = 0; x < map.TilesWide; x++)
            {
                for (int y = 2; y < map.TilesHigh; y++)
                {
                    if (y < ceiling(x) || y > floor(x)) map.SetTile(map.GetTileAt(x, y), (int)rock);
                }
            }
            map.ModifiedTiles.Clear();
            return map;
        }

        private static List<CollisionTile> Slopes(Map.Map map) => map.Chunks.SelectMany(c => c.Tiles).Where(t => t.IsSlope).ToList();

        /// <summary>Every distinct slope made with many seeds, because which stretches are smooth is random.</summary>
        private static List<(int X, int Y, int Rotation)> SlopesOverManySeeds(Func<Map.Map> create, bool[]? reserved = null, Rectangle[]? buildings = null)
        {
            var found = new HashSet<(int, int, int)>();
            for (int seed = 0; seed < Seeds; seed++)
            {
                var map = create();
                int count = WorldDecorator.AddCaveSlopes(map, new Random(seed), reserved, buildings);
                var slopes = Slopes(map);
                Assert.Equal(count, slopes.Count);
                foreach (var t in slopes) found.Add((t.X, t.Y, t.SlopeRotation));
            }
            return found.OrderBy(t => t).ToList();
        }

        // Up at 20 and down at 40, in the floor and in the ceiling
        private static int Floor(int x) => x is >= 20 and < 40 ? 28 : 29;
        private static int Ceiling(int x) => x is >= 20 and < 40 ? 11 : 10;

        [Fact]
        public void Steps_InFloorsAndCeilings_BecomeSlopesFacingTheRightWay()
        {
            Assert.Equal(new[] { (20, 10, 3), (20, 29, 0), (39, 10, 2), (39, 29, 1) }, SlopesOverManySeeds(() => CreateCave(Ceiling, Floor)));
        }

        [Fact]
        public void HighSteps_Bumps_AndLowCeilings_StayBlocky()
        {
            Assert.Empty(SlopesOverManySeeds(() => CreateCave(_ => 10, x => x < 30 ? 29 : 27)));
            Assert.Empty(SlopesOverManySeeds(() => CreateCave(x => x < 30 ? 10 : 12, _ => 29)));
            Assert.Empty(SlopesOverManySeeds(() => CreateCave(x => x == 30 ? 11 : 10, x => x == 30 ? 28 : 29)));

            // Walking up it, the head would end inside the ceiling
            Assert.Empty(SlopesOverManySeeds(() => CreateCave(_ => 27, x => x < 30 ? 29 : 28)));
            Assert.NotEmpty(SlopesOverManySeeds(() => CreateCave(_ => 26, x => x < 30 ? 29 : 28)));
        }

        [Fact]
        public void Ceilings_StayFull_WhereASlopeWouldDrainALake()
        {
            // The lake ends at the row of the block, and touches the cave below only at a corner
            Map.Map Create(ushort water)
            {
                var map = CreateCave(Ceiling, Floor);
                map.SetTile(map.GetTileAt(19, 11), (int)TileType.Stone);
                map.GetTileAt(19, 10).Water = water;
                map.ModifiedTiles.Clear();
                return map;
            }

            Assert.Contains((20, 10, 3), SlopesOverManySeeds(() => Create(0)));
            Assert.DoesNotContain((20, 10, 3), SlopesOverManySeeds(() => Create(WaterManager.Full)));
        }

        [Fact]
        public void BlocksThatHoldSomething_StayFull()
        {
            Assert.Empty(SlopesOverManySeeds(() =>
            {
                var map = CreateCave(Ceiling, Floor);
                foreach (int x in new[] { 20, 39 })
                {
                    map.SetTile(map.GetTileAt(x, 11), (int)TileType.Stalactite);
                    map.SetTile(map.GetTileAt(x, 28), (int)TileType.Stalagmite);
                }
                return map;
            }));
        }

        [Fact]
        public void Buildings_AndTheOnesOfTheSurface_AreLeftAlone()
        {
            Assert.Equal(new[] { (39, 10, 2), (39, 29, 1) },
                SlopesOverManySeeds(() => CreateCave(Ceiling, Floor), buildings: new[] { new Rectangle(15, 5, 10, 30) }));

            var reserved = new bool[2 * Global.ChunkSize];
            reserved[39] = true;
            Assert.Equal(new[] { (20, 10, 3), (20, 29, 0) }, SlopesOverManySeeds(() => CreateCave(Ceiling, Floor), reserved));
        }

        [Fact]
        public void TheGroundUnderTheSky_IsNotACave()
        {
            Assert.Empty(SlopesOverManySeeds(() => CreateCave(_ => 0, Floor)));
        }

        [Fact]
        public void Cobwebs_DontHangFromSlopes()
        {
            var map = CreateCave(_ => 10, _ => 29);
            map.GroundLevel = -10000; // the underworld
            Assert.Equal(Layer.Underworld, map.GetLayer(10));
            map.SetTile(map.GetTileAt(20, 10), (int)TileType.Stone);
            Assert.True(Map.Map.SetSlope(map.GetTileAt(20, 10), 2));

            for (int seed = 0; seed < Seeds; seed++) WorldDecorator.HangCobwebs(map, new Random(seed));
            Assert.NotEqual((int)TileType.Cobweb, map.GetTileAt(21, 10).TileId);
        }

        [Fact]
        public void GeneratedWorld_HasThemInItsCaves_AndInTheMossPockets()
        {
            var world = WorldGenerator.Generate(
                new WorldGenContext(4321, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                WorldGenerator.CreateDefaultPasses());
            var map = WaterTests.CreateMap(world);
            int count = WorldDecorator.AddCaveSlopes(map, new Random(1));

            var slopes = Slopes(map);
            Assert.Equal(count, slopes.Count);
            for (int rotation = 0; rotation < 4; rotation++)
            {
                Assert.True(slopes.Count(t => t.SlopeRotation == rotation) > 100, $"few slopes of rotation {rotation}");
                Assert.Contains(slopes, t => t.SlopeRotation == rotation && MossManager.IsMoss(t.TileId));
            }
            Assert.All(slopes, t =>
            {
                Assert.Contains(Enumerable.Range(0, t.Y), y => map.GetTileAt(t.X, y).IsSolid); // not under the sky
                // Full blocks behind the two sides it fills
                var filled = SlopeCollisionHelper.GetFilledCorner(t.SlopeRotation);
                Assert.True(map.GetTileAt(t.X + filled.X, t.Y) is { IsSolid: true, IsSlope: false });
                Assert.True(map.GetTileAt(t.X, t.Y + filled.Y) is { IsSolid: true, IsSlope: false });
            });

            // Some of the steps stay
            int smoothed = count, all = count;
            for (int seed = 2; seed < 10; seed++) all += WorldDecorator.AddCaveSlopes(map, new Random(seed));
            Assert.InRange(smoothed / (float)all, 0.3f, 0.8f);
        }
    }
}
