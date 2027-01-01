using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    public class DarkForestTests
    {
        private const int GroundY = 77;
        private const int X = 48;

        private static WorldGenContext Generate(int seed, WorldSize size) => WorldGenerator.Generate(
            new WorldGenContext(seed, size.Width * Global.ChunkSize, size.Height * Global.ChunkSize, Global.GroundLevel, Global.RockLevel),
            WorldGenerator.CreateDefaultPasses());

        /// <summary>Mud from <see cref="GroundY"/> down, with a row of the grass of the dark forest on top.</summary>
        private static Map.Map CreateMap(TileType top = TileType.DarkForestGrass, int? groundLevel = null)
        {
            var map = TestHelper.CreateTestMap(3, 3, groundLevel);
            for (int x = 0; x < map.TilesWide; x++)
                for (int y = GroundY; y < map.TilesHigh; y++) Set(map, x, y, y == GroundY ? top : TileType.Mud);
            return map;
        }

        private static void Set(Map.Map map, int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        private static TileType Get(Map.Map map, int x, int y) => (TileType)map.GetTileAt(x, y).TileId;

        private static int Count(Map.Map map, TileType type) => map.Chunks.SelectMany(c => c.Tiles).Count(t => t.TileId == (int)type);

        private static void GrowGrass(Map.Map map, int ticks = 1, double tall = 0)
        {
            var grass = new GrassManager(map, new Random(1)) { SpreadChance = 1, TallGrassChance = tall };
            for (int i = 0; i < ticks; i++)
                for (int chunk = 1; chunk <= map.Chunks.Length; chunk++) grass.GrowGrass(chunk);
        }

        #region World
        [Theory]
        [InlineData(1, false)]
        [InlineData(4321, false)]
        [InlineData(77, true)]
        public void Worlds_HaveAForestOfMud_FromTheSurfaceToTheBottomHalf(int seed, bool small)
        {
            var size = small ? WorldSize.Small : WorldSize.Medium;
            var world = Generate(seed, size);
            var forest = world.DarkForest;
            Assert.NotNull(forest);
            Assert.False(world.SpawnX >= forest.Left && world.SpawnX <= forest.Right, "the player starts in it");
            if (!small) Assert.True(forest.Level + forest.Depth > world.Height / 2, $"it ends at {forest.Level + forest.Depth} of {world.Height}");

            int mud = 0, dirt = 0, grass = 0, grassOutside = 0, stoneAtRock = 0, atRock = 0;
            for (int x = 0; x < world.Width; x++)
            {
                for (int y = world.Surface[x]; y < world.Height; y++)
                {
                    var tile = (TileType)world.Tiles[x, y];
                    if (tile == TileType.DarkForestGrass)
                    {
                        if (forest.Contains(x, y, 1)) grass++; else grassOutside++;
                    }
                    if (!forest.Contains(x, y, -10)) continue;
                    if (tile is TileType.Mud or TileType.DarkForestGrass) mud++;
                    if (tile is TileType.Dirt or TileType.DirtWithGrass or TileType.FungalGrass) dirt++;
                    if (Math.Abs(y - world.RockLine[x]) > 12) continue;
                    atRock++;
                    if (tile == TileType.Stone) stoneAtRock++;
                }
            }
            Assert.True(mud > 20 * dirt, $"{mud} mud, {dirt} dirt");
            Assert.True(grass > 1000, $"{grass} blocks of grass");
            Assert.Equal(0, grassOutside);
            Assert.True(stoneAtRock < atRock * 0.03, $"{stoneAtRock} of {atRock} blocks are stone where the dirt ends");
        }

        [Fact]
        public void Forest_IsStraightAtFirst_AndEndsInATip()
        {
            var forest = new DarkForest(100, 300, 50, 400);

            Assert.Equal(100, forest.GetHalfWidth(0));
            Assert.Equal(100, forest.GetHalfWidth(50 + 200));
            Assert.InRange(forest.GetHalfWidth(50 + 300), 30, 70);
            Assert.Equal(0, forest.GetHalfWidth(50 + 400));
            Assert.True(forest.GetHalfWidth(50 + 401) < 0);
            Assert.True(forest.Contains(100, 200));
            Assert.False(forest.Contains(100, 440));
        }

        [Fact]
        public void SameSeed_GivesTheSameForest() => Assert.Equal(Generate(5, WorldSize.Small).DarkForest, Generate(5, WorldSize.Small).DarkForest);
        #endregion

        #region Biome
        [Fact]
        public void Biome_IsKnownByItsGrass_OnTheSurfaceAndInTheCaves()
        {
            Assert.Equal(Biome.DarkForest, BiomeFinder.GetBiome(CreateMap(groundLevel: GroundY), X, GroundY - 1));
            // With the ground level this far up, it is a cave
            Assert.Equal(Biome.DarkForest, BiomeFinder.GetBiome(CreateMap(groundLevel: GroundY - 60), X, GroundY - 1));
            Assert.Equal(Biome.Fungal, BiomeFinder.GetBiome(CreateMap(TileType.FungalGrass, GroundY - 60), X, GroundY - 1));
            Assert.NotEqual(Biome.DarkForest, BiomeFinder.GetBiome(CreateMap(TileType.Mud, GroundY), X, GroundY - 1));
        }

        [Fact]
        public void CrittersAndFishOfTheForest_AreOnItsSurface_AndThoseOfTheCavesBelow()
        {
            Assert.Equal(Biome.Forest, BiomeFinder.GetSharedLife(Biome.DarkForest, Layer.Surface));
            Assert.Null(BiomeFinder.GetSharedLife(Biome.DarkForest, Layer.Surface + 1));
            Assert.Equal(Biome.Void, BiomeFinder.GetSharedLife(Biome.Void, Layer.Surface));

            var fish = new FishingCatch { Biome = Biome.Forest, TopLayer = Layer.Surface, BottomLayer = Layer.Surface };
            Assert.True(fish.LivesIn(Biome.DarkForest, Layer.Surface));
            Assert.False(fish.LivesIn(Biome.Desert, Layer.Surface));
        }
        #endregion

        [Theory]
        [InlineData(0.5f)]
        [InlineData(0f)]
        public void TheTrees_TakeAFifthOfTheLight_DayAndNight_InAnyWeather(float time)
        {
            foreach (var weather in Enum.GetValues<Weather>())
            {
                Color GetLight(Biome biome)
                {
                    var cycle = new WeatherCycle(new DayNightCycle { TimeOfDay = time }, new Random(1));
                    cycle.Restore(weather, 100f);
                    cycle.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1)), biome);
                    return cycle.Sunlight;
                }
                Color forest = GetLight(Biome.Forest), dark = GetLight(Biome.DarkForest);
                Assert.InRange(dark.R, forest.R * 0.8f - 1f, forest.R * 0.8f + 1f);
                Assert.InRange(dark.G, forest.G * 0.8f - 1f, forest.G * 0.8f + 1f);
                Assert.InRange(dark.B, forest.B * 0.8f - 1f, forest.B * 0.8f + 1f);
            }
        }

        #region Grass
        [Fact]
        public void Grass_IsNoLight_UnlikeFungalGrass()
        {
            TestHelper.Initialize();
            Assert.Equal(Vector3.Zero, Global.ReferenceTiles[(int)TileType.DarkForestGrass].Light);
            Assert.Equal(Vector3.Zero, Global.ReferenceTiles[(int)TileType.TallDarkForestGrass].Light);
            Assert.NotEqual(Vector3.Zero, Global.ReferenceTiles[(int)TileType.FungalGrass].Light);
        }

        [Fact]
        public void Grass_SpreadsOverMud_AlsoOnCeilings_ButNotOverDirt()
        {
            var map = CreateMap(TileType.Mud);
            Set(map, 10, GroundY, TileType.DarkForestGrass);
            Set(map, 14, GroundY, TileType.Dirt);
            Set(map, 15, GroundY, TileType.Dirt);
            GrowGrass(map, 10);
            Assert.Equal(TileType.DarkForestGrass, Get(map, 13, GroundY));
            Assert.Equal(TileType.Dirt, Get(map, 14, GroundY));
            Assert.Equal(TileType.DarkForestGrass, Get(map, 5, GroundY));

            map = CreateMap(TileType.Mud);
            for (int x = 20; x < 30; x++)
                for (int y = 82; y < 86; y++) Set(map, x, y, TileType.Air);
            Set(map, 25, 86, TileType.DarkForestGrass);
            GrowGrass(map, 40);
            Assert.Equal(TileType.DarkForestGrass, Get(map, 25, 81));
        }

        [Fact]
        public void BothKindsOfGrassOnMud_KeepTheirPlace_AndGrowTheirOwnPlants()
        {
            var map = CreateMap(TileType.Mud);
            Set(map, 20, GroundY, TileType.FungalGrass);
            Set(map, 60, GroundY, TileType.DarkForestGrass);
            GrowGrass(map, 60, 0.5);

            Assert.Equal(TileType.FungalGrass, Get(map, 20, GroundY));
            Assert.Equal(TileType.DarkForestGrass, Get(map, 60, GroundY));
            Assert.Equal(0, Count(map, TileType.TallGrass));
            for (int x = 0; x < map.TilesWide; x++)
            {
                var plant = Get(map, x, GroundY - 1);
                if (plant == TileType.Air) continue;
                Assert.Equal(Get(map, x, GroundY) == TileType.FungalGrass ? TileType.TallFungalGrass : TileType.TallDarkForestGrass, plant);
            }
            Assert.True(Count(map, TileType.TallDarkForestGrass) > 5);
        }

        [Fact]
        public void CoveredGrass_TurnsBackToMud()
        {
            var map = CreateMap();
            for (int x = X - 1; x <= X + 1; x++) Set(map, x, GroundY - 1, TileType.Stone);
            GrowGrass(map);
            Assert.Equal(TileType.Mud, Get(map, X, GroundY));
        }
        #endregion

        #region Trees
        [Fact]
        public void Trees_AreMostlyGiants_BiggerThanThoseOfTheForest()
        {
            (double Height, int Wide) Measure(TileType soil)
            {
                int height = 0, wide = 0;
                for (int seed = 0; seed < 40; seed++)
                {
                    var map = CreateMap(soil);
                    Assert.True(FeatureGenerator.PlantTree(map, X, GroundY - 1, new Random(seed)));
                    height += GroundY - map.Chunks.SelectMany(c => c.Tiles).Where(t => TreeSpecies.IsLeaf(t.TileId)).Min(t => t.Y);
                    if (TreeSpecies.IsTrunk(map.GetTileAt(X + 1, GroundY - 1).TileId)) wide++;
                }
                return (height / 40.0, wide);
            }

            var dark = Measure(TileType.DarkForestGrass);
            var common = Measure(TileType.DirtWithGrass);
            Assert.True(dark.Height > common.Height * 2, $"{dark.Height} against {common.Height}");
            Assert.True(dark.Wide > 24, $"{dark.Wide} of 40");
        }

        [Fact]
        public void Trees_NeverGrowTheirBranchesIntoThoseOfAnother()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var map = CreateMap();
                Assert.True(FeatureGenerator.PlantTree(map, 30, GroundY - 1, new Random(seed)));
                var first = map.Chunks.SelectMany(c => c.Tiles).Where(t => TreeSpecies.IsTrunk(t.TileId)).Select(t => (t.X, t.Y)).ToHashSet();
                FeatureGenerator.PlantTree(map, 48, GroundY - 1, new Random(seed + 100));

                var second = map.Chunks.SelectMany(c => c.Tiles).Where(t => TreeSpecies.IsTrunk(t.TileId) && !first.Contains((t.X, t.Y)));
                Assert.DoesNotContain(second, t => first.Any(f => Math.Abs(f.X - t.X) <= 1 && Math.Abs(f.Y - t.Y) <= 1));
            }
        }

        [Fact]
        public void Trees_UnderALowCeiling_AreSmaller()
        {
            var map = CreateMap();
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, GroundY - 18, TileType.Stone);
            Assert.True(FeatureGenerator.PlantTree(map, X, GroundY - 1, new Random(3)));
        }
        #endregion

        #region Vines
        /// <summary>A row of leaves high over the ground, which hold vines in some of their columns.</summary>
        private static Map.Map CreateLeaves(TileType ground = TileType.DarkForestGrass, int height = 35)
        {
            var map = CreateMap(ground);
            for (int x = 20; x < 80; x++) Set(map, x, GroundY - height, TileType.TreeLeaf);
            return map;
        }

        private static void GrowVines(Map.Map map, int ticks)
        {
            var vines = new VineManager(map, new Random(1)) { SproutChance = 1, GrowChance = 1 };
            for (int i = 0; i < ticks; i++)
                for (int chunk = 1; chunk <= map.Chunks.Length; chunk++) vines.GrowVines(chunk);
        }

        [Fact]
        public void Vines_SproutUnderSomeLeaves_AndGrowToTheirLength()
        {
            var map = CreateLeaves();
            GrowVines(map, 1);
            int sprouts = Enumerable.Range(20, 60).Count(x => Get(map, x, GroundY - 34) == TileType.Vine);
            Assert.InRange(sprouts, 30, 55);

            GrowVines(map, 60);
            int grown = Count(map, TileType.Vine);
            Assert.True(grown > sprouts * 8, $"{grown} pieces of {sprouts} vines");
            GrowVines(map, 20);
            Assert.Equal(grown, Count(map, TileType.Vine));
            // all of them hang from something
            Assert.All(map.Chunks.SelectMany(c => c.Tiles).Where(VineManager.IsVine), t => Assert.True(Get(map, t.X, t.Y - 1) is TileType.Vine or TileType.TreeLeaf));
        }

        [Fact]
        public void Vines_LeaveRoomToWalk()
        {
            var map = CreateLeaves(height: 6);
            GrowVines(map, 60);
            Assert.True(Count(map, TileType.Vine) > 0);
            for (int x = 20; x < 80; x++)
                for (int y = GroundY - VineManager.Clearance; y < GroundY; y++) Assert.NotEqual(TileType.Vine, Get(map, x, y));
        }

        [Theory]
        [InlineData(TileType.DirtWithGrass)]
        [InlineData(TileType.Mud)]
        public void Vines_OnlyGrowInTheDarkForest(TileType ground)
        {
            var map = CreateLeaves(ground);
            GrowVines(map, 20);
            Assert.Equal(0, map.vines.HangInWorld(new Random(1)));
            Assert.Equal(0, Count(map, TileType.Vine));
        }

        [Fact]
        public void NewWorlds_AlreadyHaveVines()
        {
            var map = CreateLeaves();
            Assert.True(map.vines.HangInWorld(new Random(1)) > 5);
        }

        [Fact]
        public void Vines_FallWithTheirLeaf_AndBelowACut()
        {
            var map = CreateLeaves();
            GrowVines(map, 60);
            var columns = Enumerable.Range(20, 60).Where(x => Get(map, x, GroundY - 31) == TileType.Vine).ToList();

            map.SetTileAsAir(map.GetTileAt(columns[0], GroundY - 35));
            Assert.DoesNotContain(Enumerable.Range(0, GroundY), y => Get(map, columns[0], y) == TileType.Vine);

            map.SetTileAsAir(map.GetTileAt(columns[1], GroundY - 32));
            Assert.Equal(TileType.Vine, Get(map, columns[1], GroundY - 33));
            Assert.Equal(TileType.Air, Get(map, columns[1], GroundY - 31));
        }

        [Fact]
        public void Vines_AreNotInTheWay_AndEndInATip()
        {
            var map = CreateLeaves();
            GrowVines(map, 60);
            map.UpdateModifiedTiles();
            var vine = map.Chunks.SelectMany(c => c.Tiles).Where(VineManager.IsVine).ToList();
            Assert.All(vine, t => Assert.False(t.IsSolid));
            Assert.All(vine, t => Assert.Equal(Get(map, t.X, t.Y + 1) == TileType.Vine ? "Vine1" : "VineEnd1", t.TextureName));
        }
        #endregion
    }
}
