using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>A save is the whole world at one moment, and a crash at any time leaves a complete one.</summary>
    public class WorldSnapshotTests : IDisposable
    {
        private const string World = "Snapshot test";
        private static readonly string WorldFile = Path.Combine(Global.SaveDataFolderName, World + ".tlm");

        private readonly Map.Map _map;
        private readonly Player _player = new();

        public WorldSnapshotTests()
        {
            _map = TestHelper.CreateTestMap(12, 1);
            _map.explored.Reset(_map.TilesWide, _map.TilesHigh);
            SaveDataManager.CurrentWorld = World;
            DeleteFiles();
            _player.ActionBar[0] = new InventoryItem(Global.ReferenceItems[(int)Items.CopperPickaxe], 1);
            _map.mapManager.SaveMap(_player);
        }

        public void Dispose()
        {
            DeleteFiles();
            SaveDataManager.CurrentWorld = SaveDataManager.FirstWorld;
        }

        private static void DeleteFiles()
        {
            File.Delete(WorldFile);
            File.Delete(WorldFile + ".tmp");
        }

        /// <summary>Loads what is around a chunk and unloads the rest.</summary>
        private void WalkTo(int chunk)
        {
            _map.mapManager.UpdateChunks(new Vector2((chunk * Global.ChunkSize + 5) * Global.TileSize, 5 * Global.TileSize));
            bool loaded = SpinWait.SpinUntil(() =>
            {
                _map.mapManager.ProcessPendingChunks();
                return Enumerable.Range(chunk - 3, 7).Where(i => i >= 0 && i < 12).All(i => _map.Chunks[i] != null);
            }, 10000);
            Assert.True(loaded, "the chunks were not loaded");
        }

        [Fact]
        public void ChunksNearTheScreen_GoInAtOnce_AndTheOthersOneAtATime()
        {
            WalkTo(11);
            int[] Missing() => Enumerable.Range(2, 7).Where(i => _map.Chunks[i] == null).ToArray();
            Assert.Equal(new[] { 2, 3, 4, 5, 6, 7 }, Missing());

            _map.mapManager.UpdateChunks(new Vector2((5 * Global.ChunkSize + 5) * Global.TileSize, 5 * Global.TileSize));
            var queue = (System.Collections.ICollection)typeof(MapManager)
                .GetField("_loadedChunksQueue", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(_map.mapManager)!;
            Assert.True(SpinWait.SpinUntil(() => queue.Count == 6, 10000), "the chunks were not loaded");

            var screen = new Rectangle(5 * Global.ChunkSize, 0, Global.ChunkSize, 20);
            for (int left = 2; left >= 0; left--)
            {
                _map.mapManager.ProcessPendingChunks(screen);
                Assert.Equal(left, Missing().Length);
                Assert.DoesNotContain(Missing(), i => i is 4 or 5 or 6);
            }
        }

        [Fact]
        public void Arriving_HasTheChunksOfTheScreenAtOnce()
        {
            WalkTo(11);
            var screen = new Rectangle(2 * Global.ChunkSize, 0, 2 * Global.ChunkSize, 20);
            _map.mapManager.LoadAround(new Vector2((3 * Global.ChunkSize) * Global.TileSize, 5 * Global.TileSize), screen);
            Assert.All(new[] { 1, 2, 3, 4 }, i => Assert.NotNull(_map.Chunks[i]));
            Assert.Null(_map.Chunks[11]);
        }

        [Fact]
        public void Arriving_DoesNotWaitForChunksThatCantBeRead()
        {
            WalkTo(11);
            SaveDataManager.CurrentWorld = World; // or the file would stay open, and could still be read
            File.Delete(WorldFile);
            var waited = System.Diagnostics.Stopwatch.StartNew();
            _map.mapManager.LoadAround(new Vector2(5, 5) * Global.TileSize, new Rectangle(0, 0, 40, 20));
            Assert.True(waited.ElapsedMilliseconds < 1500, $"{waited.ElapsedMilliseconds} ms");
        }

        private void PlaceStone() => _map.SetTile(_map.GetTileAt(5, 5), (int)TileType.Stone);

        private static int GetSavedTile() => SaveDataManager.LoadChunk(1, 12).Tiles[Map.Map.GlobalToLocalIndex(5, 5)].TileId;

        /// <summary>It was read again for each chunk, and the garbage collector stopped the game while walking.</summary>
        [Fact]
        public void LoadingAChunk_DoesNotReadTheListOfAllChunksAgain()
        {
            // As many chunks as a big world has, all without a list of their own
            var bytes = SaveDataManager.SerializeChunk(_map.Chunks[0]);
            using (var archive = System.IO.Compression.ZipFile.Open(WorldFile, System.IO.Compression.ZipArchiveMode.Update))
            {
                for (int id = 13; id <= 4608; id++) archive.CreateEntry($"chunks/{id}.bin");
            }

            static long Measure(Action action)
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                action();
                return GC.GetAllocatedBytesForCurrentThread() - before;
            }
            SaveDataManager.LoadChunk(1, 12); // opens the file
            long tiles = Measure(() => SaveDataManager.DeserializeChunk(bytes, 2, 12));
            long loading = Measure(() => SaveDataManager.LoadChunk(2, 12));
            Assert.True(loading < tiles * 1.5, $"{loading} bytes to load a chunk of {tiles}");
        }

        [Fact]
        public void ChunkLoadedAfterASave_IsTheNewOne()
        {
            Assert.Equal((int)TileType.Air, GetSavedTile()); // the file stays open
            PlaceStone();
            _map.mapManager.SaveMap(_player);
            Assert.Equal((int)TileType.Stone, GetSavedTile());
        }

        [Fact]
        public void ChunkLoadedFromAnotherWorld_IsNotTheOneOfTheLast()
        {
            const string other = World + " 2";
            PlaceStone();
            _map.mapManager.SaveMap(_player);
            File.Copy(WorldFile, Path.Combine(Global.SaveDataFolderName, other + ".tlm"), overwrite: true);
            try
            {
                _map.SetTile(_map.GetTileAt(5, 5), (int)TileType.Dirt);
                _map.mapManager.SaveMap(_player);
                Assert.Equal((int)TileType.Dirt, GetSavedTile());

                SaveDataManager.CurrentWorld = other;
                Assert.Equal((int)TileType.Stone, GetSavedTile());
            }
            finally
            {
                SaveDataManager.CurrentWorld = World;
                File.Delete(Path.Combine(Global.SaveDataFolderName, other + ".tlm"));
            }
        }

        private static int CountSavedPickaxes()
        {
            var map = new Map.Map();
            map.mapManager.LoadMap(); // brings back the containers
            var player = SaveDataManager.LoadPlayerData();
            return player.ActionBar.Values.Concat(player.GroundItems.Select(item => item.Stack))
                .Concat(map.containers.Containers.Values.SelectMany(container => container.Items.Values))
                .Count(stack => stack?.ItemId == (int)Items.CopperPickaxe);
        }

        [Fact]
        public void CrashAfterMovingAnItemToAChestAndWalkingAway_LeavesOneOfIt()
        {
            _map.containers.CreateContainer().Items[0] = _player.ActionBar[0];
            _player.ActionBar[0] = null;
            PlaceStone();
            WalkTo(9);

            Assert.Equal(1, CountSavedPickaxes());
        }

        [Fact]
        public void ItemMovedToAChest_IsSavedOnce()
        {
            _map.containers.CreateContainer().Items[0] = _player.ActionBar[0];
            _player.ActionBar[0] = null;
            _map.mapManager.SaveMap(_player);

            Assert.Equal(1, CountSavedPickaxes());
            Assert.Null(SaveDataManager.LoadPlayerData().ActionBar[0]);
        }

        [Fact]
        public void ItemAtTheCursor_IsSavedOnTheGround()
        {
            _player.CursorItem = _player.ActionBar[0];
            _player.ActionBar[0] = null;
            _map.mapManager.SaveMap(_player);

            Assert.Equal(1, CountSavedPickaxes());
            Assert.Equal("Copper Pickaxe", Assert.Single(SaveDataManager.LoadPlayerData().GroundItems).Stack.Item.Name);
        }

        [Fact]
        public void ChangesAfterTheSnapshot_AreLeftForTheNextSave()
        {
            PlaceStone();
            var snapshot = _map.mapManager.TakeSnapshot(_player, onlyModified: true);
            _map.SetTile(_map.GetTileAt(5, 5), (int)TileType.Dirt);
            _player.ActionBar[0] = null;

            _map.mapManager.WriteSnapshot(snapshot);
            Assert.Equal((int)TileType.Stone, GetSavedTile());
            Assert.NotNull(SaveDataManager.LoadPlayerData().ActionBar[0]);

            _map.mapManager.WriteSnapshot(_map.mapManager.TakeSnapshot(_player, onlyModified: true));
            Assert.Equal((int)TileType.Dirt, GetSavedTile());
            Assert.Null(SaveDataManager.LoadPlayerData().ActionBar[0]);
        }

        [Fact]
        public void ChunkUnloadedWhileASaveIsWritten_KeepsItsLaterChanges()
        {
            PlaceStone();
            var snapshot = _map.mapManager.TakeSnapshot(_player, onlyModified: true);
            _map.SetTile(_map.GetTileAt(5, 5), (int)TileType.Dirt);
            WalkTo(9);
            _map.mapManager.WriteSnapshot(snapshot);

            WalkTo(0);
            Assert.Equal((int)TileType.Dirt, _map.GetTileAt(5, 5).TileId);
        }

        [Fact]
        public void WalkingAwayAndBack_KeepsChanges_WithoutWritingTheFile()
        {
            var before = File.ReadAllBytes(WorldFile);
            PlaceStone();

            WalkTo(9);
            Assert.Null(_map.Chunks[0]);
            WalkTo(0);

            Assert.Equal((int)TileType.Stone, _map.GetTileAt(5, 5).TileId);
            Assert.Equal((5, 5), (_map.GetTileAt(5, 5).X, _map.GetTileAt(5, 5).Y));
            Assert.Equal(before, File.ReadAllBytes(WorldFile));

            // It didn't change since it was loaded again, but still has to be saved
            _map.mapManager.WriteSnapshot(_map.mapManager.TakeSnapshot(_player, onlyModified: true));
            Assert.Equal((int)TileType.Stone, GetSavedTile());
        }

        [Fact]
        public void FailedSave_KeepsTheLastOne_AndTheNextHasEverything()
        {
            var before = File.ReadAllBytes(WorldFile);
            PlaceStone();
            // Another program is reading the file, so it can't be replaced
            using (File.Open(WorldFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var snapshot = _map.mapManager.TakeSnapshot(_player, onlyModified: true);
                Assert.ThrowsAny<Exception>(() => _map.mapManager.WriteSnapshot(snapshot));
            }
            Assert.Equal(before, File.ReadAllBytes(WorldFile));

            _map.mapManager.WriteSnapshot(_map.mapManager.TakeSnapshot(_player, onlyModified: true));
            Assert.Equal((int)TileType.Stone, GetSavedTile());
        }

        [Fact]
        public void SaveThatWasInterrupted_IsIgnored()
        {
            File.WriteAllText(WorldFile + ".tmp", "half a world");
            Assert.Equal(1, CountSavedPickaxes());
            Assert.DoesNotContain(SaveDataManager.GetWorlds(), world => world.FileName.EndsWith(".tlm"));

            PlaceStone();
            _map.mapManager.SaveMap(_player);
            Assert.Equal((int)TileType.Stone, GetSavedTile());
            Assert.False(File.Exists(WorldFile + ".tmp"));
        }

        [Fact]
        public void WorldOfANewerVersion_IsNotOpened()
        {
            Assert.Equal(SaveDataManager.CurrentVersion, SaveDataManager.LoadGame().Version);

            using (var archive = System.IO.Compression.ZipFile.Open(WorldFile, System.IO.Compression.ZipArchiveMode.Update))
            {
                archive.GetEntry("worlddata.json")!.Delete();
                using var writer = new StreamWriter(archive.CreateEntry("worlddata.json").Open());
                writer.Write($"{{\"Version\":{SaveDataManager.CurrentVersion + 1},\"WorldWidth\":12,\"WorldHeight\":1}}");
            }
            Assert.Throws<InvalidDataException>(() => new Map.Map().mapManager.LoadMap());
        }

        [Fact]
        public void RemovingAnItemAcrossTwoChunks_MarksBothAsModified()
        {
            var item = Global.ReferenceItems.First(i => i.Width > 1 && i.IsPlaceable && !i.IsTile && !i.IsDoor);
            int x = Global.ChunkSize - 1; // the rest of it is in the second chunk
            for (int i = 0; i < item.Width; i++) _map.SetTile(_map.GetTileAt(x + i, 10 + item.Height), (int)TileType.Stone);
            Assert.True(_map.PlaceItem(1, _map.GetTileAt(x, 10).GlobalId, item));
            _map.Chunks[0].HasBeenModified = _map.Chunks[1].HasBeenModified = false;

            var pickaxe = Global.ReferenceItems[(int)Items.CopperPickaxe];
            Assert.NotEmpty(TestHelper.Mine(_map, _map.GetTileAt(x, 10), pickaxe));

            Assert.Equal(Point.Zero, _map.GetTileAt(x + 1, 10).MultiTileOffset);
            Assert.True(_map.Chunks[0].HasBeenModified);
            Assert.True(_map.Chunks[1].HasBeenModified);
        }
    }
}
