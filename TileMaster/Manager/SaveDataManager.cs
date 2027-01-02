using Microsoft.Xna.Framework;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;
using TileMaster.Model;

namespace TileMaster.Manager
{
    public class PlayerData
    {
        public float X { get; set; }
        public float Y { get; set; }
        public Layer Layer { get; set; }
        public Dictionary<int, InventoryItem> Inventory { get; set; }
        public Dictionary<int, InventoryItem> ActionBar { get; set; }
        /// <summary>Null in saves made before items could be worn.</summary>
        public Dictionary<int, InventoryItem> Equipment { get; set; }
        /// <summary>Null in saves made before items could stay on the ground.</summary>
        public List<GroundItem> GroundItems { get; set; }
        /// <summary>Null in saves made before there were ages.</summary>
        public Age? Age { get; set; }
        /// <summary>Null in saves made before there were levels.</summary>
        public int? Level { get; set; }
        public int Experience { get; set; }
        /// <summary>The points spent on each skill. Null in saves made before there were skills, which then have all their points left.</summary>
        public Dictionary<Skill, int> Skills { get; set; }
        /// <summary>The experience in each secondary skill. Null in saves made before there were any.</summary>
        public Dictionary<SkillTree, int> Practice { get; set; }
        /// <summary>Null in saves made before there were achievements.</summary>
        public PlayerRecords Records { get; set; }
        /// <summary>The ids of <see cref="Player.Companions"/>. Null in saves made before there were any.</summary>
        public List<int> Companions { get; set; }
    }

    /// <summary>An item that is not in the inventory yet, see <see cref="PickupManager"/>.</summary>
    public class GroundItem
    {
        public float X { get; set; }
        public float Y { get; set; }
        public InventoryItem Stack { get; set; }
    }

    /// <summary>A world that was saved, as listed in the menu.</summary>
    /// <param name="FileName">Its file in the folder of the saves, without extension.</param>
    /// <param name="Data">Null if the file can't be read.</param>
    public record SavedWorld(string FileName, System.DateTime LastPlayed, WorldData Data)
    {
        public string DisplayName => FileName == SaveDataManager.FirstWorld ? "World 1" : FileName;
    }

    /// <summary>
    /// A world at one moment, already turned into bytes. The game can go on changing the world while it is written.
    /// </summary>
    public sealed class WorldSnapshot
    {
        /// <summary>The file it belongs to. Another world may be the current one by the time it is written.</summary>
        internal string Path { get; init; }
        internal byte[] WorldData { get; init; }
        /// <summary>By their 1-based id. The chunks that are not here stay as they are in the file.</summary>
        internal IReadOnlyDictionary<int, byte[]> Chunks { get; init; }
        internal byte[] Containers { get; init; }
        internal byte[] Stations { get; init; }
        internal byte[] Explored { get; init; }
        /// <summary>If null, the one in the file stays.</summary>
        internal byte[] Player { get; init; }
    }

    public static class SaveDataManager
    {
        /// <summary>
        /// Written to every save, see <see cref="WorldData.Version"/>. Raise it when older versions of the game could not
        /// read the new saves.
        /// </summary>
        public const int CurrentVersion = 1;

        public static int Progress;

        /// <summary>The file of the only world there was before there could be several.</summary>
        public const string FirstWorld = "map";
        private const string WorldExtension = ".tlm";

        /// <summary>The world that is saved and loaded, see <see cref="SavedWorld.FileName"/>. Only change it while none is loaded.</summary>
        public static string CurrentWorld
        {
            get => _currentWorld;
            set
            {
                _currentWorld = value;
                CloseChunkArchive();
            }
        }
        private static string _currentWorld = FirstWorld;

        private static string WorldPath => GetWorldPath(CurrentWorld);

        private static string GetWorldPath(string fileName) => Path.Combine(Global.SaveDataFolderName, fileName + WorldExtension);

        /// <summary>All the saved worlds, the last one played first.</summary>
        public static List<SavedWorld> GetWorlds()
        {
            if (!Directory.Exists(Global.SaveDataFolderName)) return new List<SavedWorld>();

            return Directory.GetFiles(Global.SaveDataFolderName, "*" + WorldExtension)
                .Select(path => new SavedWorld(Path.GetFileNameWithoutExtension(path), File.GetLastWriteTime(path), TryReadWorldData(path)))
                .OrderByDescending(world => world.LastPlayed)
                .ToList();
        }

