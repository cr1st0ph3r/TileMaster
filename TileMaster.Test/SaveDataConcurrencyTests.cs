using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class SaveDataConcurrencyTests
    {
        /// <summary>
        /// Chunks load in the background while modified ones are saved as they go out of range. Both use the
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
