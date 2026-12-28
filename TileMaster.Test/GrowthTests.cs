using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>Chunks that are not loaded make up for the time once they are back.</summary>
    public class GrowthTests : IDisposable
    {
        private const string World = "Growth test";
        private const int GroundY = 10;
        private readonly Map.Map _map = TestHelper.CreateTestMap(12, 1);

        public GrowthTests()
        {
            _map.explored.Reset(_map.TilesWide, _map.TilesHigh);
            _map.grass.TallGrassChance = 0;
            _map.plants.SpawnRate = 0;
            SaveDataManager.CurrentWorld = World;
            DeleteFiles();
        }

        public void Dispose()
        {
            DeleteFiles();
            SaveDataManager.CurrentWorld = SaveDataManager.FirstWorld;
        }

        private static void DeleteFiles()
        {
            Directory.CreateDirectory(Global.SaveDataFolderName);
            File.Delete(Path.Combine(Global.SaveDataFolderName, World + ".tlm"));
            File.Delete(Path.Combine(Global.SaveDataFolderName, World + ".tlm.tmp"));
        }

        /// <summary>A floor of dirt all over the first chunk, with grass at its left end.</summary>
        private void PlantGrass()
        {
            for (int x = 0; x < Global.ChunkSize; x++) _map.SetTile(_map.GetTileAt(x, GroundY), (int)(x == 0 ? TileType.DirtWithGrass : TileType.Dirt));
            _map.UpdateModifiedTiles();
        }

        private static void WalkTo(Map.Map map, int chunk)
        {
            map.mapManager.UpdateChunks(new Vector2((chunk * Global.ChunkSize + 5) * Global.TileSize, 5 * Global.TileSize));
            Assert.True(SpinWait.SpinUntil(() =>
            {
                map.mapManager.ProcessPendingChunks();
                return Enumerable.Range(chunk - 3, 7).Where(i => i is >= 0 and < 12).All(i => map.Chunks[i] != null);
            }, 10000), "the chunks were not loaded");
        }

        private static void Play(Map.Map map, double seconds)
        {
            for (int step = 0; step < seconds * 60; step++)
            {
                map.UpdatePlants(1.0 / 60);
                map.UpdateModifiedTiles();
            }
        }

        private static int CountGrass(Map.Map map) =>
            Enumerable.Range(0, Global.ChunkSize).Count(x => map.GetTileAt(x, GroundY).TileId == (int)TileType.DirtWithGrass);

        [Fact]
        public void GrassOfAChunkThatWasAway_GrowsAsManyTilesAsItMissed_ThenGoesOnAsUsual()
        {
            _map.grass.SpreadChance = 1;
            PlantGrass();
            _map.mapManager.SaveMap(); // the other chunks have to be somewhere to be loaded from

            WalkTo(_map, 9);
            Play(_map, 4 * GrowthManager.Interval + 1);
            WalkTo(_map, 0);
            Assert.Equal(1, CountGrass(_map)); // not all at once

            Play(_map, 0.4); // 4 passes of 4 chunks, which take turns
            Assert.InRange(CountGrass(_map), 5, 6); // the usual tick may be among them
            Play(_map, 1);
            Assert.InRange(CountGrass(_map), 5, 6);
        }

        [Fact]
        public void HoweverLongItWasAway_TheWorkIsLimited()
        {
            _map.grass.SpreadChance = 1;
            PlantGrass();
            _map.mapManager.SaveMap();

            WalkTo(_map, 9);
            _map.UpdatePlants(100000);
            _map.UpdateModifiedTiles();
            WalkTo(_map, 0);
            Play(_map, 2);
            Assert.InRange(CountGrass(_map), 1 + GrowthManager.MaxCatchUpPasses, 2 + GrowthManager.MaxCatchUpPasses);
        }

        [Fact]
        public void AChunkThatWasAway_GrowsAboutAsMuchAsOneThatStayed()
        {
            // Always the same random numbers, and enough runs for the averages to be close to the real ones, about 1.2 and 1.14
            const int Runs = 600;
            var grass = new GrassManager(_map, new Random(1)) { TallGrassChance = 0 };

            // 60 ticks, in 60 passes or in 10
            double Grow(int passes)
            {
                int total = 0;
                for (int run = 0; run < Runs; run++)
                {
                    PlantGrass();
                    for (int i = 0; i < passes; i++) grass.GrowGrass(1, 60.0 / passes);
                    total += CountGrass(_map) - 1;
                }
                return total / (double)Runs;
            }
            double stayed = Grow(60), away = Grow(GrowthManager.MaxCatchUpPasses);
            Assert.InRange(away, stayed * 0.7, stayed * 1.3);
        }

        [Fact]
        public void TimeAway_IsSaved_AlsoWhenItWasOnlyPartlyMadeUpFor()
        {
            _map.grass.SpreadChance = 0;
            PlantGrass();
            _map.mapManager.SaveMap();
            WalkTo(_map, 9);
            Play(_map, 6 * GrowthManager.Interval + 1);
            WalkTo(_map, 0);
            Play(_map, 7.5 / 60); // 8 steps for 4 chunks, so 2 of the 6 passes, in which nothing spreads
            _map.mapManager.SaveMap();

            var loaded = new Map.Map();
            loaded.mapManager.LoadMap();
            Assert.Equal(_map.growth.Time, loaded.growth.Time);
            loaded.grass.SpreadChance = 1;
            loaded.grass.TallGrassChance = 0;
            WalkTo(loaded, 0);
            Play(loaded, 0.5);
            Assert.InRange(CountGrass(loaded), 5, 6);
        }

        [Fact]
        public void SavesWithoutTheTimes_StartCountingWhenTheyAreLoaded()
        {
            var old = System.Text.Json.JsonSerializer.Deserialize<Map.WorldData>("{\"WorldWidth\":12,\"WorldHeight\":1}")!;
            _map.growth.Restore(old.PlayTime, old.LastGrown);
            _map.grass.SpreadChance = 1;
            PlantGrass();

            _map.growth.OnChunkLoaded(1);
            Play(_map, 0.2);
            Assert.InRange(CountGrass(_map), 1, 2);
        }
    }
}
