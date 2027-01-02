using Microsoft.Xna.Framework;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.WorldGeneration;

namespace TileMaster.Manager
{
    public class MapManager
    {

        private WorldData worldData;
        private Map.Map map;

        private ConcurrentQueue<(int index, Chunk chunk)> _loadedChunksQueue = new ConcurrentQueue<(int index, Chunk chunk)>();
       
        private HashSet<int> _loadingChunks = new HashSet<int>();

        /// <summary>Chunks that are loaded but not in the map yet, see <see cref="ProcessPendingChunks"/>.</summary>
        private readonly List<(int index, Chunk chunk)> _waitingChunks = new List<(int index, Chunk chunk)>();

        /// <summary>Tiles around the screen where chunks are needed at once. Light from further away doesn't reach the screen.</summary>
        private const int NearMarginTiles = 32;

        /// <summary>
        /// Chunks that changed and are not in the file yet, by their 1-based id, as they will be saved. The ones that go out of
        /// range wait here for the next save, which writes them together with the player and the chests: if each were
        /// saved at its own time, a crash could duplicate items or lose them.
        /// </summary>
        private readonly ConcurrentDictionary<int, byte[]> _unsavedChunks = new ConcurrentDictionary<int, byte[]>();

        public MapManager(Map.Map map)
        {
            this.map = map;
        }

        #region Map Loading
        /// <summary>
        /// Saves the world, on the current thread
        /// </summary>
        public void SaveMap(Player player = null) => WriteSnapshot(TakeSnapshot(player));

        /// <summary>
        /// Takes everything that has to be saved, as it is now. Must be called on the thread that updates the game, and
        /// be followed by <see cref="WriteSnapshot"/>, which can run on another one.
        /// </summary>
        /// <param name="player">If null, the one in the file stays.</param>
        /// <param name="onlyModified">Leaves out the loaded chunks that didn't change since they were last saved, which is faster.</param>
        public WorldSnapshot TakeSnapshot(Player player = null, bool onlyModified = false)
        {
            if (worldData == null)
            {
                worldData = new WorldData
                {
                    WorldHeight = map.ChunksPerColumn,
                    WorldWidth = map.ChunksPerRow
                };
            }

            worldData.TimeOfDay = map.dayNight.TimeOfDay;
            worldData.Weather = map.weather.Current;
            worldData.WeatherTimeLeft = map.weather.TimeLeft;
            worldData.Event = map.events.Current;
            worldData.PlannedEvent = map.events.Planned;
            worldData.Saplings = map.saplings.TimeLeft;
            worldData.PlayTime = map.growth.Time;
            worldData.LastGrown = map.growth.GetSaveData();

            for (int i = 0; i < (map.Chunks?.Length ?? 0); i++)
            {
                if (map.Chunks[i] != null && (!onlyModified || map.Chunks[i].HasBeenModified)) KeepUnsaved(i);
            }

            List<GroundItem> groundItems = null;
            if (player != null)
            {
                groundItems = map.pickups.GetItems();
                // The cursor and the enchanting table are not saved, so what they hold is saved as if it had been dropped
                var center = player.GetRectangle().Center;
                foreach (var stack in player.Enchanting.Slots.Values.Append(player.CursorItem))
                {
                    if (stack != null) groundItems.Add(new GroundItem { X = center.X, Y = center.Y, Stack = stack });
                }
            }
            return SaveDataManager.CreateSnapshot(worldData, new Dictionary<int, byte[]>(_unsavedChunks), map, player, groundItems);
        }

        /// <summary>Saves a snapshot. If it fails, the save from before stays, and the next snapshot has these chunks too.</summary>
        public void WriteSnapshot(WorldSnapshot snapshot)
        {
            SaveDataManager.Write(snapshot);
            // Not those that changed again in the meantime, which have other bytes by now
            foreach (var chunk in snapshot.Chunks) _unsavedChunks.TryRemove(chunk);
        }