        /// <summary>A name for a new world that no other has: World 1, World 2 and so on.</summary>
        public static string GetNewWorldName()
        {
            // The first world is shown as World 1
            int number = File.Exists(GetWorldPath(FirstWorld)) ? 2 : 1;
            while (File.Exists(GetWorldPath($"World {number}"))) number++;
            return $"World {number}";
        }

        private static WorldData TryReadWorldData(string path)
        {
            try
            {
                using (new ArchiveAccess(write: false))
                using (var archive = ZipFile.OpenRead(path))
                {
                    return ReadWorldData(archive);
                }
            }
            catch (System.Exception e) when (e is IOException or InvalidDataException or JsonException or System.UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static WorldData ReadWorldData(ZipArchive archive)
        {
            var entry = archive.GetEntry("worlddata.json");
            if (entry == null) return null;

            using (var stream = entry.Open())
            {
                return JsonSerializer.Deserialize<WorldData>(stream, new JsonSerializerOptions { IncludeFields = true });
            }
        }

        /// <summary>
        /// Chunks are loaded on background threads while the world is saved. Loads may run together, and also while a save
        /// is being written, but not while it takes the place of the last one.
        /// </summary>
        private static readonly ReaderWriterLockSlim _archiveLock = new ReaderWriterLockSlim();

        /// <summary>
        /// Waits for its turn to use the save file and gives it up when disposed. Every access to the file
        /// must hold one, on a single thread (no await inside) and without nesting.
        /// </summary>
        private sealed class ArchiveAccess : System.IDisposable
        {
            private readonly bool _write;

            public ArchiveAccess(bool write)
            {
                _write = write;
                if (write) _archiveLock.EnterWriteLock();
                else _archiveLock.EnterReadLock();
            }

            public void Dispose()
            {
                if (_write) _archiveLock.ExitWriteLock();
                else _archiveLock.ExitReadLock();
            }
        }

        /// <summary>
        /// The world file that chunks are loaded from. It stays open between them: opening it reads the list of all the chunks
        /// of the world, which takes many times more memory than a chunk. Doing it for each one while the player walked made the
        /// garbage collector stop the game. Closed by <see cref="CloseChunkArchive"/>.
        /// </summary>
        private static ZipArchive _chunkArchive;
        private static string _chunkArchivePath;
        /// <summary>Held while <see cref="_chunkArchive"/> is used, which only one thread can do at a time. Taken after <see cref="ArchiveAccess"/>.</summary>
        private static readonly object _chunkArchiveLock = new object();

        /// <summary>Lets go of the file chunks are loaded from. The next one that is loaded opens it again.</summary>
        private static void CloseChunkArchive()
        {
            lock (_chunkArchiveLock)
            {
                _chunkArchive?.Dispose();
                _chunkArchive = null;
                _chunkArchivePath = null;
            }
        }

        /// <summary>Only one save is written at a time.</summary>
        private static readonly object _writeLock = new object();

        /// <summary>
        /// Saves chunks and everything else of the world but the player. What is not given stays as it is in the file.
        /// </summary>
        /// <param name="activeChunks">By their 1-based id. They are saved one at a time, in order.</param>
        /// <param name="map">Where the containers, the stations and what was explored are. If null, those in the file stay.</param>
        public static void SaveGame(WorldData worldData, IEnumerable<KeyValuePair<int, Chunk>> activeChunks, Map.Map map = null)
        {
            var chunks = activeChunks.Where(entry => entry.Value != null)
                .Select(entry => new KeyValuePair<int, byte[]>(entry.Key, SerializeChunk(entry.Value)));
            WriteWorld(WorldPath, SerializeWorldData(worldData), chunks, SerializeContainers(map), SerializeStations(map), map?.explored.GetSaveData(), null);
        }

        /// <summary>
        /// Takes a snapshot of the current world. Must be called on the thread that changes the world.
        /// </summary>
        /// <param name="chunks">See <see cref="SerializeChunk"/>. They must not change afterwards.</param>
        /// <param name="player">If null, the one in the file stays.</param>
        public static WorldSnapshot CreateSnapshot(WorldData worldData, IReadOnlyDictionary<int, byte[]> chunks, Map.Map map, Player player, List<GroundItem> groundItems) => new WorldSnapshot
        {
            Path = WorldPath,
            WorldData = SerializeWorldData(worldData),
            Chunks = chunks,
            Containers = SerializeContainers(map),
            Stations = SerializeStations(map),
            Explored = (byte[])map.explored.GetSaveData().Clone(),
            Player = player == null ? null : SerializePlayer(player, groundItems)
        };

        /// <summary>Writes a snapshot to its file. Can be called on any thread.</summary>
        public static void Write(WorldSnapshot snapshot) =>
            WriteWorld(snapshot.Path, snapshot.WorldData, snapshot.Chunks, snapshot.Containers, snapshot.Stations, snapshot.Explored, snapshot.Player);

        private static byte[] SerializeWorldData(WorldData worldData)
        {
            worldData.Version = CurrentVersion;
            return JsonSerializer.SerializeToUtf8Bytes(worldData, new JsonSerializerOptions { IncludeFields = true });
        }

        private static byte[] SerializeContainers(Map.Map map) =>
            map == null ? null : JsonSerializer.SerializeToUtf8Bytes(map.containers.Containers, new JsonSerializerOptions { IncludeFields = true, WriteIndented = true });

        private static byte[] SerializeStations(Map.Map map)
        {
            if (map == null) return null;
            using (var stream = new MemoryStream())
            {
                map.stations.Save(stream);
                return stream.ToArray();
            }
        }

        /// <param name="chunks">Taken one at a time, so that a new world never has all of them in memory.</param>
        /// <param name="containers">If null, those in the file stay. The same goes for the stations, what was explored and the player.</param>
        private static void WriteWorld(string path, byte[] worldData, IEnumerable<KeyValuePair<int, byte[]>> chunks, byte[] containers, byte[] stations, byte[] explored, byte[] player)
        {
            UpdateFile(path, write =>
            {
                write("worlddata.json", worldData, CompressionLevel.Optimal);
                foreach (var (id, chunk) in chunks) write($"chunks/{id}.bin", chunk, CompressionLevel.Fastest);
                if (containers != null) write("containers.json", containers, CompressionLevel.Optimal);
                if (stations != null) write("stations.json", stations, CompressionLevel.Optimal);
                if (explored != null) write(ExploredEntry, explored, CompressionLevel.Fastest);
                if (player != null) write(PlayerEntry, player, CompressionLevel.Optimal);
            });
        }

        /// <summary>
        /// Changes entries of a world, or creates it. All of it is done in a copy, which takes the place of the file once it is
        /// complete and on the disk: whenever the game or the computer stops, either the old save or the new one is there.
        /// </summary>
        /// <param name="writeEntries">Gets the function that writes an entry, replacing the one with the same name.</param>
        private static void UpdateFile(string path, System.Action<System.Action<string, byte[], CompressionLevel>> writeEntries)
        {
            lock (_writeLock)
            {
                Directory.CreateDirectory(Global.SaveDataFolderName);
                string unfinishedPath = path + ".tmp";
                bool exists = File.Exists(path);
                if (exists) WaitWhileBusy(() => File.Copy(path, unfinishedPath, overwrite: true));

                using (var file = WaitWhileBusy(() => File.Open(unfinishedPath, exists ? FileMode.Open : FileMode.Create, FileAccess.ReadWrite, FileShare.None)))
                {
                    // Create mode writes each entry straight to the file, while Update would hold a whole new world in memory
                    using (var archive = new ZipArchive(file, exists ? ZipArchiveMode.Update : ZipArchiveMode.Create, leaveOpen: true))
                    {
                        writeEntries((name, bytes, level) =>
                        {
                            // Entries can only be looked up in Update mode. A new file has none to replace
                            if (exists) archive.GetEntry(name)?.Delete();
                            using (var stream = archive.CreateEntry(name, level).Open()) stream.Write(bytes, 0, bytes.Length);
                        });
                    }
                    file.Flush(flushToDisk: true);
                }

                WaitWhileBusy(() =>
                {
                    using (new ArchiveAccess(write: true))
                    {
                        // Windows doesn't replace a file that is open, and its list of chunks is about to be outdated
                        CloseChunkArchive();
                        File.Move(unfinishedPath, path, overwrite: true);
                    }
                });
            }
        }

        /// <summary>How long a save waits for another program that is using the file, in milliseconds.</summary>
        private const int MaxBusyTime = 3000;

        /// <summary>
        /// Other programs, like an antivirus, open the files that were just written for a moment, and Windows doesn't let anyone
        /// replace them meanwhile. Tries again until they are done.
        /// </summary>
        private static T WaitWhileBusy<T>(System.Func<T> useFile)
        {
            var waited = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                try
                {
                    return useFile();
                }
                catch (System.Exception e) when (e is IOException or System.UnauthorizedAccessException && waited.ElapsedMilliseconds < MaxBusyTime)
                {
                    System.Threading.Thread.Sleep(10);
                }
            }
        }

        private static void WaitWhileBusy(System.Action useFile) => WaitWhileBusy(() => { useFile(); return true; });

        /// <summary>The bytes that are saved for a chunk. <see cref="DeserializeChunk"/> turns them back into one.</summary>
        public static byte[] SerializeChunk(Chunk chunk)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                WriteChunkEntry(writer, chunk);
                writer.Flush();
                return stream.ToArray();
            }
        }

