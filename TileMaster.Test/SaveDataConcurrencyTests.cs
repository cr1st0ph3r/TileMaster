using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class SaveDataConcurrencyTests
    {
        [Fact]
        public void ChunksOutOfRange_AreUnloaded_AndInTheNextSave()
        {
            var map = TestHelper.CreateTestMap(10, 1);
            map.mapManager.SaveMap();
            foreach (var chunk in map.Chunks) chunk.HasBeenModified = false;
            for (int i = 0; i < 3; i++) map.SetTile(map.GetTileAt(i * Global.ChunkSize + 5, 5), (int)TileType.Stone);

            map.mapManager.UpdateChunks(new Vector2((9 * Global.ChunkSize + 5) * Global.TileSize, 5 * Global.TileSize));

            for (int i = 0; i < 10; i++) Assert.Equal(i < 6, map.Chunks[i] == null);
            map.mapManager.SaveMap();
            int local = Map.Map.GlobalToLocalIndex(5, 5);
            for (int i = 0; i < 6; i++)
            {
                Assert.Equal((int)(i < 3 ? TileType.Stone : TileType.Air), SaveDataManager.LoadChunk(i + 1, map.ChunksPerRow).Tiles[local].TileId);
            }
        }

        /// <summary>
        /// Chunks load in the background while the world is saved. Both use the
        /// same file, so a save must not crash and a load must not come back empty.
        /// </summary>
        [Fact]
        public async Task SavingAndLoadingChunksAtTheSameTime_NeitherFails()
        {
            var map = TestHelper.CreateTestMap(2, 2);
            var worldData = new WorldData { WorldWidth = 2, WorldHeight = 2 };
            var chunks = Enumerable.Range(0, map.Chunks.Length).ToDictionary(i => i + 1, i => map.Chunks[i]);
            SaveDataManager.SaveGame(worldData, chunks);

            using var stop = new CancellationTokenSource();
            int loads = 0;
            var loaders = Enumerable.Range(0, 4).Select(n => Task.Run(() =>
            {
                while (!stop.IsCancellationRequested)
                {
                    Assert.NotNull(SaveDataManager.LoadChunk(n + 1, map.ChunksPerRow));
                    Interlocked.Increment(ref loads);
                }
            })).ToArray();

            try
            {
                SpinWait.SpinUntil(() => Volatile.Read(ref loads) > 0 || loaders.Any(t => t.IsFaulted), 5000);
                for (int i = 0; i < 40; i++)
                {
                    SaveDataManager.SaveGame(worldData, new Dictionary<int, Chunk> { { 1, map.Chunks[0] } });
                }
            }
            finally
            {
                stop.Cancel();
                await Task.WhenAll(loaders);
            }

            Assert.True(loads > 0);
        }

        /// <summary>An antivirus opens the file for a moment after each save, and Windows doesn't let anyone replace it meanwhile.</summary>
        [Fact]
        public async Task SavingWhileAnotherProgramReadsTheFile_WaitsForIt()
        {
            var map = TestHelper.CreateTestMap(2, 2);
            var worldData = new WorldData { WorldWidth = 2, WorldHeight = 2 };
            SaveDataManager.SaveGame(worldData, new Dictionary<int, Chunk> { { 1, map.Chunks[0] } });

            var tile = map.Chunks[0].Tiles[0];
            tile.TileId = (int)TileType.Stone;
            tile.IsOccupied = true;
            Task saving;
            using (File.Open(Path.Combine(Global.SaveDataFolderName, SaveDataManager.CurrentWorld + ".tlm"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                saving = Task.Run(() => SaveDataManager.SaveGame(worldData, new Dictionary<int, Chunk> { { 1, map.Chunks[0] } }));
                await Task.Delay(300);
                Assert.False(saving.IsCompleted);
            }
            await saving;

            Assert.Equal((int)TileType.Stone, SaveDataManager.LoadChunk(1, map.ChunksPerRow).Tiles[0].TileId);
        }
    }
}