        /// <summary>Keeps a loaded chunk as it is now for the next save.</summary>
        /// <param name="chunkIndex">0-based chunk index</param>
        private void KeepUnsaved(int chunkIndex)
        {
            var chunk = map.Chunks[chunkIndex];
            _unsavedChunks[chunkIndex + 1] = SaveDataManager.SerializeChunk(chunk);
            chunk.HasBeenModified = false;
        }

        /// <summary>
        /// Initializes the map structure from save data but does NOT load chunks.
        /// Chunks are loaded dynamically via UpdateChunks.
        /// </summary>
        public void LoadMap(Player player = null)
        {
            worldData = SaveDataManager.LoadGame(map);
            _unsavedChunks.Clear();

            if (worldData == null) throw new System.IO.InvalidDataException("The world could not be read");

            map.SetSize(worldData.WorldWidth, worldData.WorldHeight);

            map.dayNight.TimeOfDay = worldData.TimeOfDay;
            map.weather.Restore(worldData.Weather, worldData.WeatherTimeLeft);
            map.events.Restore(worldData.Event, worldData.PlannedEvent);
            map.saplings.TimeLeft = worldData.Saplings;
            map.growth.Restore(worldData.PlayTime, worldData.LastGrown);

            if (player != null)
            {
                var playerData = SaveDataManager.LoadPlayerData();
                map.pickups.SetItems(playerData?.GroundItems, player);
                if (playerData != null)
                {
                    player.Teleport(new Vector2(playerData.X, playerData.Y));
                    player.Layer = playerData.Layer;
                    player.Inventory = playerData.Inventory;
                    player.ActionBar = playerData.ActionBar;
                    if (playerData.Equipment != null) player.Equipment = playerData.Equipment;
                    player.Age = playerData.Age ?? player.GuessAge();
                    player.RestoreLevel(playerData.Level ?? LevelRules.GuessLevel(player.Age), playerData.Experience);
                    player.RestoreSkills(playerData.Skills, playerData.Practice);
                    if (playerData.Records != null) player.Records = playerData.Records;
                    player.RestoreCompanions(playerData.Companions?.Select(id => Global.ReferenceItems[id]));
                }
                else
                {
                    // The first time in this world
                    player.Teleport(map.SpawnPoint);
                    // Everything else has to be found or made, but nothing can be mined without a pickaxe, and making one takes metal
                    player.ActionBar[0] = new InventoryItem(Global.ReferenceItems[(int)Items.CopperPickaxe], 1);
                    player.ActionBar[1] = new InventoryItem(Global.ReferenceItems[(int)Items.BasicSurvivalBook], 1);
                }
            }

            map.explored.Reset(map.TilesWide, map.TilesHigh, SaveDataManager.LoadExplored());

            int totalChunks = worldData.WorldWidth * worldData.WorldHeight;
            map.Chunks = new Chunk[totalChunks];

            map.IsLoaded = true;
        }

        /// <summary>
        /// Puts the chunks that finished loading in the map. Those on the screen or close to it go in at once, but only one of
        /// the others does in each call: a whole column or row of them takes long enough to be seen as a stutter.
        /// </summary>
        /// <param name="visibleTiles">The tiles on screen, or null to put them all in.</param>
        public void ProcessPendingChunks(Rectangle? visibleTiles = null)
        {
            while (_loadedChunksQueue.TryDequeue(out var result)) _waitingChunks.Add(result);
            if (_waitingChunks.Count == 0) return;

            bool needsLight = false, addedFar = false;
            for (int i = 0; i < _waitingChunks.Count;)
            {
                var (index, chunk) = _waitingChunks[i];
                bool isNear = visibleTiles is not Rectangle visible || IsNear(index, visible);
                if (!isNear && addedFar)
                {
                    i++;
                    continue;
                }

                _waitingChunks.RemoveAt(i);
                AddLoadedChunk(index, chunk);
                if (isNear) needsLight = true;
                else addedFar = true;
            }

            // Newly loaded tiles need lighting. Those far away wait for the last one, instead of a pass for each
            if (needsLight || _waitingChunks.Count == 0) map.tileShadeMgr.MarkDirty();
        }

