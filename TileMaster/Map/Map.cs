using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;

namespace TileMaster.Map
{
    public class Map
    {
        public TileInspector tileInspector;
        public GrassManager grass;
        public WaterManager water;
        public TileShadeManager tileShadeMgr;
        public MapManager mapManager;

        // The chunk array used for chunk storage (0-indexed, row-major order)
        public Chunk[] Chunks { get; set; }

        /// <summary>
        /// The list of modified tiles
        /// </summary>
        public List<CollisionTile> ModifiedTiles { get; set; }

        /// <summary>
        /// The tile manager used for tile storage and management
        /// </summary>
        public TileManager TileMgr { get; set; }

        /// <summary>
        /// The width of the map
        /// </summary>
        public int Width { get; set; }

        /// <summary>
        /// The height of the map
        /// </summary>
        public int Height { get; set; }

        public Map()
        {
            Chunks = null; // Will be initialized by MapManager
            TileMgr = new TileManager();
            grass = new GrassManager(this);
            water = new WaterManager(this);
            tileInspector = new TileInspector(this);
            mapManager = new MapManager(this);
            tileShadeMgr = new TileShadeManager(this);
            ModifiedTiles = new List<CollisionTile>();
        }

        /// <summary>
        /// Returns the number of chunks per row
        /// </summary>
        public int ChunksPerRow => Global.MapWidth / Global.ChunkSize;

        /// <summary>
        /// Returns the total number of chunks
        /// </summary>
        public int TotalChunks => (Global.MapWidth / Global.ChunkSize) * (Global.MapHeight / Global.ChunkSize);

        /// <summary>
        /// Gets a chunk by its 1-based ID (for backward compatibility)
        /// </summary>
        public Chunk GetChunk(int chunkId)
        {
            int index = chunkId - 1; // Convert 1-based to 0-based
            if (index < 0 || Chunks == null || index >= Chunks.Length)
                return null;
            return Chunks[index];
        }

        /// <summary>
        /// Converts global tile coordinates to local chunk index (0-based within the chunk's Tiles array)
        /// </summary>
        public static int GlobalToLocalIndex(int globalX, int globalY)
        {
            int localX = globalX % Global.ChunkSize;
            int localY = globalY % Global.ChunkSize;
            return localY * Global.ChunkSize + localX;
        }

        /// <summary>
        /// Converts global tile coordinates to chunk index (0-based)
        /// </summary>
        public int GlobalToChunkIndex(int globalX, int globalY)
        {
            int chunkX = globalX / Global.ChunkSize;
            int chunkY = globalY / Global.ChunkSize;
            return chunkY * ChunksPerRow + chunkX;
        }

        /// <summary>
        /// Retrieves a tile by its global ID using mathematical extrapolation.
        /// </summary>
        public CollisionTile GetTileByGlobalId(int globalId)
        {
            if (globalId < 0 || globalId >= Global.MapWidth * Global.MapHeight)
                return null;

            int x = globalId % Global.MapWidth;
            int y = globalId / Global.MapWidth;
            return GetTileAt(x, y);
        }

        /// <summary>
        /// Retrieves a background tile by its global ID using mathematical extrapolation.
        /// </summary>
        public BackgroundTile GetBackgroundTileByGlobalId(int globalId)
        {
            if (globalId < 0 || globalId >= Global.MapWidth * Global.MapHeight)
                return null;

            int x = globalId % Global.MapWidth;
            int y = globalId / Global.MapWidth;
            return GetBackgroundTileAt(x, y);
        }

