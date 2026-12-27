using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;
using Xunit.Abstractions;

namespace TileMaster.Test
{
    /// <summary>The plants that are collected for their products.</summary>
    public class PlantTests
    {
        private const int GroundY = 45;
        private const int X = 48;
        private readonly ITestOutputHelper _output;

        public PlantTests(ITestOutputHelper output)
        {
            _output = output;
        }

        /// <param name="depth">How far the floor is below the surface, in tiles.</param>
        private static Map.Map CreateMap(TileType floor, int depth = 0)
        {
            var map = TestHelper.CreateTestMap(3, 2, GroundY - depth);
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, GroundY, floor);
            return map;
        }

        private static void Set(Map.Map map, int x, int y, TileType type) => map.SetTile(map.GetTileAt(x, y), (int)type);

        private static TileType Get(Map.Map map, int x, int y) => (TileType)map.GetTileAt(x, y).TileId;

        private static List<CollisionTile> FindPlants(Map.Map map) =>
            map.Chunks.SelectMany(c => c.Tiles).Where(t => PlantSpecies.IsPlant(t.TileId)).ToList();

        private static PlantManager CreateManager(Map.Map map, double spawnRate = 1000000) => new PlantManager(map, new Random(1)) { SpawnRate = spawnRate };

        private static void Tick(Map.Map map, PlantManager plants, double ticks = 1)
        {
            for (int id = 1; id <= map.Chunks.Length; id++) plants.GrowPlants(id, ticks);
        }