        /// <summary>The longest that <see cref="LoadAround"/> waits, in milliseconds. What is missing then appears later.</summary>
        private const int MaxArrivalWait = 2000;

        /// <summary>
        /// Loads the chunks around a place and waits for those on the screen, for when the player appears somewhere else at once.
        /// Otherwise there would be nothing to see there until they are loaded.
        /// </summary>
        /// <param name="visibleTiles">The tiles on screen when the player is there.</param>
        public void LoadAround(Vector2 playerPosition, Rectangle visibleTiles)
        {
            UpdateChunks(playerPosition);
            var waited = System.Diagnostics.Stopwatch.StartNew();
            while (true)
            {
                ProcessPendingChunks(visibleTiles);
                // Those that can't be read are not in the list anymore
                bool isWaiting;
                lock (_loadingChunks) { isWaiting = _loadingChunks.Any(id => IsNear(id - 1, visibleTiles)); }
                if (!isWaiting || waited.ElapsedMilliseconds > MaxArrivalWait) return;
                System.Threading.Thread.Sleep(1);
            }
        }

        /// <summary>
        /// A chunk as it is now, to look at it: the one in the map if it is loaded, or else a copy, which stays out of the map.
        /// </summary>
        /// <param name="chunkIndex">0-based chunk index</param>
        /// <returns>Null if it can't be read.</returns>
        public Chunk PeekChunk(int chunkIndex)
        {
            if (map.Chunks?[chunkIndex] is Chunk loaded) return loaded;

            int chunkId = chunkIndex + 1;
            // The file has an older one, if any
            return _unsavedChunks.TryGetValue(chunkId, out var unsaved)
                ? SaveDataManager.DeserializeChunk(unsaved, chunkId, map.ChunksPerRow)
                : SaveDataManager.LoadChunk(chunkId, map.ChunksPerRow);
        }

        private bool IsNear(int chunkIndex, Rectangle visibleTiles)
        {
            int size = Global.ChunkSize;
            visibleTiles.Inflate(NearMarginTiles, NearMarginTiles);
            return visibleTiles.Intersects(new Rectangle(chunkIndex % map.ChunksPerRow * size, chunkIndex / map.ChunksPerRow * size, size, size));
        }

        private void AddLoadedChunk(int index, Chunk chunk)
        {
            if (map.Chunks != null && index >= 0 && index < map.Chunks.Length)
            {
                map.Chunks[index] = chunk;
                // Grass edges and trees depend on neighbours, including tiles of chunks loaded before this one
                map.RefreshChunkVisuals(index);
                map.water.WakeChunk(index);
                map.falling.WakeChunk(index);
                map.growth.OnChunkLoaded(index + 1);
            }
            lock (_loadingChunks) { _loadingChunks.Remove(index + 1); } // by 1-based id
        }