        /// <param name="chunkId">1-based</param>
        /// <param name="chunksPerRow">See <see cref="Map.Map.ChunksPerRow"/>.</param>
        public static Chunk DeserializeChunk(byte[] bytes, int chunkId, int chunksPerRow) => DeserializeChunk(bytes, bytes.Length, chunkId, chunksPerRow);

        private static Chunk DeserializeChunk(byte[] bytes, int length, int chunkId, int chunksPerRow)
        {
            using (var reader = new BinaryReader(new MemoryStream(bytes, 0, length))) return ReadChunkEntry(reader, chunkId, chunksPerRow);
        }

        private static void WriteChunkEntry(BinaryWriter writer, Chunk chunk)
        {
            // Chunk Metadata
            writer.Write(chunk.HasGrass);

            // Foreground
            WriteTileArray(writer, (BaseTile[])chunk.Tiles, true);

            // Background
            WriteTileArray(writer, (BaseTile[])chunk.BackgroundTiles, false);

            WriteWater(writer, chunk);
            WriteClosedDoors(writer, chunk);
            WriteWires(writer, chunk);
            WritePulledLevers(writer, chunk);
        }

        /// <summary>Which wires are in the tiles that have any. After the doors, because saves from before wires were added end there.</summary>
        private static void WriteWires(BinaryWriter writer, Chunk chunk)
        {
            var wired = Enumerable.Range(0, chunk.Tiles.Length).Where(i => chunk.Tiles[i] is { Wires: > 0 }).ToList();
            writer.Write((ushort)wired.Count);
            foreach (int i in wired)
            {
                writer.Write((ushort)i);
                writer.Write(chunk.Tiles[i].Wires);
            }
        }

