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
using TileMaster.WorldGeneration;

namespace TileMaster.Manager
{
    public class MapManager
    {

        private WorldData worldData;
        private Map.Map map;
        //The map dictionary used for map generation. Only kept while it lasts, because it takes a lot of memory
        public Dictionary<int, CollisionTile> MapDictionary { get; set; }

        private ConcurrentQueue<(int index, Chunk chunk)> _loadedChunksQueue = new ConcurrentQueue<(int index, Chunk chunk)>();
       
        private HashSet<int> _loadingChunks = new HashSet<int>();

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
                    WorldHeight = Global.MapHeightMultiplier,
                    WorldWidth = Global.MapWidthMultiplier
                };
            }

            worldData.TimeOfDay = map.dayNight.TimeOfDay;
            worldData.Weather = map.weather.Current;
            worldData.WeatherTimeLeft = map.weather.TimeLeft;
            worldData.Saplings = map.saplings.TimeLeft;

            for (int i = 0; i < (map.Chunks?.Length ?? 0); i++)
            {
                if (map.Chunks[i] != null && (!onlyModified || map.Chunks[i].HasBeenModified)) KeepUnsaved(i);
            }

            List<GroundItem> groundItems = null;
            if (player != null)
            {
                groundItems = Game.GetInstance()?.PickupManager?.GetItems() ?? new List<GroundItem>();
                // The cursor is not saved, so what it carries is saved as if it had been dropped
                if (Global.HeldItem != null)
                {
                    var center = player.GetRectangle().Center;
                    groundItems.Add(new GroundItem { X = center.X, Y = center.Y, Stack = Global.HeldItem });
                }
            }
            return SaveDataManager.CreateSnapshot(worldData, new Dictionary<int, byte[]>(_unsavedChunks), map.explored.GetSaveData(), player, groundItems);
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
            var gameInstance = Game.GetInstance();
            worldData = SaveDataManager.LoadGame();
            _unsavedChunks.Clear();

            if (worldData == null) throw new System.IO.InvalidDataException("The world could not be read");

            Global.SetMapSize(worldData.WorldWidth, worldData.WorldHeight);
            map.Width = Global.MapWidth * Global.TileSize;
            map.Height = Global.MapHeight * Global.TileSize;

            map.dayNight.TimeOfDay = worldData.TimeOfDay;
            map.weather.Restore(worldData.Weather, worldData.WeatherTimeLeft);
            map.saplings.TimeLeft = worldData.Saplings;

            if (player != null)
            {
                var playerData = SaveDataManager.LoadPlayerData();
                gameInstance?.PickupManager?.SetItems(playerData?.GroundItems, player);
                if (playerData != null)
                {
                    player.SetPosition(new Vector2(playerData.X, playerData.Y));
                    player.Layer = playerData.Layer;
                    player.Inventory = playerData.Inventory;
                    player.ActionBar = playerData.ActionBar;
                    if (playerData.Equipment != null) player.Equipment = playerData.Equipment;
                    player.Age = playerData.Age ?? player.GuessAge();
                }
                else
                {
                    // The first time in this world
                    player.SetPosition(Entity.Entity.SpawnPoint);
                    // Everything else has to be found or made, but nothing can be mined without a pickaxe, and making one takes metal
                    player.ActionBar[0] = new InventoryItem(Global.ReferenceItems[(int)Items.CopperPickaxe], 1);
                }
            }

            map.explored.Reset(SaveDataManager.LoadExplored());

            int totalChunks = worldData.WorldWidth * worldData.WorldHeight;
            map.Chunks = new Chunk[totalChunks];

            Global.IsMapLoaded = true;
        }

        public void ProcessPendingChunks()
        {
            while (_loadedChunksQueue.TryDequeue(out var result))
            {
                if (map.Chunks != null && result.index >= 0 && result.index < map.Chunks.Length)
                {
                    map.Chunks[result.index] = result.chunk;
                    // Grass edges and trees depend on neighbours, including tiles of chunks loaded before this one
                    map.RefreshChunkVisuals(result.index);
                    map.water.WakeChunk(result.index);
                    map.falling.WakeChunk(result.index);
                    // Newly loaded tiles need lighting
                    map.tileShadeMgr.MarkDirty();
                }

                // Remove from loading set based on chunk ID (1-based)
                if (result.chunk != null)
                {
                    // We could track by ID here, but removing by index logic is tricky since we only have index here easily
                    // Actually we can reconstruct ID
                    int id = result.index + 1;
                    lock (_loadingChunks) { _loadingChunks.Remove(id); }
                }
            }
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
                                var chunk = unsaved != null ? SaveDataManager.DeserializeChunk(unsaved, chunkId) : SaveDataManager.LoadChunk(chunkId);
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
            // Those of the last world
            ContainerManager.Containers = new Dictionary<System.Guid, Container>();
            StationManager.Clear();

            int seed = Game.rnd.Next(100000000); // Master seed for the world
            var world = WorldGenerator.Generate(seed, reportProgress);

            reportProgress?.Invoke("Generating map dictionary");
            MapDictionary = GenerateMapDictionary(world.Tiles);
            foreach (var tile in MapDictionary.Values)
            {
                tile.Water = world.Water[tile.X, tile.Y];
                tile.IsLava = world.Lava[tile.X, tile.Y];
            }
            ImageHelper.SaveMapDictionaryAsImage(MapDictionary, "GeneratedMap.png");

            reportProgress?.Invoke("Decorating map");
            WorldDecorator.DecorateCaves(MapDictionary);

            reportProgress?.Invoke("Generating chunks");
            ToChunks(world);
            MapDictionary = null;

            // Before the trees, which keep away from them
            reportProgress?.Invoke("Building structures");
            var random = new System.Random(seed);
            var reserved = StructureGenerator.GetReservedColumns(StructureGenerator.Generate(map, random));

            reportProgress?.Invoke("Planting trees");
            WorldDecorator.PlantTrees(map, random, reserved);
            WorldDecorator.PlantDesert(map, random, reserved);
            WorldDecorator.PlantTundra(map, random, reserved);
            WorldDecorator.PlantFungalTrees(map, random);

            // After the trees, which need full blocks under them
            reportProgress?.Invoke("Smoothing slopes");
            WorldDecorator.AddSlopes(map, random, reserved);
            // these chunks are only saved; textures are chosen when they are loaded again
            map.ModifiedTiles.Clear();
            map.water.Sleep();
            map.falling.Sleep();

            // Initialize worldData properly for saving
            worldData = new WorldData
            {
                WorldHeight = Global.MapHeightMultiplier,
                WorldWidth = Global.MapWidthMultiplier,
                TimeOfDay = map.dayNight.TimeOfDay,
                Weather = map.weather.Current,
                WeatherTimeLeft = map.weather.TimeLeft,
                Saplings = map.saplings.TimeLeft
            };

            map.explored.Reset();
            reportProgress?.Invoke("Saving map to file");
            SaveDataManager.SaveGame(worldData, TakeGeneratedChunks(world), map.explored.GetSaveData());
            // Only the chunks around the player are loaded again
            map.Chunks = null;
        }
        /// <summary>
        /// Generate a dictionary map from a 2d integer array using threads
        /// </summary>
        /// <param name="mapMatrice"></param>
        public Dictionary<int, CollisionTile> GenerateMapDictionary(int[,] mapMatrice)
        {
            int width = mapMatrice.GetLength(0);
            int height = mapMatrice.GetLength(1);
            int totalTiles = width * height;

            // 1. Pre-allocate an array to hold the results (fastest way to work in parallel)
            var tileArray = new CollisionTile[totalTiles];

            // 2. Use Parallel.For to handle thread pooling automatically
            Parallel.For(0, width, col =>
            {
                for (int row = 0; row < height; row++)
                {
                    int tileId = mapMatrice[col, row];
                    var tType = Global.ReferenceTiles[tileId];

                    // Use row-major indexing
                    int globalId = row * width + col;

                    tileArray[globalId] = new CollisionTile(tType, col, row, 0, globalId);
                }
            });

            // 3. Convert the array to a dictionary
            var dictionary = new Dictionary<int, CollisionTile>(totalTiles);
            foreach (var tile in tileArray) dictionary.Add(tile.GlobalId, tile);
            return dictionary;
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
        private static bool IsNearSky(Chunk chunk, WorldGenContext world)
        {
            var first = chunk.Tiles[0];
            for (int x = first.X; x < first.X + Global.ChunkSize; x++)
            {
                for (int y = System.Math.Max(0, first.Y - 1); y < first.Y + Global.ChunkSize && !Global.IsBelowSky(y); y++)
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
        private void ToChunks(WorldGenContext world)
        {
            // Use ceiling to include partial sectors if map size isn't an exact multiple of chunk size
            var SectorsInX = (Global.MapWidth + Global.ChunkSize - 1) / Global.ChunkSize;
            var SectorsInY = (Global.MapHeight + Global.ChunkSize - 1) / Global.ChunkSize;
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
                            if (globalX >= Global.MapWidth) break; // outside map columns

                            var globalY = gridY * Global.ChunkSize + localY;
                            if (globalY >= Global.MapHeight) break; // outside map rows

                            // global index in row-major order (same as GenRow)
                            var globalId = globalY * Global.MapWidth + globalX;

                            var tile = MapDictionary[globalId];
                            //if (!MapDictionary.TryGetValue(globalId, out var tile))
                            //    continue; // defensive: skip missing entries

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

                            // also update the master map entry
                            MapDictionary[globalId].IsEdgeTile = isEdgeTile;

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