        /// <summary>
        /// Updates loaded chunks based on player position.
        /// Loads chunks within range and unloads chunks outside range.
        /// </summary>
        public void UpdateChunks(Vector2 playerPosition)
        {
            if (map.Chunks == null) return;

            int playerTileX = (int)(playerPosition.X / Global.TileSize);
            int playerTileY = (int)(playerPosition.Y / Global.TileSize);

            // Safety check for bounds
            if (playerTileX < 0) playerTileX = 0;
            if (playerTileY < 0) playerTileY = 0;

            int centerChunkIndex = map.GlobalToChunkIndex(playerTileX, playerTileY);

            // Determine render distance (radius in chunks)
            // 2 horizontal radius means: center - 2 to center + 2 (5 chunks wide)
            int radiusX = 3;
            int radiusY = 3;

            int chunksPerRow = map.ChunksPerRow;
            int totalChunks = map.Chunks.Length;

            int centerChunkX = centerChunkIndex % chunksPerRow;
            int centerChunkY = centerChunkIndex / chunksPerRow;

            var chunksToKeep = new HashSet<int>();

            // Identify chunks to keep/load
            for (int y = -radiusY; y <= radiusY; y++)
            {
                for (int x = -radiusX; x <= radiusX; x++)
                {
                    int targetChunkX = centerChunkX + x;
                    int targetChunkY = centerChunkY + y;

                    // Bounds check
                    if (targetChunkX >= 0 && targetChunkX < chunksPerRow &&
                        targetChunkY >= 0 && targetChunkY < (totalChunks / chunksPerRow))
                    {
                        int chunkIndex = targetChunkY * chunksPerRow + targetChunkX;
                        chunksToKeep.Add(chunkIndex);
                    }
                }
            }

            // 1. Unload distant chunks. Nothing is written to the file here, which would take too long for a frame
            for (int i = 0; i < map.Chunks.Length; i++)
            {
                if (map.Chunks[i] == null || chunksToKeep.Contains(i)) continue;

                if (map.Chunks[i].HasBeenModified) KeepUnsaved(i);
                map.Chunks[i] = null;
                map.growth.OnChunkUnloaded(i + 1);
            }

            // 2. Load missing chunks asynchronously
            foreach (var chunkIndex in chunksToKeep)
            {
                // If chunk is not loaded AND not currently loading
                if (map.Chunks[chunkIndex] == null)
                {
                    int chunkId = chunkIndex + 1;
                    bool startLoad = false;
                    lock (_loadingChunks)
                    {
                        if (!_loadingChunks.Contains(chunkId))
                        {
                            _loadingChunks.Add(chunkId);
                            startLoad = true;
                        }
                    }

                    if (startLoad)
                    {
                        // The file has an older one, if any
                        _unsavedChunks.TryGetValue(chunkId, out var unsaved);
                        Task.Run(() =>
                        {
                            try
                            {
                                var chunk = unsaved != null ? SaveDataManager.DeserializeChunk(unsaved, chunkId, chunksPerRow) : SaveDataManager.LoadChunk(chunkId, chunksPerRow);
                                if (chunk != null)
                                {
                                    _loadedChunksQueue.Enqueue((chunkIndex, chunk));
                                }
                                else
                                {
                                    // Failed to load or doesn't exist? Remove from loading so we can retry or handle it
                                    lock (_loadingChunks) { _loadingChunks.Remove(chunkId); }
                                }
                            }
                            catch
                            {
                                lock (_loadingChunks) { _loadingChunks.Remove(chunkId); }
                            }
                        });
                    }
                }
            }
        }
        #endregion

        #region Map Generation

        /// <summary>
        /// Creates a world of the current size of the map, and saves it to the current world of <see cref="SaveDataManager"/>.
        /// </summary>
        /// <param name="reportProgress">Called with what is being done, on the thread this runs on.</param>
        public void GenerateMap(System.Action<string> reportProgress = null)
        {
            int seed = System.Random.Shared.Next(100000000); // Master seed for the world
            var world = WorldGenerator.Generate(seed, map.TilesWide, map.TilesHigh, reportProgress);

            reportProgress?.Invoke("Laying the blocks");
            var tiles = CreateTiles(world.Tiles);
            foreach (var tile in tiles)
            {
                tile.Water = world.Water[tile.X, tile.Y];
                tile.IsLava = world.Lava[tile.X, tile.Y];
            }

#if DEBUG
            try
            {
                ImageHelper.SaveTilesAsImage(tiles, map.TilesWide, map.TilesHigh, "GeneratedMap.png");
            }
            catch (System.Exception e)
            {
                // Nothing in the game needs it
                map.Notify($"The image of the map could not be saved: {e.Message}", Color.Red);
            }
#endif

            reportProgress?.Invoke("Decorating map");
            WorldDecorator.DecorateCaves(tiles, map.TilesWide, map.TilesHigh);

            reportProgress?.Invoke("Generating chunks");
            ToChunks(world, tiles);
            tiles = null; // or it would keep all of them in memory while the chunks are saved

            map.TracksChanges = false;
            try
            {
                DecorateChunks(world, seed, reportProgress);
            }
            finally
            {
                map.TracksChanges = true;
            }
            // these chunks are only saved; textures are chosen when they are loaded again
            map.water.Sleep();
            map.falling.Sleep();

            // Initialize worldData properly for saving
            worldData = new WorldData
            {
                WorldHeight = map.ChunksPerColumn,
                WorldWidth = map.ChunksPerRow,
                TimeOfDay = map.dayNight.TimeOfDay,
                Weather = map.weather.Current,
                WeatherTimeLeft = map.weather.TimeLeft,
                Saplings = map.saplings.TimeLeft
            };

            map.explored.Reset(map.TilesWide, map.TilesHigh);
            reportProgress?.Invoke("Saving map to file");
            SaveDataManager.SaveGame(worldData, TakeGeneratedChunks(world), map);
            // Only the chunks around the player are loaded again
            map.Chunks = null;
        }