        /// <summary>
        /// Retrieves a tile by its global coordinates using mathematical extrapolation.
        /// </summary>
        public CollisionTile GetTileAt(int globalX, int globalY)
        {
            // out of bounds guard
            if (globalX < 0 || globalY < 0 || globalX >= Global.MapWidth || globalY >= Global.MapHeight)
            {
                return null;
            }

            // determine chunk index (0-based)
            int chunkIndex = GlobalToChunkIndex(globalX, globalY);

            // Prefer the loaded chunk tile (has textures and runtime state) if available
            if (Chunks != null && chunkIndex >= 0 && chunkIndex < Chunks.Length)
            {
                var chunk = Chunks[chunkIndex];
                if (chunk != null && chunk.Tiles != null)
                {
                    int localIndex = GlobalToLocalIndex(globalX, globalY);
                    if (localIndex >= 0 && localIndex < chunk.Tiles.Length)
                    {
                        return chunk.Tiles[localIndex];
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Retrieves a background tile by its global coordinates using mathematical extrapolation.
        /// </summary>
        public BackgroundTile GetBackgroundTileAt(int globalX, int globalY)
        {
            // out of bounds guard
            if (globalX < 0 || globalY < 0 || globalX >= Global.MapWidth || globalY >= Global.MapHeight)
            {
                return null;
            }

            // determine chunk index (0-based)
            int chunkIndex = GlobalToChunkIndex(globalX, globalY);

            // Prefer the loaded chunk tile (has textures and runtime state) if available
            if (Chunks != null && chunkIndex >= 0 && chunkIndex < Chunks.Length)
            {
                var chunk = Chunks[chunkIndex];
                if (chunk != null && chunk.BackgroundTiles != null)
                {
                    int localIndex = GlobalToLocalIndex(globalX, globalY);
                    if (localIndex >= 0 && localIndex < chunk.BackgroundTiles.Length)
                    {
                        return chunk.BackgroundTiles[localIndex];
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// Checks if the map data exists
        /// </summary>
        public bool CheckIfMapDataExists()
        {
            return File.Exists($"{Global.SaveDataFolderName}/map.tlm");
        }

        #region Modify Tiles
        /// <summary>
        /// Sets a tile at a given global ID
        /// </summary>
        public bool SetTile(int chunkId, int globalId, int referenceTileId)
        {
            var targetTile = GetTileByGlobalId(globalId);
            if (CheckTileForPlacedItem(targetTile))
            {
                //We cannot put tiles on top of placed items
                return false;
            }
            if (CheckIFTargetTileIsOfTheSameBaseType(targetTile, Global.ReferenceTiles[referenceTileId]))
            {
                //its already that tile, no need to change
                return false;
            }
            SetTile(targetTile, referenceTileId);
            return true;
        }
        private bool CheckIFTargetTileIsOfTheSameBaseType(Tile sourceTile, Tile destinationTile)
        {
            if (sourceTile.TileId == (int)TileType.Dirt || sourceTile.TileId == (int)TileType.DirtWithGrass)
            {
                if (destinationTile.TileId == (int)TileType.Dirt || destinationTile.TileId == (int)TileType.DirtWithGrass)
                {
                    //dirt and dirt with grass are considered the same base type
                    return true;
                }
            }
            if (sourceTile.TileId == destinationTile.TileId)
            {
                return true;
            }
            return false;
        }
        public bool CheckTileForPlacedItem(Tile targetTile)
        {
            //we cannot place solid tiles over placed items
            if (targetTile.PlacedItem is not null)
            {
                return true;
            }
            else if (targetTile.MultiTileOffset != Point.Zero)
            {
                targetTile = GetTileAt(targetTile.X + targetTile.MultiTileOffset.X, targetTile.Y + targetTile.MultiTileOffset.Y);
                if (targetTile.PlacedItem is not null)
                {
                    return true;
                }
            }
            return false;
        }
        /// <summary>
        /// Places an item at a given global ID
        /// </summary>
        public void PlaceItem(int chunkId, int globalId, Item item)
        {
            var targetTile = GetTileByGlobalId(globalId);
            if (targetTile == null) return;

            int startX = targetTile.X;
            int startY = targetTile.Y;

            // 1. Validation Logic for the entire NxM area
            for (int ix = 0; ix < item.Width; ix++)
            {
                for (int iy = 0; iy < item.Height; iy++)
                {
                    var currentTile = GetTileAt(startX + ix, startY + iy);
                    if (currentTile == null)
                    {
                        if (Game.GetInstance() != null)
                            Game.LogMessage("Item placement out of bounds.", Color.Red);
                        return;
                    }

                    // Check if already occupied by a solid block or another item
                    if ((currentTile.IsSolid && currentTile.TileId != (int)TileType.Air) || currentTile.PlacedItem != null || currentTile.MultiTileOffset != Point.Zero)
                    {
                        if (Game.GetInstance() != null)
                            Game.LogMessage("Area is already occupied.", Color.Red);
                        return;
                    }
                }
            }

            // 2. Check for support (Background or other criteria)
            // For multi-tile objects, we check if at least one tile has support? 
            // Or if the bottom row has support? Usually, multi-tile objects need floor support.
            bool hasSupport = false;

            for (int ix = 0; ix < item.Width; ix++)
            {
                // Check floor support for the bottom row of the object
                var tileBelow = GetTileAt(startX + ix, startY + item.Height);
                if (tileBelow != null && tileBelow.IsSolid)
                {
                    hasSupport = true;
                    break;
                }

                // Check background support for ANY tile if item allows it
                if (item.PlaceableOnBackground)
                {
                    for (int iy = 0; iy < item.Height; iy++)
                    {
                        var bgTile = GetBackgroundTileAt(startX + ix, startY + iy);
                        if (bgTile != null && bgTile.TileId != (int)TileType.Air)
                        {
                            hasSupport = true;
                            break;
                        }
                    }
                }
                if (hasSupport) break;
            }

            if (!hasSupport)
            {
                if (Game.GetInstance() != null)
                    Game.LogMessage("Item needs support (background wall or solid ground).", Color.Red);
                return;
            }

            // 3. Placement
            Guid? containerId = null;
            if (item.IsContainer)
            {
                var container = ContainerManager.CreateContainer();
                containerId = container.Id;
            }

            for (int ix = 0; ix < item.Width; ix++)
            {
                for (int iy = 0; iy < item.Height; iy++)
                {
                    var currentTile = GetTileAt(startX + ix, startY + iy);

                    if (ix == 0 && iy == 0)
                    {
                        // Master Tile
                        currentTile.PlacedItem = item;
                        currentTile.MultiTileOffset = Point.Zero;
                    }
                    else
                    {
                        // Slave Tile
                        currentTile.PlacedItem = null;
                        currentTile.MultiTileOffset = new Point(-ix, -iy);
                    }

                    currentTile.ContainerId = containerId;
                    currentTile.IsOccupied = false; // Item-only tile is not a block
                    currentTile.IsSolid = false;    // Items don't block movement normally
                    currentTile.Hardness = item.Hardness;
                    currentTile.MiningProgress = 0;

                    var actualChunk = GetChunk(currentTile.ChunkId);
                    if (actualChunk != null)
                    {
                        actualChunk.HasBeenModified = true;
                        actualChunk.NeedUpdate = true;
                    }
                    AddTileToModificationTracker(currentTile);
                }
            }
        }

        /// <summary>
        /// Performs an action on a tile at a given global ID and action
        /// </summary>
        public List<Item> PerformActionOnTile(int chunkId, int globalId, ToolAction action, Item tool = null)
        {
            var droppedItems = new List<Item>();
            var targetTile = GetTileByGlobalId(globalId);
            if (targetTile == null) return droppedItems;

            if (action == ToolAction.MineBlock)
            {
                // Multi-hit logic: resolve master tile
                var masterTile = targetTile;
                if (targetTile.MultiTileOffset != Point.Zero)
                {
                    masterTile = GetTileAt(targetTile.X + targetTile.MultiTileOffset.X, targetTile.Y + targetTile.MultiTileOffset.Y);
                }

                // Special Case: DirtWithGrass transforms to Dirt on first action
                if (masterTile != null && masterTile.TileId == (int)TileType.DirtWithGrass)
                {
                    SetTile(masterTile, (int)TileType.Dirt);
                    return droppedItems;
                }

                // Apply damage if tile is not air or is a placed item
                if (masterTile != null && (masterTile.TileId != (int)TileType.Air || masterTile.PlacedItem != null))
                {
                    int damage = tool?.ToolPower ?? 100;
                    masterTile.MiningProgress += damage;

                    if (masterTile.MiningProgress < masterTile.Hardness)
                    {
                        Game.LogMessage($"{masterTile.Name}: {masterTile.MiningProgress}/{masterTile.Hardness}", Color.White, 50);
                        return droppedItems;
                    }
                    masterTile.MiningProgress = 0;
                }

                // Check if it's a multi-tile part
                if (targetTile.MultiTileOffset != Point.Zero || targetTile.PlacedItem != null)
                {
                    // masterTile is already resolved above
                    if (masterTile != null && masterTile.PlacedItem != null)
                    {
                        var item = masterTile.PlacedItem;
                        droppedItems.Add(item);
                        int mX = masterTile.X;
                        int mY = masterTile.Y;

                        // Clear all parts
                        for (int ix = 0; ix < item.Width; ix++)
                        {
                            for (int iy = 0; iy < item.Height; iy++)
                            {
                                var part = GetTileAt(mX + ix, mY + iy);
                                if (part != null)
                                {
                                    if (part.ContainerId.HasValue)
                                    {
                                        ContainerManager.RemoveContainer(part.ContainerId.Value);
                                    }
                                    part.PlacedItem = null;
                                    part.ContainerId = null;
                                    part.MultiTileOffset = Point.Zero;
                                    part.MiningProgress = 0;
                                    SetTileAsAir(targetTile);
                                }
                            }
                        }
                        return droppedItems;
                    }
                }

                // Standard block removal
                if (targetTile.TileId != (int)TileType.Air)
                {
                    var item = Global.ReferenceItems.FirstOrDefault(i => i.IsTile && i.TileId == targetTile.TileId);
                    if (item != null)
                    {
                        droppedItems.Add(item);
                    }
                    targetTile.MiningProgress = 0;
                    SetTileAsAir(targetTile);
                }
            }
            else if (action == ToolAction.TransformBlock)
            {
                HammerTile(targetTile);
            }

            return droppedItems;
        }
        public void HammerTile(Tile targetTile)
        {
            var referenceTile = Global.ReferenceTiles[targetTile.TileId];

            if (!targetTile.IsSlope)
            {
                // First time hammering - convert to slope
                targetTile.IsSlope = true;
                targetTile.SlopeRotation = 0;
                targetTile.Rotation = 0f;
                
                var SlopeTextureRectangle = Global.AtlasMap.FirstOrDefault(x => x.Key.StartsWith(targetTile.Name) && x.Key.EndsWith("Slope"));

                if (SlopeTextureRectangle.Key is not null)
                {
                    targetTile.SourceRectangle = SlopeTextureRectangle.Value.Rectangle;
                    targetTile.TextureName = SlopeTextureRectangle.Key;
                    targetTile.TextureId = SlopeTextureRectangle.Value.TextureId;
                }
                else
                {
                    // If no slope texture found, don't convert to slope
                    targetTile.IsSlope = false;
                    return;
                }
            }
            else
            {
                // Already a slope - cycle rotation or revert
                targetTile.SlopeRotation++;

                if (targetTile.SlopeRotation < 4)
                {
                    // Rotate the tile (90, 180, 270 degrees)
                    targetTile.Rotation = targetTile.SlopeRotation * (MathF.PI / 2f);
                }
                else
                {
                    // Revert to original texture
                    targetTile.IsSlope = false;
                    targetTile.SlopeRotation = 0;
                    targetTile.Rotation = 0f;

                    //TODO apply random for alternative tiles
                    targetTile.Texture = referenceTile.Texture;

                    targetTile.TextureName = targetTile.Texture?.Name ?? "None";
                }
            }

            AddTileToModificationTracker(targetTile);
        }
        /// <summary>
        /// Updates a given tile with a new reference tile
        /// </summary>
        public void SetTile(Tile targetTile, int referenceTileId, string textureName = null, float rotation = 0f)
        {
            var referenceTile = Global.ReferenceTiles[referenceTileId];
            targetTile.Name = ((TileType)referenceTileId).ToString();
            targetTile.SourceRectangle = GetSourceRectangle(referenceTile.TextureName);
            targetTile.TextureName = referenceTile.TextureName;
            targetTile.TileId = referenceTileId;
            targetTile.IsOccupied = referenceTile.IsOccupied;
            targetTile.IsSolid = referenceTile.IsSolid;
            targetTile.TextureId = referenceTile.TextureId;
            targetTile.Rotation = rotation;
            targetTile.Hardness = referenceTile.Hardness;
            targetTile.MiningProgress = 0;
            var chunk = GetChunk(targetTile.ChunkId);
            if (chunk != null)
            {
                chunk.NeedUpdate = true;
                chunk.HasBeenModified = true;
                if (referenceTileId == (int)TileType.Water)
                {
                    chunk.HasWater = true;
                }
            }
            AddTileToModificationTracker(targetTile);
        }

        Rectangle GetSourceRectangle(string name)
        {
            // Air has no texture in the atlas
            if (name == "Air")
            {
                return Rectangle.Empty;
            }
            //TODO fix this
            if (!char.IsDigit(name[name.Length - 1]))
            {
                name += "1";
            }
            var rectangleData = Global.AtlasMap[name];
            if (rectangleData.HaveAlternativeData)
            {
                return rectangleData.AlternativeRectangles[new Random().Next(0, rectangleData.AlternativeRectangles.Count)];
            }
            return rectangleData.Rectangle;
        }
        /// <summary>
        /// Set a tile as air (empty)
        /// </summary>
        public void SetTileAsAir(Tile targetTile)
        {
            var referenceTile = Global.ReferenceTiles[0];
            targetTile.Name = referenceTile.Name;
            targetTile.TextureName = referenceTile.TextureName;
            targetTile.TileId = 0;
            targetTile.IsOccupied = referenceTile.IsOccupied;
            targetTile.IsSolid = referenceTile.IsSolid;
            targetTile.TextureId = referenceTile.TextureId;
            targetTile.Rotation = 0;
            targetTile.Hardness = referenceTile.Hardness;
            targetTile.MiningProgress = 0;
            targetTile.IsSlope = false;
            var chunk = GetChunk(targetTile.ChunkId);
            if (chunk != null)
            {
                chunk.NeedUpdate = true;
                chunk.HasBeenModified = true;
            }
            AddTileToModificationTracker(targetTile);
        }
 
        /// <summary>
        /// Sets a background tile at a given global ID
        /// </summary>
        public void SetBackgroundTile(int chunkId, int globalId, int referenceTileId)
        {
            var targetTile = GetBackgroundTileByGlobalId(globalId);
            if (targetTile == null) return;
            SetBackgroundTile(targetTile, referenceTileId);
        }

        /// <summary>
        /// Updates a background tile in the map
        /// </summary>
        public void SetBackgroundTile(BackgroundTile targetTile, int referenceTileId, float rotation = 0f)
        {
            var referenceTile = Global.ReferenceTiles.FirstOrDefault(x => x.TileId == referenceTileId);


            //TODO apply random for alternative tiles
            targetTile.Texture = referenceTile.Texture;


            targetTile.Name = ((TileType)referenceTileId).ToString();
            targetTile.TextureName = targetTile.Texture?.Name ?? "None";
            targetTile.TileId = referenceTileId;
            targetTile.Rotation = rotation;
            targetTile.Hardness = referenceTile.Hardness;
            targetTile.MiningProgress = 0;
            targetTile.Color = "Gray"; // Ensure background tiles stay dark/dimmed

            var chunk = GetChunk(targetTile.ChunkId);
            if (chunk != null)
            {
                chunk.NeedUpdate = true;
                chunk.HasBeenModified = true;
            }
            // AddTileToModificationTracker(targetTile); // TODO: Add tracker for background tiles if needed
            tileShadeMgr.MarkDirty();

            UpdateBackgroundTile(targetTile);
        }

        /// <summary>
        /// Updates a background tile in the map
        /// </summary>
        public void UpdateBackgroundTile(BackgroundTile updated)
        {
            int globalX = updated.X;
            int globalY = updated.Y;
            int chunkIndex = GlobalToChunkIndex(globalX, globalY);

            if (Chunks != null && chunkIndex >= 0 && chunkIndex < Chunks.Length)
            {
                var chunk = Chunks[chunkIndex];
                if (chunk != null && chunk.BackgroundTiles != null)
                {
                    int localIndex = GlobalToLocalIndex(globalX, globalY);
                    if (localIndex >= 0 && localIndex < chunk.BackgroundTiles.Length)
                    {
                        chunk.BackgroundTiles[localIndex] = updated;
                    }
                }
            }
        }

        /// <summary>
        /// Adds a tile to the modification tracker
        /// </summary>
        private void AddTileToModificationTracker(Tile tile)
        {
            if (!ModifiedTiles.Contains((CollisionTile)tile))
            {
                ModifiedTiles.Add((CollisionTile)tile);
            }
        }
        #endregion

        /// <summary>
        /// Checks whether a chunk is present in the array
        /// </summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <returns></returns>
        private bool IsChunkPresent(int chunkId)
        {
            int index = chunkId - 1;
            return Chunks != null && index >= 0 && index < Chunks.Length && Chunks[index] != null;
        }
        /// <summary>
        /// Checks whether a block is at the specified chunk (by globalId)
        /// </summary>
        /// <param name="chunkId">1-based chunk ID</param>
        /// <param name="globalId">Global tile ID</param>
        /// <returns></returns>
        public bool IsBlockOnChunk(int chunkId, int globalId)
        {
            var tile = GetTileByGlobalId(globalId);
            return tile != null && tile.ChunkId == chunkId;
        }

        /// <summary>
        /// Draws the background and foreground tiles inside <paramref name="visibleTiles"/> (tile coordinates).
        /// </summary>
        public void Draw(SpriteBatch spriteBatch, Rectangle visibleTiles)
        {
            if (Chunks == null || visibleTiles.Width <= 0 || visibleTiles.Height <= 0) return;

            int cs = Global.ChunkSize;
            int firstChunkX = visibleTiles.Left / cs;
            int lastChunkX = (visibleTiles.Right - 1) / cs;
            int firstChunkY = visibleTiles.Top / cs;
            int lastChunkY = (visibleTiles.Bottom - 1) / cs;

            // Draw background tiles first to ensure they are behind foreground
            for (int cy = firstChunkY; cy <= lastChunkY; cy++)
            {
                for (int cx = firstChunkX; cx <= lastChunkX; cx++)
                {
                    var chunk = GetChunkAt(cx, cy);
                    if (chunk?.BackgroundTiles == null) continue;
                    GetLocalRange(cx, cy, visibleTiles, out int lx0, out int lx1, out int ly0, out int ly1);

                    for (int ly = ly0; ly < ly1; ly++)
                    {
                        for (int lx = lx0; lx < lx1; lx++)
                        {
                            int i = ly * cs + lx;
                            var bgTile = chunk.BackgroundTiles[i];
                            if (bgTile == null || bgTile.TileId == (int)TileType.Air) continue;

                            // Skip drawing background tile if obscured by a solid opaque foreground tile
                            var fgTile = chunk.Tiles[i];
                            if (fgTile != null && fgTile.IsSolid && !fgTile.IsSlope && fgTile.PlacedItem == null)
                            {
                                continue;
                            }

                            // Ensure background tiles are visually dimmed if needed
                            if (bgTile.Color == "Gray" && !bgTile.ColorArgb.HasValue && !bgTile.ColorFilter.HasValue)
                            {
                                bgTile.ColorFilter = Color.Gray;
                            }
                            bgTile.Draw(spriteBatch);
                        }
                    }
                }
            }

            // Draw foreground tiles
            for (int cy = firstChunkY; cy <= lastChunkY; cy++)
            {
                for (int cx = firstChunkX; cx <= lastChunkX; cx++)
                {
                    var chunk = GetChunkAt(cx, cy);
                    if (chunk?.Tiles == null) continue;
                    GetLocalRange(cx, cy, visibleTiles, out int lx0, out int lx1, out int ly0, out int ly1);

                    for (int ly = ly0; ly < ly1; ly++)
                    {
                        for (int lx = lx0; lx < lx1; lx++)
                        {
                            var tile = chunk.Tiles[ly * cs + lx];
                            if (tile == null) continue;
                            if (tile.TileId != (int)TileType.Air || tile.PlacedItem is not null)
                            {
                                if (Global.MarkTilesOnTheEdge && tile.IsEdgeTile)
                                {
                                    tile.Color = "Gray";
                                }
                                tile.Draw(spriteBatch);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Gets a loaded chunk by its chunk grid coordinates, or null.
        /// </summary>
        private Chunk GetChunkAt(int chunkX, int chunkY)
        {
            int index = chunkY * ChunksPerRow + chunkX;
            if (chunkX < 0 || chunkX >= ChunksPerRow || index < 0 || index >= Chunks.Length) return null;
            return Chunks[index];
        }

        /// <summary>
        /// Clips <paramref name="tiles"/> to the chunk at (<paramref name="chunkX"/>, <paramref name="chunkY"/>),
        /// returning local tile ranges (start inclusive, end exclusive).
        /// </summary>
        private static void GetLocalRange(int chunkX, int chunkY, Rectangle tiles, out int lx0, out int lx1, out int ly0, out int ly1)
        {
            int cs = Global.ChunkSize;
            int originX = chunkX * cs;
            int originY = chunkY * cs;
            lx0 = Math.Max(tiles.Left - originX, 0);
            lx1 = Math.Min(tiles.Right - originX, cs);
            ly0 = Math.Max(tiles.Top - originY, 0);
            ly1 = Math.Min(tiles.Bottom - originY, cs);
        }

        /// <summary>
        /// Processes all tiles that have been marked as modified and clears the list of modified tiles.
        /// </summary>
        /// <remarks>Call this method after making changes to tiles to ensure that all modifications are
        /// handled and the internal list of modified tiles is reset. This method should be called before performing
        /// operations that require the tile state to be up to date.</remarks>
        public void UpdateModifiedTiles()
        {
            if (ModifiedTiles.Count > 0)
            {
                // Tiles changed, so lighting needs to be recomputed
                tileShadeMgr.MarkDirty();
            }
            foreach (var tile in ModifiedTiles)
            {
                // a changed tile can change the grass edges of itself and its 8 neighbours
                RefreshGrassVisuals(tile.X - 1, tile.Y - 1, tile.X + 1, tile.Y + 1);
                RefreshTreeVisuals(tile.X, tile.Y, tile.X, tile.Y);
            }
            ModifiedTiles.Clear();
        }

        /// <summary>
        /// Recomputes the grass texture of the dirt and grass tiles in a rectangle of global tile coordinates (inclusive).
        /// </summary>
        public void RefreshGrassVisuals(int minX, int minY, int maxX, int maxY)
        {
            minX = Math.Max(minX, 0);
            minY = Math.Max(minY, 0);
            maxX = Math.Min(maxX, Global.MapWidth - 1);
            maxY = Math.Min(maxY, Global.MapHeight - 1);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    GrassAutotile.Apply(this, GetTileAt(x, y));
                }
            }
        }

        /// <summary>
        /// Recomputes the textures of the trunks and leaves affected by changes in a rectangle of global tile coordinates (inclusive).
        /// </summary>
        public void RefreshTreeVisuals(int minX, int minY, int maxX, int maxY)
        {
            int radius = TreeAutotile.RefreshRadius;
            minX = Math.Max(minX - radius, 0);
            minY = Math.Max(minY - radius, 0);
            maxX = Math.Min(maxX + radius, Global.MapWidth - 1);
            maxY = Math.Min(maxY + radius, Global.MapHeight - 1);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    TreeAutotile.Apply(this, GetTileAt(x, y));
                }
            }
        }

        /// <summary>
        /// Recomputes the grass and tree textures of a chunk and of the border tiles of the chunks around it.
        /// </summary>
        /// <param name="chunkIndex">0-based chunk index</param>
        public void RefreshChunkVisuals(int chunkIndex)
        {
            int cx = chunkIndex % ChunksPerRow;
            int cy = chunkIndex / ChunksPerRow;
            int size = Global.ChunkSize;
            RefreshGrassVisuals(cx * size - 1, cy * size - 1, (cx + 1) * size, (cy + 1) * size);
            RefreshTreeVisuals(cx * size, cy * size, (cx + 1) * size - 1, (cy + 1) * size - 1);
        }
    }
}