        private static bool UseSeed(Map.Map map, Items seed, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            return map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)seed].TileId);
        }

        [Theory]
        [InlineData(TileType.DirtWithGrass, 0, TileType.Sunpetal)]
        [InlineData(TileType.FungalGrass, 150, TileType.Emberbloom)]
        [InlineData(TileType.Stone, 150, TileType.Paleroot)]
        [InlineData(TileType.Dirt, 150, TileType.Paleroot)]
        [InlineData(TileType.BlueMoss, 150, TileType.Paleroot)]
        [InlineData(TileType.Stone, 0, null)]
        [InlineData(TileType.Stone, 310, null)] // the underworld
        [InlineData(TileType.Sand, 0, null)]
        [InlineData(TileType.StoneBrick, 150, null)]
        public void WildPlants_AppearOnTheirGround_AwayFromEachOther(TileType floor, int depth, TileType? expected)
        {
            var map = CreateMap(floor, depth);
            Tick(map, CreateManager(map));

            var plants = FindPlants(map);
            if (expected == null)
            {
                Assert.Empty(plants);
                return;
            }
            Assert.True(plants.Count > 1);
            Assert.All(plants, p => Assert.Equal((expected.Value, GroundY - 1), ((TileType)p.TileId, p.Y)));
            var columns = plants.Select(p => p.X).Order().ToList();
            Assert.All(columns.Zip(columns.Skip(1)), pair => Assert.True(pair.Second - pair.First > PlantManager.Spacing));
        }

        [Fact]
        public void WildPlants_ReplaceTallGrass_ButNothingElse()
        {
            var map = CreateMap(TileType.DirtWithGrass);
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, GroundY - 1, TileType.TallGrass);
            Tick(map, CreateManager(map));
            Assert.NotEmpty(FindPlants(map));

            map = CreateMap(TileType.DirtWithGrass);
            for (int x = 0; x < map.TilesWide; x++)
            {
                if (x % 4 == 0) Set(map, x, GroundY - 1, TileType.Sapling);
                else if (x % 4 == 1) map.water.SetWater(map.GetTileAt(x, GroundY - 1), WaterManager.Full);
                else if (x % 4 == 2) map.GetTileAt(x, GroundY - 1).PlacedItem = Global.ReferenceItems[(int)Items.Torch];
                else Map.Map.SetSlope(map.GetTileAt(x, GroundY), 0);
            }
            Tick(map, CreateManager(map));
            Assert.Empty(FindPlants(map));
        }

        [Fact]
        public void CollectedPlant_IsReplaced_AfterAWhile_AlsoWhenTallGrassGrewThere()
        {
            var map = CreateMap(TileType.DirtWithGrass);
            for (int x = 0; x < map.TilesWide; x++) Set(map, x, GroundY - 1, TileType.TallGrass);
            var plants = CreateManager(map, 1);

            Tick(map, plants);
            Assert.True(FindPlants(map).Count <= 1); // rare

            // Hours, as for a chunk that was not loaded. They don't fill the ground
            for (int i = 0; i < 10; i++) Tick(map, plants, 1000);
            int before = FindPlants(map).Count;
            Assert.InRange(before, 2, map.TilesWide / PlantManager.Spacing);

            foreach (var plant in FindPlants(map)) Set(map, plant.X, plant.Y, TileType.TallGrass);
            for (int i = 0; i < 10; i++) Tick(map, plants, 1000);
            Assert.True(FindPlants(map).Count >= 2);
        }

        [Fact]
        public void WildPlants_WaitForTheChunksAroundToBeLoaded()
        {
            var map = CreateMap(TileType.DirtWithGrass);
            int right = map.GetTileAt(map.TilesWide - 1, GroundY).ChunkId;
            map.Chunks[right - 1] = null;
            CreateManager(map).GrowPlants(right - 1);

            var plants = map.Chunks.Where(c => c != null).SelectMany(c => c.Tiles).Where(t => PlantSpecies.IsPlant(t.TileId)).ToList();
            Assert.NotEmpty(plants);
            Assert.All(plants, p => Assert.True(p.X + PlantManager.Spacing < 2 * Global.ChunkSize));
        }

        [Fact]
        public void Growth_AlsoMakesWildPlantsAppear()
        {
            var map = CreateMap(TileType.DirtWithGrass);
            map.plants.SpawnRate = 1000000;
            for (int i = 0; i < 60; i++) map.UpdatePlants(0.1);
            Assert.NotEmpty(FindPlants(map));
        }

        [Fact]
        public void Lava_BurnsPlants()
        {
            var map = CreateMap(TileType.Stone, 150);
            Set(map, X, GroundY - 1, TileType.Paleroot);
            map.water.SetWater(map.GetTileAt(X, GroundY - 1), WaterManager.Full, true);
            Tick(map, CreateManager(map, 0));
            Assert.Empty(FindPlants(map));
            Assert.Empty(map.UpdateModifiedTiles());
        }

        [Theory]
        [InlineData(Items.SunpetalSeed, TileType.DirtWithGrass, TileType.SunpetalSprout, TileType.Sunpetal)]
        [InlineData(Items.PalerootSeed, TileType.Stone, TileType.PalerootSprout, TileType.Paleroot)]
        [InlineData(Items.PalerootSeed, TileType.Dirt, TileType.PalerootSprout, TileType.Paleroot)]
        [InlineData(Items.EmberbloomSeed, TileType.FungalGrass, TileType.EmberbloomSprout, TileType.Emberbloom)]
        public void Seed_BecomesASprout_AndThenAPlant_WithoutMuchRoom(Items seed, TileType floor, TileType sprout, TileType grown)
        {
            foreach (int y in new[] { GroundY, GroundY - 1 })
            {
                var map = CreateMap(floor);
                Set(map, X, GroundY - 2, TileType.StoneBrick);
                Assert.True(UseSeed(map, seed, X, y));
                Assert.Equal(sprout, Get(map, X, GroundY - 1));
                Assert.False(UseSeed(map, seed, X, y));

                var species = PlantSpecies.FromSprout((int)sprout);
                map.saplings.Update(species.MinGrowTime - 1);
                Assert.Equal(sprout, Get(map, X, GroundY - 1));
                map.saplings.Update(species.MaxGrowTime);
                Assert.Equal(grown, Get(map, X, GroundY - 1));
                Assert.Empty(map.saplings.TimeLeft);
            }
        }

        [Theory]
        [InlineData(Items.SunpetalSeed, TileType.Stone)]
        [InlineData(Items.SunpetalSeed, TileType.FungalGrass)]
        [InlineData(Items.PalerootSeed, TileType.DirtWithGrass)]
        [InlineData(Items.PalerootSeed, TileType.Sand)]
        [InlineData(Items.EmberbloomSeed, TileType.DirtWithGrass)]
        [InlineData(Items.EmberbloomSeed, TileType.Mud)]
        public void Seed_IsNotPlantedAnywhereElse(Items seed, TileType floor)
        {
            var map = CreateMap(floor);
            Assert.False(UseSeed(map, seed, X, GroundY));
            Assert.False(UseSeed(map, seed, X, GroundY - 1));
            Assert.False(UseSeed(map, seed, X, GroundY - 5));
        }

        [Fact]
        public void Sprout_InAnUnloadedChunk_GrowsWhenItIsBack()
        {
            var map = CreateMap(TileType.DirtWithGrass);
            Assert.True(UseSeed(map, Items.SunpetalSeed, X, GroundY));
            int chunk = map.GetTileAt(X, GroundY - 1).ChunkId - 1;
            var unloaded = map.Chunks[chunk];

            map.Chunks[chunk] = null;
            map.saplings.Update(10000);
            map.Chunks[chunk] = unloaded;
            Assert.Equal(TileType.SunpetalSprout, Get(map, X, GroundY - 1));
            map.saplings.Update(1);
            Assert.Equal(TileType.Sunpetal, Get(map, X, GroundY - 1));
        }

        [Theory]
        [InlineData(TileType.Sunpetal, "Sunpetal")]
        [InlineData(TileType.Paleroot, "Paleroot")]
        [InlineData(TileType.Emberbloom, "Emberbloom")]
        public void GrownPlant_GivesItsProduct_AndSometimesSeeds(TileType type, string product)
        {
            const int Plants = 2000;
            var map = CreateMap(TileType.Stone);
            var tile = map.GetTileAt(X, GroundY - 1);
            int products = 0, seeds = 0;
            for (int i = 0; i < Plants; i++)
            {
                Set(map, X, GroundY - 1, type);
                var drops = map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock);
                int seedCount = drops.Count(d => d.Name == product + " Seed");
                Assert.InRange(drops.Count - seedCount, 1, 2);
                Assert.InRange(seedCount, 0, 2);
                Assert.All(drops, d => Assert.StartsWith(product, d.Name));
                products += drops.Count - seedCount;
                seeds += seedCount;
            }
            Assert.InRange(products / (double)Plants, 1.4, 1.6);
            Assert.InRange(seeds / (double)Plants, 0.65, 0.85); // not enough to live off a farm alone
        }

        [Fact]
        public void Sprout_OnlyGivesItsSeedBack()
        {
            var map = CreateMap(TileType.DirtWithGrass);
            Assert.True(UseSeed(map, Items.SunpetalSeed, X, GroundY));
            var tile = map.GetTileAt(X, GroundY - 1);
            Assert.Equal("Sunpetal Seed", Assert.Single(map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock)).Name);
            Assert.Empty(map.saplings.TimeLeft);
        }

        [Fact]
        public void Plant_DropsWhatItGives_WhenItsGroundIsMinedOrMadeASlope()
        {
            var map = CreateMap(TileType.Dirt);
            var ground = map.GetTileAt(X, GroundY);

            Set(map, X, GroundY - 1, TileType.Paleroot);
            Assert.Equal("Dirt", Assert.Single(map.PerformActionOnTile(ground.ChunkId, ground.GlobalId, ToolAction.MineBlock)).Name);
            Assert.Empty(FindPlants(map));
            Assert.Contains(map.UpdateModifiedTiles(), d => d.Item.Name == "Paleroot");

            Set(map, X, GroundY, TileType.Dirt);
            Set(map, X, GroundY - 1, TileType.Paleroot);
            map.HammerTile(ground);
            Assert.True(ground.IsSlope);
            Assert.Empty(FindPlants(map));
            Assert.Contains(map.UpdateModifiedTiles(), d => d.Item.Name == "Paleroot");
        }

        [Fact]
        public void Plants_AreNotReplaced_ByWhatIsPlacedOrGrows()
        {
            var map = CreateMap(TileType.DirtWithGrass);
            Set(map, X, GroundY - 1, TileType.Sunpetal);
            var tile = map.GetTileAt(X, GroundY - 1);

            Assert.False(map.PlaceTile(tile.ChunkId, tile.GlobalId, (int)TileType.Stone));
            Assert.False(UseSeed(map, Items.TreeSeed, X, GroundY));
            foreach (var item in new[] { Items.Torch, Items.CraftingTable, Items.WoodenDoor })
                Assert.False(map.PlaceItem(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)item]));
            Assert.False(FeatureGenerator.PlantTree(map, X, GroundY - 1, new Random(1)));
            map.grass.TallGrassChance = 1;
            map.grass.GrowGrass(tile.ChunkId);
            Assert.Equal(TileType.Sunpetal, Get(map, X, GroundY - 1));
        }

        [Fact]
        public void Data_IsComplete()
        {
            TestHelper.Initialize();
            foreach (var species in PlantSpecies.All)
            {
                foreach (var type in new[] { species.Grown, species.Sprout })
                {
                    Assert.Equal(type.ToString(), Global.ReferenceTiles[(int)type].Name);
                    Assert.True(Global.AtlasMap.ContainsKey(type + "1"));
                    Assert.True(ExploredMap.HasColor(type));
                }
            }
            for (int id = (int)Items.Sunpetal; id <= (int)Items.EmberbloomSeed; id++)
            {
                Assert.Equal(((Items)id).ToString(), Global.ReferenceItems[id].Name.Replace(" ", ""));
            }
        }

        /// <summary>Uses the save files, so it must not run at the same time as other tests that do.</summary>
        [Fact]
        public void NewWorld_HasSomeOfEachPlant()
        {
            TestHelper.Initialize();
            string world = SaveDataManager.CurrentWorld;
            SaveDataManager.CurrentWorld = "Plant test";
            try
            {
                var map = new Map.Map();
                map.SetSize(WorldSize.Small.Width, WorldSize.Small.Height);
                map.mapManager.GenerateMap();

                var counts = PlantSpecies.All.ToDictionary(s => s, _ => 0);
                for (int id = 1; id <= WorldSize.Small.Width * WorldSize.Small.Height; id++)
                {
                    foreach (var tile in SaveDataManager.LoadChunk(id, map.ChunksPerRow).Tiles)
                    {
                        foreach (var species in PlantSpecies.All) if (tile.TileId == (int)species.Grown) counts[species]++;
                    }
                }
                foreach (var (species, count) in counts) _output.WriteLine($"{species.Grown}: {count}");
                Assert.All(counts, c => Assert.InRange(c.Value, 1, 400));
            }
            finally
            {
                File.Delete(Path.Combine(Global.SaveDataFolderName, "Plant test.tlm"));
                SaveDataManager.CurrentWorld = world;
            }
        }
    }
}