        /// <summary>Adds what stands or grows in the finished world: buildings, trees, slopes, plants and decorations.</summary>
        private void DecorateChunks(WorldGenContext world, int seed, System.Action<string> reportProgress)
        {
            // Before the trees, which keep away from them
            reportProgress?.Invoke("Building structures");
            var random = new System.Random(seed);
            var reserved = StructureGenerator.GetReservedColumns(StructureGenerator.Generate(map, random), map.TilesWide);
            void AddMissingBackground(Chunk chunk)
            {
                if (chunk.BackgroundTiles == null) AddBackground(chunk, world);
            }
            var underground = StructureGenerator.GenerateUnderground(map, random, AddMissingBackground);
            StructureGenerator.GenerateUnderworld(map, random, world.UnderworldCaverns.Select(cavern => cavern.Bounds), underground, AddMissingBackground);
            StructureGenerator.FurnishDungeons(map, random, world.Dungeons, AddMissingBackground);
            var buildings = StructureGenerator.GetReservedAreas(underground);

            reportProgress?.Invoke("Planting trees");
            WorldDecorator.PlantTrees(map, random, reserved);
            WorldDecorator.PlantDesert(map, random, reserved);
            WorldDecorator.PlantTundra(map, random, reserved);
            WorldDecorator.PlantVoid(map, random, reserved);
            WorldDecorator.PlantDarkForest(map, random, reserved);
            WorldDecorator.PlantFungalTrees(map, random);
            WorldDecorator.PlantCrystalTrees(map, random);
            WorldDecorator.PlantAshTrees(map, random, buildings);

            // After the trees, which need full blocks under them
            reportProgress?.Invoke("Smoothing slopes");
            WorldDecorator.AddSlopes(map, random, reserved);
            WorldDecorator.AddCaveSlopes(map, random, reserved, buildings);

            // After the slopes, where they don't grow
            reportProgress?.Invoke("Scattering plants");
            map.plants.PlantWorld(random, reserved);

            map.vines.HangInWorld(random);

            // After the plants, which are needed more
            reportProgress?.Invoke("Scattering decorations");
            WorldDecorator.ScatterDecorations(map, random, reserved);

            reportProgress?.Invoke("Hanging cobwebs");
            WorldDecorator.HangCobwebs(map, random);

            // Last, because nothing may change the ground they need anymore
            reportProgress?.Invoke("Setting traps");
            SecretDoorWirer.Generate(map, random, world.Dungeons);
            TrapGenerator.TrapChests(map, random);
            TrapGenerator.Generate(map, random, world.Dungeons);
        }

        /// <summary>Creates the tiles of a matrix of blocks, by their global id.</summary>
        private static CollisionTile[] CreateTiles(int[,] blocks)
        {
            int width = blocks.GetLength(0), height = blocks.GetLength(1);
            var tiles = new CollisionTile[width * height];
            Parallel.For(0, height, row =>
            {
                for (int col = 0; col < width; col++)
                {
                    int globalId = row * width + col;
                    tiles[globalId] = new CollisionTile(Global.ReferenceTiles[blocks[col, row]], col, row, 0, globalId);
                }
            });
            return tiles;
        }

        /// <summary>Completes the chunks one by one with their background, and lets go of each once it is saved.</summary>
        private IEnumerable<KeyValuePair<int, Chunk>> TakeGeneratedChunks(WorldGenContext world)
        {
            for (int i = 0; i < map.Chunks.Length; i++)
            {
                var chunk = map.Chunks[i];
                map.Chunks[i] = null;
                if (chunk.BackgroundTiles == null) AddBackground(chunk, world);
                yield return new KeyValuePair<int, Chunk>(i + 1, chunk);
            }
        }