        private static void ReadWires(BinaryReader reader, Chunk chunk)
        {
            var count = reader.ReadBytes(sizeof(ushort));
            if (count.Length < sizeof(ushort)) return;

            for (int left = System.BitConverter.ToUInt16(count); left > 0; left--)
            {
                var tile = chunk.Tiles[reader.ReadUInt16()];
                ushort wires = reader.ReadUInt16();
                if (tile != null) tile.Wires = wires;
            }
        }

        /// <summary>The tiles of the levers that were pulled. After the wires, because saves from before levers were added end there.</summary>
        private static void WritePulledLevers(BinaryWriter writer, Chunk chunk)
        {
            var pulled = Enumerable.Range(0, chunk.Tiles.Length)
                .Where(i => chunk.Tiles[i] is { IsLeverPulled: true, PlacedItem.IsLever: true })
                .ToList();
            writer.Write((ushort)pulled.Count);
            foreach (int i in pulled) writer.Write((ushort)i);
        }

        private static void ReadPulledLevers(BinaryReader reader, Chunk chunk)
        {
            var count = reader.ReadBytes(sizeof(ushort));
            if (count.Length < sizeof(ushort)) return;

            for (int left = System.BitConverter.ToUInt16(count); left > 0; left--)
            {
                var tile = chunk.Tiles[reader.ReadUInt16()];
                if (tile != null) tile.IsLeverPulled = true;
            }
        }

        /// <summary>
        /// The tiles that are occupied by a placed item, which only closed doors do. After the water, because saves from
        /// before doors were added end there.
        /// </summary>
        private static void WriteClosedDoors(BinaryWriter writer, Chunk chunk)
        {
            var closed = Enumerable.Range(0, chunk.Tiles.Length)
                .Where(i => chunk.Tiles[i] is CollisionTile tile && tile.IsOccupied && (tile.PlacedItem != null || tile.MultiTileOffset != Point.Zero))
                .ToList();
            writer.Write((ushort)closed.Count);
            foreach (int i in closed) writer.Write((ushort)i);
        }

