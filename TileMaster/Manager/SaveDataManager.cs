using Microsoft.Xna.Framework;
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

namespace TileMaster.Manager
{
    public class PlayerData
    {
        public float X { get; set; }
        public float Y { get; set; }
        public Layer Layer { get; set; }
        public Dictionary<int, InventoryItem> Inventory { get; set; }
        public Dictionary<int, InventoryItem> ActionBar { get; set; }
        /// <summary>Null in saves made before items could stay on the ground.</summary>
        public List<GroundItem> GroundItems { get; set; }
    }

    /// <summary>An item that is not in the inventory yet, see <see cref="PickupManager"/>.</summary>
    public class GroundItem
    {
        public float X { get; set; }
        public float Y { get; set; }
        public InventoryItem Stack { get; set; }
    }

    public static class SaveDataManager
    {
        public static int Progress;

        /// <summary>
        /// Chunks are loaded on background threads while others are saved, all from the same file.
        /// Loads may run together, but a save needs the file to itself.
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
        /// Saves the map data. Updates the existing archive with active chunks.
        /// </summary>
        /// <param name="explored">See <see cref="ExploredMap.GetSaveData"/>. If null, the one in the file stays.</param>
        public static void SaveGame(WorldData worldData, Dictionary<int, Chunk> activeChunks, byte[] explored = null)
        {
            if (Directory.Exists(Global.SaveDataFolderName) == false)
            {
                Directory.CreateDirectory(Global.SaveDataFolderName);
            }

            var archivePath = Path.Combine(Global.SaveDataFolderName, "map.tlm");

            // Open in Update mode to preserve unloaded chunks that are already on disk
            using (new ArchiveAccess(write: true))
            using (var fs = File.Open(archivePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Update))
            {
                // 1. Save World Data
                var worldEntry = archive.GetEntry("worlddata.json");
                if (worldEntry != null) worldEntry.Delete();

                worldEntry = archive.CreateEntry("worlddata.json", CompressionLevel.Optimal);
                using (var entryStream = worldEntry.Open())
                {
                    var options = new JsonSerializerOptions { IncludeFields = true };
                    var worldBytes = JsonSerializer.SerializeToUtf8Bytes(worldData, options);
                    entryStream.Write(worldBytes, 0, worldBytes.Length);
                }

                // 2. Save Active Chunks
                foreach (var kvp in activeChunks)
                {
                    if (kvp.Value == null) continue;

                    string entryName = $"chunks/{kvp.Key}.bin";
                    var chunkEntry = archive.GetEntry(entryName);
                    if (chunkEntry != null) chunkEntry.Delete();

                    chunkEntry = archive.CreateEntry(entryName, CompressionLevel.Fastest);
                    using (var stream = chunkEntry.Open())
                    using (var writer = new BinaryWriter(stream))
                    {
                        WriteChunkEntry(writer, kvp.Value);
                    }
                }

                // 3. Save Containers
                var containerEntry = archive.GetEntry("containers.json");
                if (containerEntry != null) containerEntry.Delete();

                containerEntry = archive.CreateEntry("containers.json", CompressionLevel.Optimal);
                using (var entryStream = containerEntry.Open())
                {
                    var options = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
                    var containerBytes = JsonSerializer.SerializeToUtf8Bytes(ContainerManager.Containers, options);
                    entryStream.Write(containerBytes, 0, containerBytes.Length);
                }

                // 4. Save Stations
                archive.GetEntry("stations.json")?.Delete();
                using (var entryStream = archive.CreateEntry("stations.json", CompressionLevel.Optimal).Open())
                {
                    StationManager.Save(entryStream);
                }

                // 5. Save what the player has explored
                if (explored != null)
                {
                    archive.GetEntry(ExploredEntry)?.Delete();
                    using (var entryStream = archive.CreateEntry(ExploredEntry, CompressionLevel.Fastest).Open())
                    {
                        entryStream.Write(explored, 0, explored.Length);
                    }
                }
            }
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
            tile.Hardness = air.Hardness;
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
        public static WorldData LoadGame()
        {
            var archivePath = Path.Combine(Global.SaveDataFolderName, "map.tlm");
            if (!File.Exists(archivePath)) return null;

            using (new ArchiveAccess(write: false))
            using (var fs = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false))
            {
                var containerEntry = archive.GetEntry("containers.json");
                if (containerEntry != null)
                {
                    using (var stream = containerEntry.Open())
                    {
                        var options = new JsonSerializerOptions { IncludeFields = true };
                        var containers = JsonSerializer.Deserialize<Dictionary<System.Guid, Container>>(stream, options);
                        if (containers != null)
                        {
                            ContainerManager.Containers = containers;
                        }
                    }
                }

                // Saves from before stations were added don't have this entry
                StationManager.Clear();
                var stationEntry = archive.GetEntry("stations.json");
                if (stationEntry != null)
                {
                    using (var stream = stationEntry.Open())
                    {
                        StationManager.Load(stream);
                    }
                }

                var worldEntry = archive.GetEntry("worlddata.json");
                if (worldEntry != null)
                {
                    using (var stream = worldEntry.Open())
                    {
                        var options = new JsonSerializerOptions { IncludeFields = true };
                        return JsonSerializer.Deserialize<WorldData>(stream, options);
                    }
                }

               
            }
            return null;
        }

