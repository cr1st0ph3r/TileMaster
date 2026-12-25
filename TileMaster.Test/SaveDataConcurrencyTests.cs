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
                Assert.Equal((int)(i < 3 ? TileType.Stone : TileType.Air), SaveDataManager.LoadChunk(i + 1).Tiles[local].TileId);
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
                    Assert.NotNull(SaveDataManager.LoadChunk(n + 1));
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
    }
}
