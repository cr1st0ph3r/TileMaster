using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class CrystalTreeTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private static Map.Map CreateMap(TileType floor)
        {
            var map = TestHelper.CreateTestMap(3, 2);
            for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, GroundY), (int)floor);
            return map;
        }

        private static List<TileType> TreeTiles(Map.Map map) => map.Chunks.SelectMany(c => c.Tiles)
            .Where(t => TreeSpecies.IsTrunk(t.TileId) || TreeSpecies.IsLeaf(t.TileId)).Select(t => (TileType)t.TileId).ToList();

        [Theory]
        [InlineData(TileType.Quartz, TileType.QuartzCrystal)]
        [InlineData(TileType.Amethyst, TileType.AmethystCrystal)]
        [InlineData(TileType.Citrine, TileType.CitrineCrystal)]
        public void Seed_GrowsIntoATree_OfTheColorOfTheQuartz(TileType quartz, TileType crystal)
        {
            var map = CreateMap(quartz);
            var tile = map.GetTileAt(X, GroundY - 1);
            Assert.True(map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.CrystalSeed].TileId));
            Assert.Equal((int)TileType.CrystalSapling, tile.TileId);

            map.saplings.Update(SaplingManager.MaxGrowTime + 1);

            Assert.Equal((int)TileType.CrystalTrunk, tile.TileId);
            Assert.Equal(new[] { TileType.CrystalTrunk, crystal }.ToHashSet(), TreeTiles(map).ToHashSet());
            Assert.Empty(map.saplings.TimeLeft);
        }

        [Fact]
        public void Seed_IsOnlyPlantedOnQuartz_WhereOtherTreesDoNotGrow()
        {
            foreach (var soil in new[] { TileType.DirtWithGrass, TileType.Stone, TileType.Sand, TileType.FungalGrass })
            {
                var map = CreateMap(soil);
                var tile = map.GetTileAt(X, GroundY - 1);
                Assert.False(map.PlaceTile(tile.ChunkId, tile.GlobalId, (int)TileType.CrystalSapling));
                Assert.False(FeatureGenerator.PlantTree(map, X, GroundY - 1, new Random(1), TreeSpecies.Crystals[0]));
            }
            Assert.False(FeatureGenerator.PlantTree(CreateMap(TileType.Quartz), X, GroundY - 1, new Random(1)));
        }

        [Fact]
        public void MinedSapling_GivesTheSeedBack()
        {
            var map = CreateMap(TileType.Quartz);
            var tile = map.GetTileAt(X, GroundY - 1);
            map.SetTile(tile, (int)TileType.CrystalSapling);
            Assert.Equal((int)Items.CrystalSeed, Assert.Single(TestHelper.Mine(map, tile, null!)).Id);
        }

        [Fact]
        public void CrystalTree_WithoutRoomForAllOfIt_IsNotPlanted()
        {
            var map = CreateMap(TileType.Quartz);
            for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, GroundY - 9), (int)TileType.Stone);
            for (int seed = 0; seed < 20; seed++) Assert.False(FeatureGenerator.PlantTree(map, X, GroundY - 1, new Random(seed), TreeSpecies.Crystals[0]));
            Assert.Empty(TreeTiles(map));
        }

        [Theory]
        [InlineData(TileType.QuartzCrystal, "AliceBlue")]
        [InlineData(TileType.AmethystCrystal, "Plum")]
        [InlineData(TileType.CitrineCrystal, "Khaki")]
        public void Crystals_GlowInTheirColor(TileType crystal, string color)
        {
            var map = CreateMap(TileType.Quartz);
            var tile = map.GetTileAt(X, GroundY - 8);
            map.SetTile(tile, (int)crystal);
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Caverns, 0, Color.Black);

            var light = tile.GetLight();
            Assert.True(Math.Max(light.R, Math.Max(light.G, light.B)) > 200, $"{light}");
            var expected = (Color)typeof(Color).GetProperty(color)!.GetValue(null)!;
            Assert.Equal(expected.B > expected.G, light.B > light.G);
            var floor = map.GetTileAt(X, GroundY - 1).GetLight();
            Assert.True(floor.R > 0, $"{floor} on the floor");
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void NewWorlds_HaveCrystalTreesInEveryGeode_AndNowhereElse(int seed)
        {
            var world = WorldGenerator.Generate(
                new WorldGenContext(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
                WorldGenerator.CreateDefaultPasses());
            var map = WaterTests.CreateMap(world);
            int planted = WorldDecorator.PlantCrystalTrees(map, new Random(seed));

            var trees = map.Chunks.SelectMany(c => c.Tiles).Where(t => TreeSpecies.IsTrunk(t.TileId) || TreeSpecies.IsLeaf(t.TileId)).ToList();
            Assert.All(trees, t => Assert.Contains(world.Geodes, geode => geode.Contains(t.X, t.Y)));
            int feet = 0;
            Assert.All(world.Geodes, geode =>
            {
                var own = trees.Where(t => geode.Contains(t.X, t.Y)).ToList();
                var crystal = TreeSpecies.FromQuartz((int)geode.Block).Leaf;
                Assert.Equal(new[] { (int)TileType.CrystalTrunk, (int)crystal }.ToHashSet(), own.Select(t => t.TileId).ToHashSet());
                Assert.All(own, t => Assert.Equal(0, t.Water));
                int here = own.Count(t => t.TileId == (int)TileType.CrystalTrunk && Geode.IsQuartz(map.GetTileAt(t.X, t.Y + 1).TileId));
                Assert.InRange(here, 5, 35);
                feet += here;
            });
            // A few more, because the branches that rest on a point of the quartz look like feet here
            Assert.InRange(feet, planted, planted * 1.2);
        }

        [Fact]
        public void ComposedAtlas_IsNotTallerThanGraphicsCardsMustSupport()
        {
            TestHelper.Initialize();
            int rows = Global.AtlasMap.Values.Max(r => r.Rectangle.Bottom);
            GrassAutotile.ComposeFullAtlas(new Color[96 * rows], 96, rows, out int width, out int height);
            Assert.True(width <= 4096 && height <= 4096, $"{width} x {height}");
        }
    }
}