        private static void AddBackground(Chunk chunk, WorldGenContext world)
        {
            chunk.BackgroundTiles = new BackgroundTile[chunk.Tiles.Length];
            for (int i = 0; i < chunk.Tiles.Length; i++)
            {
                var tile = chunk.Tiles[i];
                var wall = Global.ReferenceTiles[world.Walls[tile.X, tile.Y]];
                var bgTile = new CollisionTile(wall, tile.X, tile.Y, i, tile.GlobalId).ToBackgroundTile();
                bgTile.Color = "Gray";
                bgTile.LocalId = i;
                bgTile.ChunkId = tile.ChunkId;
                chunk.BackgroundTiles[i] = bgTile;
            }
        }

        /// <summary>Whether a chunk has open sky in it or right above. Decorating the surface changes the background there.</summary>
        private bool IsNearSky(Chunk chunk, WorldGenContext world)
        {
            var first = chunk.Tiles[0];
            for (int x = first.X; x < first.X + Global.ChunkSize; x++)
            {
                for (int y = System.Math.Max(0, first.Y - 1); y < first.Y + Global.ChunkSize && !map.IsBelowSky(y); y++)
                {
                    if (world.Walls[x, y] == (int)TileType.Air) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Splits the map in chunks. Those that are not near the sky get no background until they are saved:
        /// a tile takes a lot of memory, and large worlds have millions of them.
        /// </summary>
        private void ToChunks(WorldGenContext world, CollisionTile[] tiles)
        {
            // Use ceiling to include partial sectors if map size isn't an exact multiple of chunk size
            var SectorsInX = (map.TilesWide + Global.ChunkSize - 1) / Global.ChunkSize;
            var SectorsInY = (map.TilesHigh + Global.ChunkSize - 1) / Global.ChunkSize;
            int totalChunks = SectorsInX * SectorsInY;
            var chunks = new Chunk[totalChunks];

            var blockCount = 1;
            var chunkIndex = 0;
            var pointOnscreenCounter = 0;

            for (var gridY = 0; gridY < SectorsInY; gridY++)
            {
                for (var gridX = 0; gridX < SectorsInX; gridX++)
                {
                    var chunk = new Chunk();
                    chunk.PositionOnscreen = pointOnscreenCounter++;
                    var localChunkCounter = 0;

                    for (var localY = 0; localY < Global.ChunkSize; localY++)
                    {
                        // iterate local coords inside the chunk
                        for (var localX = 0; localX < Global.ChunkSize; localX++)
                        {
                            var globalX = gridX * Global.ChunkSize + localX;
                            if (globalX >= map.TilesWide) break; // outside map columns

                            var globalY = gridY * Global.ChunkSize + localY;
                            if (globalY >= map.TilesHigh) break; // outside map rows

                            // global index in row-major order (same as GenRow)
                            var globalId = globalY * map.TilesWide + globalX;

                            var tile = tiles[globalId];

                            bool isEdgeTile = localX == 0 || localX == Global.ChunkSize - 1 || localY == 0 || localY == Global.ChunkSize - 1;

                            // Update tile metadata (1-based chunkId for compatibility)
                            tile.ChunkId = chunkIndex + 1;
                            tile.IsEdgeTile = isEdgeTile;
                            tile.LocalId = localChunkCounter;
                            tile.GlobalId = globalId;

                            // store into chunk.Tiles using local index
                            chunk.Tiles[localChunkCounter] = tile;
                            if (tile.Water > 0)
                            {
                                chunk.HasWater = true;
                            }

                            blockCount++;
                            localChunkCounter++;
                        }
                    }
                    chunk.BackgroundTiles = null;
                    if (IsNearSky(chunk, world)) AddBackground(chunk, world);
                    chunks[chunkIndex] = chunk;
                    chunkIndex++;
                }
            }
            map.Chunks = chunks;
        }
        #endregion
    }
}