        private static void ReadClosedDoors(BinaryReader reader, Chunk chunk)
        {
            var count = reader.ReadBytes(sizeof(ushort));
            if (count.Length < sizeof(ushort)) return;

            for (int left = System.BitConverter.ToUInt16(count); left > 0; left--)
            {
                var tile = chunk.Tiles[reader.ReadUInt16()];
                if (tile != null) tile.IsOccupied = true;
            }
        }

        /// <summary>Added to the amount of water in a tile when it is lava. Far above <see cref="WaterManager.Full"/>.</summary>
        private const ushort LavaFlag = 0x8000;

        /// <summary>The water goes last because saves from before it was added end here.</summary>
        private static void WriteWater(BinaryWriter writer, Chunk chunk)
        {
            chunk.HasWater = System.Array.Exists(chunk.Tiles, tile => tile != null && tile.Water > 0);
            writer.Write(chunk.HasWater);
            if (!chunk.HasWater) return;
            foreach (var tile in chunk.Tiles) writer.Write(tile == null ? (ushort)0 : (ushort)(tile.Water | (tile.IsLava ? LavaFlag : 0)));
        }

        private static void ReadWater(BinaryReader reader, Chunk chunk)
        {
            var hasWater = new byte[1];
            if (reader.Read(hasWater, 0, 1) == 0 || hasWater[0] == 0) return;

            chunk.HasWater = true;
            foreach (var tile in chunk.Tiles)
            {
                ushort water = reader.ReadUInt16();
                if (tile == null) continue;
                tile.Water = (ushort)(water & ~LavaFlag);
                tile.IsLava = (water & LavaFlag) != 0;
            }
        }

        /// <summary>Water used to be a block of its own.</summary>
        private static void ConvertWaterBlock(CollisionTile tile)
        {
            var air = Global.ReferenceTiles[(int)TileType.Air];
            tile.TileId = air.TileId;
            tile.TextureId = air.TextureId;
            tile.Name = air.Name;
            tile.TextureName = air.TextureName;
            tile.Water = WaterManager.Full;
        }

        private static void WriteTileArray(BinaryWriter writer, BaseTile[] tiles, bool isForeground)
        {
            writer.Write(tiles.Length);
            for (int i = 0; i < tiles.Length; i++)
            {                
                var tile = tiles[i];

                bool hasData = tile != null && (tile.TileId != (int)TileType.Air || (tile is CollisionTile ct && (ct.PlacedItem != null || ct.MultiTileOffset != Point.Zero)));

                if (!hasData)
                {
                    writer.Write(false); // IsOccupied (as in "Something other than air is here")
                    continue;
                }

                writer.Write(true); // IsOccupied
                writer.Write((ushort)tile.TileId);
                writer.Write(tile.TextureId);
                writer.Write(tile.ColorArgb ?? -1);
                writer.Write(tile.Rotation);
                writer.Write(tile.IsSlope);
                writer.Write(tile.SlopeRotation);
                writer.Write(tile.MultiTileOffset.X);
                writer.Write(tile.MultiTileOffset.Y);

                if (tile.ContainerId.HasValue)
                {
                    writer.Write(true);
                    writer.Write(tile.ContainerId.Value.ToByteArray());
                }
                else
                {
                    writer.Write(false);
                }

                if (tile is CollisionTile ctl && ctl.PlacedItem != null)
                {
                    writer.Write(true); // HasItem
                    writer.Write(ctl.PlacedItem.Id);

                    if (ctl.PlacedItem.LightColor.HasValue)
                    {
                        writer.Write(true);
                        writer.Write(Tile.PackArgb(ctl.PlacedItem.LightColor.Value));
                    }
                    else
                    {
                        writer.Write(false);
                    }
                }
                else
                {
                    writer.Write(false); // HasItem
                }
            }
        }