        private const string ExploredEntry = "explored.bin";

        /// <summary>What was saved of <see cref="ExploredMap"/>. Null in saves from before it was added.</summary>
        public static byte[] LoadExplored()
        {
            var archivePath = Path.Combine(Global.SaveDataFolderName, "map.tlm");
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
        public static void SavePlayerData(Player player, List<GroundItem> groundItems = null)
        {
            if (Directory.Exists(Global.SaveDataFolderName) == false)
            {
                Directory.CreateDirectory(Global.SaveDataFolderName);
            }

            var archivePath = Path.Combine(Global.SaveDataFolderName, "map.tlm");

            using (new ArchiveAccess(write: true))
            using (var fs = File.Open(archivePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Update))
            {
                var playerEntry = archive.GetEntry("player.json");
                if (playerEntry != null) playerEntry.Delete();

                playerEntry = archive.CreateEntry("player.json", CompressionLevel.Optimal);
                using (var entryStream = playerEntry.Open())
                {
                    var playerData = new PlayerData
                    {
                        X = player.GetPosition().X,
                        Y = player.GetPosition().Y,
                        Layer = player.Layer,
                        Inventory = player.Inventory,
                        ActionBar = player.ActionBar,
                        GroundItems = groundItems
                    };

                    var options = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true };
                    var playerBytes = JsonSerializer.SerializeToUtf8Bytes(playerData, options);
                    entryStream.Write(playerBytes, 0, playerBytes.Length);
                }
            }
        }

        public static PlayerData LoadPlayerData()
        {
            var archivePath = Path.Combine(Global.SaveDataFolderName, "map.tlm");
            if (!File.Exists(archivePath)) return null;

            using (new ArchiveAccess(write: false))
            using (var fs = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false))
            {
                var playerEntry = archive.GetEntry("player.json");
                if (playerEntry != null)
                {
                    using (var stream = playerEntry.Open())
                    {
                        var options = new JsonSerializerOptions { IncludeFields = true };
                        var playerData = JsonSerializer.Deserialize<PlayerData>(stream, options);
                        LinkItems(playerData.Inventory.Values);
                        LinkItems(playerData.ActionBar.Values);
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
        /// Loads a specific chunk asynchronously.
        /// </summary>
        public static Task<Chunk> LoadChunkAsync(int chunkId)
        {
            return Task.Run(() => LoadChunk(chunkId));
        }

        /// <summary>
        /// Loads a specific chunk from the save file.
        /// </summary>
        public static Chunk LoadChunk(int chunkId)
        {
            var archivePath = Path.Combine(Global.SaveDataFolderName, "map.tlm");
            if (!File.Exists(archivePath)) return null;

            using (new ArchiveAccess(write: false))
            using (var fs = File.OpenRead(archivePath))
            using (var archive = new ZipArchive(fs, ZipArchiveMode.Read, leaveOpen: false))
            {
                var entryName = $"chunks/{chunkId}.bin";
                var entry = archive.GetEntry(entryName);
                if (entry == null) return null;

                using (var stream = entry.Open())
                using (var reader = new BinaryReader(stream))
                {
                    return ReadChunkEntry(reader, chunkId);
                }
            }
        }

        private static Chunk ReadChunkEntry(BinaryReader reader, int chunkId)
        {
            var chunk = new Chunk();
            chunk.PositionOnscreen = chunkId;

            // Metadata
            chunk.HasGrass = reader.ReadBoolean();
            chunk.NeedUpdate = true; // Force update when loaded

            // Foreground
            var fgTiles = ReadTileArray(reader, true, chunkId);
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
            var bgTiles = ReadTileArray(reader, false, chunkId);
            for (int i = 0; i < bgTiles.Length; i++)
            {
                if (bgTiles[i] != null)
                {
                    chunk.BackgroundTiles[i] = (BackgroundTile)bgTiles[i];
                }
            }

            ReadWater(reader, chunk);

            chunk.SetRectangles();
            chunk.InitializeTextures();

            return chunk;
        }

        private static BaseTile[] ReadTileArray(BinaryReader reader, bool isForeground, int chunkId)
        {
            int count = reader.ReadInt32();
            var result = new BaseTile[count];

            // Calculate chunk position
            int worldWidthMultiplier = Global.MapWidthMultiplier; // Accessing global as we don't pass it down
            int chunksPerRow = worldWidthMultiplier;
            int chunkX = (chunkId - 1) % chunksPerRow;
            int chunkY = (chunkId - 1) / chunksPerRow;
            int totalMapWidth = worldWidthMultiplier * Global.ChunkSize;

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
                            ChunkId = chunkId,
                            Width = Global.TileSize,
                            Height = Global.TileSize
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
                            ChunkId = chunkId,
                            Width = Global.TileSize,
                            Height = Global.TileSize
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
                            ChunkId = chunkId,
                            Width = Global.TileSize,
                            Height = Global.TileSize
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
                            ChunkId = chunkId,
                            Width = Global.TileSize,
                            Height = Global.TileSize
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
                        Width = Global.TileSize,
                        Height = Global.TileSize,
                        MultiTileOffset = new Point(multiTileOffsetX, multiTileOffsetY),
                        ContainerId = containerId,
                        Hardness = refTile.Hardness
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
                        Width = Global.TileSize,
                        Height = Global.TileSize,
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