        /// <summary>
        /// Loads WorldData metadata only. Does NOT load chunks.
        /// </summary>
        /// <param name="map">Gets the containers and the stations, if any is given.</param>
        public static WorldData LoadGame(Map.Map map = null)
        {
            var archivePath = WorldPath;
            if (!File.Exists(archivePath)) return null;

            using (new ArchiveAccess(write: false))
            using (var fs = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false))
            {
                var worldData = ReadWorldData(archive);
                if (worldData?.Version > CurrentVersion) throw new InvalidDataException("It was saved by a newer version of the game");

                if (map == null) return worldData;

                var containerEntry = archive.GetEntry("containers.json");
                if (containerEntry != null)
                {
                    using (var stream = containerEntry.Open())
                    {
                        var options = new JsonSerializerOptions { IncludeFields = true };
                        var containers = JsonSerializer.Deserialize<Dictionary<System.Guid, Container>>(stream, options);
                        if (containers != null)
                        {
                            map.containers.Containers = containers;
                        }
                    }
                }

                // Saves from before stations were added don't have this entry
                var stationEntry = archive.GetEntry("stations.json");
                if (stationEntry != null)
                {
                    using (var stream = stationEntry.Open())
                    {
                        map.stations.Load(stream);
                    }
                }

                return worldData;
            }
        }

        private const string ExploredEntry = "explored.bin";
        private const string PlayerEntry = "player.json";

        /// <summary>What was saved of <see cref="ExploredMap"/>. Null in saves from before it was added.</summary>
        public static byte[] LoadExplored()
        {
            var archivePath = WorldPath;
            if (!File.Exists(archivePath)) return null;

            using (new ArchiveAccess(write: false))
            using (var fs = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false))
            {
                var entry = archive.GetEntry(ExploredEntry);
                if (entry == null) return null;

                using (var stream = entry.Open())
                using (var bytes = new MemoryStream())
                {
                    stream.CopyTo(bytes);
                    return bytes.ToArray();
                }
            }
        }

        #region Player Data
        /// <summary>Saves only the player. The rest of the world stays as it is in the file.</summary>
        public static void SavePlayerData(Player player, List<GroundItem> groundItems = null)
        {
            var bytes = SerializePlayer(player, groundItems);
            UpdateFile(WorldPath, write => write(PlayerEntry, bytes, CompressionLevel.Optimal));
        }

        private static byte[] SerializePlayer(Player player, List<GroundItem> groundItems)
        {
            var playerData = new PlayerData
            {
                X = player.GetPosition().X,
                Y = player.GetPosition().Y,
                Layer = player.Layer,
                Inventory = player.Inventory,
                ActionBar = player.ActionBar,
                Equipment = player.Equipment,
                GroundItems = groundItems,
                Age = player.Age,
                Level = player.Level,
                Experience = player.Experience,
                Skills = new Dictionary<Skill, int>(player.Skills),
                Practice = new Dictionary<SkillTree, int>(player.Practice),
                Records = player.Records,
                Companions = player.Companions.Select(item => item.Id).ToList()
            };
            return JsonSerializer.SerializeToUtf8Bytes(playerData, new JsonSerializerOptions { IncludeFields = true, WriteIndented = true });
        }

        public static PlayerData LoadPlayerData()
        {
            var archivePath = WorldPath;
            if (!File.Exists(archivePath)) return null;

            using (new ArchiveAccess(write: false))
            using (var fs = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false))
            {
                var playerEntry = archive.GetEntry(PlayerEntry);
                if (playerEntry != null)
                {
                    using (var stream = playerEntry.Open())
                    {
                        var options = new JsonSerializerOptions { IncludeFields = true };
                        var playerData = JsonSerializer.Deserialize<PlayerData>(stream, options);
                        LinkItems(playerData.Inventory.Values);
                        LinkItems(playerData.ActionBar.Values);
                        if (playerData.Equipment != null) LinkItems(playerData.Equipment.Values);
                        if (playerData.GroundItems != null) LinkItems(playerData.GroundItems.Select(i => i.Stack));
                        return playerData;
                    }
                }
            }
            return null;
        }

        /// <summary>Only the ids of the items are saved. Slots that were emptied are saved as null.</summary>
        private static void LinkItems(IEnumerable<InventoryItem> slots)
        {
            foreach (var slot in slots)
            {
                if (slot != null) slot.Item = Global.ReferenceItems[slot.ItemId];
            }
        }
        #endregion

        /// <summary>
        /// Loads a specific chunk from the save file.
        /// </summary>
        public static Chunk LoadChunk(int chunkId, int chunksPerRow)
        {
            byte[] buffer = null;
            try
            {
                int length = ReadChunkBytes(chunkId, ref buffer);
                // Out of the lock, so that several chunks can be turned into tiles at once
                return length < 0 ? null : DeserializeChunk(buffer, length, chunkId, chunksPerRow);
            }
            finally
            {
                if (buffer != null) ArrayPool<byte>.Shared.Return(buffer);
            }
        }

        /// <summary>Reads the bytes of a chunk from the file of the current world.</summary>
        /// <param name="buffer">Rented from the shared pool, and longer than the chunk. Stays null if there is no such chunk.</param>
        /// <returns>How many bytes the chunk has, or -1 if it is not in the file.</returns>
        private static int ReadChunkBytes(int chunkId, ref byte[] buffer)
        {
            using (new ArchiveAccess(write: false))
            lock (_chunkArchiveLock)
            {
                var path = WorldPath;
                if (_chunkArchivePath != path)
                {
                    CloseChunkArchive();
                    if (!File.Exists(path)) return -1;
                    // Others can still read and delete it
                    var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
                    try
                    {
                        _chunkArchive = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: false);
                    }
                    catch
                    {
                        file.Dispose();
                        throw;
                    }
                    _chunkArchivePath = path;
                }

                var entry = _chunkArchive.GetEntry($"chunks/{chunkId}.bin");
                if (entry == null) return -1;

                int length = (int)entry.Length;
                buffer = ArrayPool<byte>.Shared.Rent(length);
                using (var stream = entry.Open()) stream.ReadExactly(buffer, 0, length);
                return length;
            }
        }

        private static Chunk ReadChunkEntry(BinaryReader reader, int chunkId, int chunksPerRow)
        {
            var chunk = new Chunk();
            chunk.PositionOnscreen = chunkId;

            // Metadata
            chunk.HasGrass = reader.ReadBoolean();
            chunk.NeedUpdate = true; // Force update when loaded

            // Foreground
            var fgTiles = ReadTileArray(reader, true, chunkId, chunksPerRow);
            for (int i = 0; i < fgTiles.Length; i++)
            {
                if (fgTiles[i] != null)
                {
                    chunk.Tiles[i] = (CollisionTile)fgTiles[i];
                    if (chunk.Tiles[i].TileId == (int)TileType.Water)
                    {
                        ConvertWaterBlock(chunk.Tiles[i]);
                        chunk.HasWater = true;
                    }
                }
            }

            // Background
            var bgTiles = ReadTileArray(reader, false, chunkId, chunksPerRow);
            for (int i = 0; i < bgTiles.Length; i++)
            {
                if (bgTiles[i] != null)
                {
                    chunk.BackgroundTiles[i] = (BackgroundTile)bgTiles[i];
                }
            }

            ReadWater(reader, chunk);
            ReadClosedDoors(reader, chunk);
            ReadWires(reader, chunk);
            ReadPulledLevers(reader, chunk);

            chunk.InitializeTextures();

            return chunk;
        }

        private static BaseTile[] ReadTileArray(BinaryReader reader, bool isForeground, int chunkId, int chunksPerRow)
        {
            int count = reader.ReadInt32();
            var result = new BaseTile[count];

            // Calculate chunk position
            int chunkX = (chunkId - 1) % chunksPerRow;
            int chunkY = (chunkId - 1) / chunksPerRow;
            int totalMapWidth = chunksPerRow * Global.ChunkSize;

            for (int i = 0; i < count; i++)
            {
                int localX = i % Global.ChunkSize;
                int localY = i / Global.ChunkSize;
                int globalX = chunkX * Global.ChunkSize + localX;
                int globalY = chunkY * Global.ChunkSize + localY;
                int globalId = globalY * totalMapWidth + globalX;
          
                bool isOccupied = reader.ReadBoolean();
                if (!isOccupied)
                {
                    var airRefTile = Global.ReferenceTiles[(int)TileType.Air];
                    if (isForeground)
                    {
                        result[i] = new CollisionTile
                        {
                            TileId = (int)TileType.Air,
                            TextureId = airRefTile.TextureId,
                            Name = airRefTile.Name,
                            TextureName = airRefTile.TextureName,
                            IsSolid = airRefTile.IsSolid,
                            IsOccupied = false,
                            ColorArgb = null,
                            Rotation = 0,
                            LocalId = i,
                            GlobalId = globalId,
                            X = globalX,
                            Y = globalY,
                            ChunkId = chunkId
                        };
                    }
                    else
                    {
                        result[i] = new BackgroundTile
                        {
                            TileId = (int)TileType.Air,
                            TextureId = airRefTile.TextureId,
                            Name = airRefTile.Name,
                            TextureName = airRefTile.TextureName,
                            IsOccupied = false,
                            ColorArgb = null,
                            Rotation = 0,
                            LocalId = i,
                            GlobalId = globalId,
                            X = globalX,
                            Y = globalY,
                            ChunkId = chunkId
                        };
                    }
                    continue;
                }
                ushort tileId = reader.ReadUInt16();

                // NEW: Read textureId directly
                int textureId = reader.ReadInt32();

                int colorArgb = reader.ReadInt32();
                float rotation = reader.ReadSingle();
                bool isSlope = reader.ReadBoolean();
                int slopeRotation = reader.ReadInt32();
                int multiTileOffsetX = reader.ReadInt32();
                int multiTileOffsetY = reader.ReadInt32();

                bool hasContainer = reader.ReadBoolean();
                System.Guid? containerId = null;
                if (hasContainer)
                {
                    containerId = new System.Guid(reader.ReadBytes(16));
                }

                bool hasItem = reader.ReadBoolean();
                int itemId = hasItem ? reader.ReadInt32() : -1;

                // NEW: Read Item Properties (unconditional)
                Color? itemLightColor = null;
                if (hasItem)
                {
                    bool hasColor = reader.ReadBoolean();
                    if (hasColor)
                    {
                        itemLightColor = Tile.UnpackArgb(reader.ReadInt32());
                    }
                }

                var refTile = Global.ReferenceTiles[tileId];
                if (refTile == null)
                {
                    var airRefTile = Global.ReferenceTiles[(int)TileType.Air];
                    if (isForeground)
                    {
                        result[i] = new CollisionTile
                        {
                            TileId = (int)TileType.Air,
                            TextureId = airRefTile.TextureId,
                            Name = airRefTile.Name,
                            TextureName = airRefTile.TextureName,
                            IsSolid = airRefTile.IsSolid,
                            IsOccupied = false,
                            ColorArgb = null,
                            Rotation = 0,
                            LocalId = i,
                            GlobalId = globalId,
                            X = globalX,
                            Y = globalY,
                            ChunkId = chunkId
                        };
                    }
                    else
                    {
                        result[i] = new BackgroundTile
                        {
                            TileId = (int)TileType.Air,
                            TextureId = airRefTile.TextureId,
                            Name = airRefTile.Name,
                            TextureName = airRefTile.TextureName,
                            IsOccupied = false,
                            ColorArgb = null,
                            Rotation = 0,
                            LocalId = i,
                            GlobalId = globalId,
                            X = globalX,
                            Y = globalY,
                            ChunkId = chunkId
                        };
                    }
                    continue;
                }


                if (isForeground)
                {
                    var ct = new CollisionTile
                    {
                        TileId = tileId,
                        TextureId = textureId, // USE SAVED ID
                        Name = refTile.Name,
                        // Note: Texture and TextureName might be updated by InitializeTextures later based on textureId
                        TextureName = refTile.TextureName,
                        IsSolid = refTile.IsSolid,
                        IsOccupied = refTile.IsOccupied,
                        ColorArgb = colorArgb == -1 ? null : (int?)colorArgb,
                        Rotation = rotation,
                        IsSlope = isSlope,
                        SlopeRotation = slopeRotation,
                        LocalId = i,
                        GlobalId = globalId,
                        X = globalX,
                        Y = globalY,
                        ChunkId = chunkId,
                        MultiTileOffset = new Point(multiTileOffsetX, multiTileOffsetY),
                        ContainerId = containerId
                    };

                    if (hasItem && itemId != -1 && itemId < Global.ReferenceItems.Count)
                    {
                        var templateItem = Global.ReferenceItems[itemId];
                        var newItem = templateItem.Clone();

                        if (itemLightColor.HasValue) newItem.LightColor = itemLightColor;

                        ct.PlacedItem = newItem;
                    }
                    result[i] = ct;
                }
                else
                {
                    var bt = new BackgroundTile
                    {
                        TileId = tileId,
                        TextureId = textureId, // USE SAVED ID
                        Name = refTile.Name,
                        TextureName = refTile.TextureName,
                        IsOccupied = refTile.IsOccupied,
                        ColorArgb = colorArgb == -1 ? null : (int?)colorArgb,
                        Rotation = rotation,
                        IsSlope = isSlope,
                        SlopeRotation = slopeRotation,
                        LocalId = i,
                        GlobalId = globalId,
                        X = globalX,
                        Y = globalY,
                        ChunkId = chunkId,
                        MultiTileOffset = new Point(multiTileOffsetX, multiTileOffsetY),
                        ContainerId = containerId
                    };

                    result[i] = bt;
                }
            }
            return result;
        }
    }
}