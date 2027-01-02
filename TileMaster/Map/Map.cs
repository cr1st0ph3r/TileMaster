using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.Map
{
    public class Map
    {
        public TileInspector tileInspector;
        public GrassManager grass;
        public MossManager moss;
        public VineManager vines;
        public PlantManager plants;
        public GrowthManager growth;
        public WaterManager water;
        public SaplingManager saplings;
        public FallingBlockManager falling;
        public TileShadeManager tileShadeMgr;
        /// <summary>The wires, and what they connect.</summary>
        public readonly WiringManager wiring;
        public readonly DayNightCycle dayNight = new DayNightCycle();
        public readonly WeatherCycle weather;
        /// <summary>What happens to the whole world now, like a nightmare.</summary>
        public readonly WorldEventManager events;
        public MapManager mapManager;
        /// <summary>What is inside the chests.</summary>
        public readonly ContainerManager containers = new ContainerManager();
        /// <summary>The furnaces and the like, which work on their own.</summary>
        public readonly StationManager stations = new StationManager();
        /// <summary>The items lying on the ground or flying to the player.</summary>
        public readonly PickupManager pickups = new PickupManager();
        /// <summary>What the player has seen of the world.</summary>
        public readonly ExploredMap explored = new ExploredMap();

        // Light at the corners of the tiles on screen, for drawing
        private readonly CornerLight cornerLight = new CornerLight();
        private readonly CornerLight backgroundCornerLight = new CornerLight();

        // The chunk array used for chunk storage (0-indexed, row-major order)
        public Chunk[] Chunks { get; set; }

        /// <summary>
        /// The list of modified tiles
        /// </summary>
        public List<CollisionTile> ModifiedTiles { get; set; }

        /// <summary>
        /// Whether changes are added to <see cref="ModifiedTiles"/>. Not while a world is generated, which changes so many that
        /// looking for each in the list would take most of the time.
        /// </summary>
        public bool TracksChanges { get; set; } = true;

        // How many of the modified tiles are only because of growing plants
        private int _grownTiles;

        // What came down with felled trees, or was blown up, since the last UpdateModifiedTiles
        private readonly List<FallenItem> _fallen = new List<FallenItem>();

        private static readonly Point[] _sides = { new Point(0, -1), new Point(0, 1), new Point(-1, 0), new Point(1, 0) };

        /// <summary>
        /// The tile manager used for tile storage and management
        /// </summary>
        public TileManager TileMgr { get; set; }

        /// <summary>The size of the world, in tiles. Change it with <see cref="SetSize"/>.</summary>
        public int TilesWide { get; private set; }
        public int TilesHigh { get; private set; }

        /// <summary>The size of the world, in pixels.</summary>
        public int Width => TilesWide * Global.TileSize;
        public int Height => TilesHigh * Global.TileSize;

        /// <summary>The row the surface is around. The layers of the world start at some distance from it, see <see cref="GetLayer"/>.</summary>
        public int GroundLevel { get; set; } = Global.GroundLevel;

        /// <summary>Whether a world was loaded into it, with <see cref="MapManager.LoadMap"/>.</summary>
        public bool IsLoaded { get; set; }

        /// <summary>Where new players appear, and those that died.</summary>
        public Vector2 SpawnPoint => new Vector2(Width / 2, (GroundLevel - 20) * Global.TileSize);

        public Map()
        {
            SetSize(WorldSize.Small.Width, WorldSize.Small.Height);
            Chunks = null; // Will be initialized by MapManager
            weather = new WeatherCycle(dayNight);
            events = new WorldEventManager(dayNight);
            TileMgr = new TileManager();
            grass = new GrassManager(this);
            moss = new MossManager(this);
            vines = new VineManager(this);
            plants = new PlantManager(this);
            growth = new GrowthManager(this);
            water = new WaterManager(this);
            saplings = new SaplingManager(this);
            falling = new FallingBlockManager(this);
            wiring = new WiringManager(this);
            tileInspector = new TileInspector(this);
            mapManager = new MapManager(this);
            tileShadeMgr = new TileShadeManager(this);
            ModifiedTiles = new List<CollisionTile>();
        }

        /// <summary>Must be called before the chunks are created or loaded.</summary>
        public void SetSize(int widthInChunks, int heightInChunks)
        {
            TilesWide = widthInChunks * Global.ChunkSize;
            TilesHigh = heightInChunks * Global.ChunkSize;
        }

        /// <summary>The layer of the world a tile row belongs to.</summary>
        public Layer GetLayer(int gridY)
        {
            int heightDelta = gridY - GroundLevel;
            // The deep layers start further down in worlds that are deeper than a small one
            float smallDepth = WorldSize.Small.Height * Global.ChunkSize - GroundLevel;
            float depthScale = Math.Max(1f, (TilesHigh - GroundLevel) / smallDepth);

            if (heightDelta <= -50)
            {
                return Layer.Sky;
            }
            else if (heightDelta >= 300 * depthScale)
            {
                return Layer.Underworld;
            }
            else if (heightDelta >= 150 * depthScale)
            {
                return Layer.Underground;
            }
            else if (heightDelta >= 50)
            {
                return Layer.Caverns;
            }
            else
            {
                return Layer.Surface;
            }
        }

        /// <summary>
        /// Whether the sky can't be seen from a row, not even without a background wall. See <see cref="Global.OpenSkyDepth"/>
        /// </summary>
        public bool IsBelowSky(int gridY) => gridY >= GroundLevel + Global.OpenSkyDepth;

        /// <summary>
        /// Returns the number of chunks per row
        /// </summary>
        public int ChunksPerRow => TilesWide / Global.ChunkSize;

        /// <summary>
        /// Returns the number of chunks per column
        /// </summary>
        public int ChunksPerColumn => TilesHigh / Global.ChunkSize;

        /// <summary>
        /// Returns the total number of chunks
        /// </summary>
        public int TotalChunks => ChunksPerRow * ChunksPerColumn;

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
            if (globalId < 0 || globalId >= TilesWide * TilesHigh)
                return null;

            int x = globalId % TilesWide;
            int y = globalId / TilesWide;
            return GetTileAt(x, y);
        }

        /// <summary>
        /// Retrieves a background tile by its global ID using mathematical extrapolation.
        /// </summary>
        public BackgroundTile GetBackgroundTileByGlobalId(int globalId)
        {
            if (globalId < 0 || globalId >= TilesWide * TilesHigh)
                return null;

            int x = globalId % TilesWide;
            int y = globalId / TilesWide;
            return GetBackgroundTileAt(x, y);
        }

        /// <summary>
        /// Retrieves a tile by its global coordinates using mathematical extrapolation.
        /// </summary>
        public CollisionTile GetTileAt(int globalX, int globalY)
        {
            // out of bounds guard
            if (globalX < 0 || globalY < 0 || globalX >= TilesWide || globalY >= TilesHigh)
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
            if (globalX < 0 || globalY < 0 || globalX >= TilesWide || globalY >= TilesHigh)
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

        /// <summary>Whether the boss of a placed throne is not on it, set by <see cref="Manager.MobManager"/>. Null while there are no mobs.</summary>
        public Func<Tile, bool> IsThroneEmpty { get; set; }

        /// <summary>Whether the item placed at a tile is working, like a furnace that is making something, a campfire that burns or a throne with its boss.</summary>
        public bool IsPlacedItemActive(Tile tile) => tile.PlacedItem?.GivesWarmth == true
            ? !IsFireOut(tile)
            : tile.PlacedItem?.Boss != null ? IsThroneEmpty?.Invoke(tile) != true
            : tile.PlacedItem?.InteractionType == InteractionType.Processing && stations.IsWorking(tile.ContainerId);

        /// <summary>Whether water covers the bottom of a placed fire, where the wood is. Lava doesn't count.</summary>
        private bool IsFireOut(Tile tile)
        {
            for (int x = tile.X; x < tile.X + tile.PlacedItem.Width; x++)
            {
                if (GetTileAt(x, tile.Y + tile.PlacedItem.Height - 1) is { IsSubmerged: true, IsLava: false }) return true;
            }
            return false;
        }

        /// <summary>How far a campfire warms, in tiles from its center.</summary>
        public const int WarmthRange = 8;

        /// <summary>Whether a campfire that burns is within <see cref="WarmthRange"/> of a position in world pixels.</summary>
        public bool IsNearWarmth(Vector2 position) => IsNearItem(position, WarmthRange, tile => tile.PlacedItem.GivesWarmth && IsPlacedItemActive(tile));

        /// <summary>How near the player has to be to a dreamcatcher for it to keep enemies from appearing, in tiles from its center.</summary>
        public const int DreamcatcherRange = 20;

        /// <summary>Whether a dreamcatcher is within <see cref="DreamcatcherRange"/> of a position in world pixels.</summary>
        public bool IsNearDreamcatcher(Vector2 position) => IsNearItem(position, DreamcatcherRange, tile => tile.PlacedItem.StopsEnemies);

        /// <param name="range">In tiles, to the center of the item.</param>
        /// <param name="counts">Gets the tiles that have a placed item.</param>
        private bool IsNearItem(Vector2 position, int range, Func<Tile, bool> counts)
        {
            Vector2 center = position / Global.TileSize;
            // An item is kept in its top left tile, which is further away than its center
            int reach = range + 2;
            for (int y = (int)center.Y - reach; y <= (int)center.Y + reach; y++)
            {
                for (int x = (int)center.X - reach; x <= (int)center.X + reach; x++)
                {
                    var tile = GetTileAt(x, y);
                    if (tile?.PlacedItem is not Item item) continue;
                    if (Vector2.Distance(center, new Vector2(x + item.Width / 2f, y + item.Height / 2f)) <= range && counts(tile)) return true;
                }
            }
            return false;
        }

        #region Modify Tiles
        /// <summary>
        /// Places a block for the player. Unlike <see cref="SetTile(int, int, int)"/>, it never replaces another block,
        /// nor buries the player or a mob in a solid one.
        /// </summary>
        /// <returns>True if the block was placed.</returns>
        public bool PlaceTile(int chunkId, int globalId, int referenceTileId)
        {
            var targetTile = GetTileByGlobalId(globalId);
            if (targetTile == null) return false;
            if (TreeSpecies.FromSapling(referenceTileId) is TreeSpecies species) return PlantSeed(targetTile, species.GrowsOn, species.Sapling);
            if (PlantSpecies.FromSprout(referenceTileId) is PlantSpecies plant) return PlantSeed(targetTile, plant.GrowsOn, plant.Sprout);
            if (referenceTileId == (int)TileType.Cactus) return PlantCactus(targetTile);
            if (RopeHelper.IsRope(Global.ReferenceTiles[referenceTileId])) return HangRope(targetTile, referenceTileId);
            if (WiringManager.IsPlate(referenceTileId)) return PlacePlate(targetTile, referenceTileId);
            if (!IsOpenForBlock(targetTile) || IsSomeoneInTheWay(targetTile, referenceTileId)) return false;
            return SetTile(chunkId, globalId, referenceTileId);
        }

        /// <summary>
        /// Whether the player or a mob is all that keeps a block from being placed at a tile. They would get stuck in it.
        /// Blocks that aren't solid, like platforms, are in nobody's way.
        /// </summary>
        public bool IsSomeoneInTheWay(Tile tile, int referenceTileId) =>
            Global.ReferenceTiles[referenceTileId].IsSolid && IsOpenForBlock(tile) && !CheckTileForPlacedItem(tile) && falling.IsAreaInUse?.Invoke(tile.Rectangle) == true;

        /// <summary>
        /// Whether there is nothing that a block could be attached to at an open place: a wall behind it, or a block, slope,
        /// platform or trunk at one of its four sides. Blocks of the background also hold each other.
        /// </summary>
        /// <remarks>Only for what the player places. Blocks that lose what held them stay.</remarks>
        public bool IsInMidAir(Point place, bool onBackground)
        {
            var wall = GetBackgroundTileAt(place.X, place.Y);
            var front = GetTileAt(place.X, place.Y);
            if (wall == null || front == null || wall.TileId != (int)TileType.Air || CanHoldBlock(front)) return false;
            // Something else is there, which is a different problem
            if (!onBackground && (!IsOpenForBlock(front) || CheckTileForPlacedItem(front))) return false;

            foreach (var side in new[] { new Point(0, 1), new Point(-1, 0), new Point(1, 0), new Point(0, -1) })
            {
                var next = place + side;
                if (CanHoldBlock(GetTileAt(next.X, next.Y))) return false;
                if (onBackground && (GetBackgroundTileAt(next.X, next.Y)?.TileId ?? (int)TileType.Air) != (int)TileType.Air) return false;
            }
            return true;
        }

        private static bool CanHoldBlock(Tile tile) => tile != null && (tile.IsSolid || PlatformHelper.IsPlatform(tile) || TreeSpecies.IsTrunk(tile.TileId));

        /// <summary>
        /// Plants a sapling or a sprout on a full block where its species grows. Either the block or the open tile above it can be given.
        /// </summary>
        private bool PlantSeed(CollisionTile tile, Func<int, bool> growsOn, TileType planted)
        {
            if (growsOn(tile.TileId)) tile = GetTileAt(tile.X, tile.Y - 1);
            if (tile == null || !IsOpenForBlock(tile) || tile.Water > 0) return false;

            var ground = GetTileAt(tile.X, tile.Y + 1);
            if (ground == null || !growsOn(ground.TileId) || ground.IsSlope) return false;
            return SetTile(tile.ChunkId, tile.GlobalId, (int)planted);
        }

        /// <summary>Lays a pressure plate on the flat top of a block. Either the block or the open tile above it can be given.</summary>
        private bool PlacePlate(CollisionTile tile, int plateId)
        {
            if (tile.IsSolid) tile = GetTileAt(tile.X, tile.Y - 1);
            if (tile == null || !IsOpenForBlock(tile) || !CanHoldPlate(GetTileAt(tile.X, tile.Y + 1))) return false;
            return SetTile(tile.ChunkId, tile.GlobalId, plateId);
        }

        /// <summary>Whether a pressure plate can't be laid at an open tile because there is no flat block below.</summary>
        public bool IsPlateWithoutFloor(Tile tile) => IsOpenForBlock(tile) && !CheckTileForPlacedItem(tile) && !CanHoldPlate(GetTileAt(tile.X, tile.Y + 1));

        private static bool CanHoldPlate(Tile floor) => floor is { IsSolid: true, IsSlope: false };

        /// <summary>
        /// Sows grass on its bare soil, also on a slope, from where it spreads. Either the block or the open tile above it can be given.
        /// </summary>
        /// <returns>True if the soil turned to grass.</returns>
        public bool SowGrass(Tile tile, TileType sown)
        {
            if (tile != null && !tile.IsSolid) tile = GetTileAt(tile.X, tile.Y + 1);
            if (tile == null || !grass.CanSow(tile, sown)) return false;

            grass.SetGrass(tile, sown);
            return true;
        }

        /// <summary>
        /// Plants a segment of cactus on a full block of sand, which grows like a sapling. Either the sand or the open tile
        /// above it can be given.
        /// </summary>
        private bool PlantCactus(CollisionTile tile)
        {
            if (tile.TileId == (int)TileType.Sand) tile = GetTileAt(tile.X, tile.Y - 1);
            if (tile == null || !IsOpenForBlock(tile) || tile.Water > 0) return false;

            var ground = GetTileAt(tile.X, tile.Y + 1);
            if (ground == null || ground.TileId != (int)TileType.Sand || ground.IsSlope) return false;

            // Side by side they would join into a single cactus
            if (GetTileAt(tile.X - 1, tile.Y)?.TileId == (int)TileType.Cactus || GetTileAt(tile.X + 1, tile.Y)?.TileId == (int)TileType.Cactus) return false;

            if (!SetTile(tile.ChunkId, tile.GlobalId, (int)TileType.Cactus)) return false;
            saplings.Plant(tile);
            return true;
        }

        /// <summary>
        /// Hangs a piece of rope under a ceiling, a platform or a trunk. Either the open tile or what holds it can be given.
        /// Given a rope, it gets longer at its lower end, however far down that is.
        /// </summary>
        private bool HangRope(Tile tile, int ropeId)
        {
            if (CanHoldRope(tile)) tile = GetTileAt(tile.X, tile.Y + 1);
            while (RopeHelper.IsRope(tile)) tile = GetTileAt(tile.X, tile.Y + 1);

            if (tile == null || !IsOpenForBlock(tile) || !CanHoldRope(GetTileAt(tile.X, tile.Y - 1))) return false;
            return SetTile(tile.ChunkId, tile.GlobalId, ropeId);
        }

        private static bool CanHoldRope(Tile tile) => RopeHelper.IsRope(tile) || CanStandAttachedItem(tile);

        /// <summary>Whether a rope can't be hung at an open tile because nothing above would hold it.</summary>
        public bool IsRopeWithoutHold(Tile tile) => IsOpenForBlock(tile) && !CheckTileForPlacedItem(tile) && !CanHoldRope(GetTileAt(tile.X, tile.Y - 1));

        /// <summary>
        /// Brings down the rope under a tile that no longer holds it. All of it is returned in one stack by the next
        /// <see cref="UpdateModifiedTiles"/>, at its upper end, where the player usually is.
        /// </summary>
        private void DropRopeUnder(Tile holder)
        {
            if (CanHoldRope(holder)) return;

            var rope = new List<Tile>();
            for (var tile = GetTileAt(holder.X, holder.Y + 1); RopeHelper.IsRope(tile); tile = GetTileAt(tile.X, tile.Y + 1)) rope.Add(tile);
            if (rope.Count == 0) return;

            foreach (var drops in rope.SelectMany(tile => RollDrops(tile.TileId)).GroupBy(drop => drop.Item).ToList())
            {
                _fallen.Add(new FallenItem(drops.Key, drops.Sum(drop => drop.Quantity), new Point(rope[0].X, rope[0].Y)));
            }
            // From the bottom up, or each piece would bring down the next one again
            for (int i = rope.Count - 1; i >= 0; i--) SetTileAsAir(rope[i]);
        }

        /// <summary>Whether a block can be placed at a tile. Tall grass, vines, decorations and water don't get in the way.</summary>
        private static bool IsOpenForBlock(Tile tile) =>
            tile.TileId == (int)TileType.Air || GrassManager.IsTallGrass(tile.TileId) || DecorationKind.IsDecoration(tile.TileId) || VineManager.IsVine(tile) || tile.TileId == (int)TileType.Water;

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
        /// <returns>True if the item was placed.</returns>
        public bool PlaceItem(int chunkId, int globalId, Item item)
        {
            var targetTile = GetTileByGlobalId(globalId);
            if (targetTile == null) return false;

            int startX = item.StandsOnFloor ? targetTile.X - item.Width / 2 : targetTile.X;
            int startY = item.IsDoor || item.StandsOnFloor ? FindTopOnFloor(targetTile, item) : targetTile.Y;

            // 1. Validation Logic for the entire NxM area
            for (int ix = 0; ix < item.Width; ix++)
            {
                for (int iy = 0; iy < item.Height; iy++)
                {
                    var currentTile = GetTileAt(startX + ix, startY + iy);
                    if (currentTile == null)
                    {
                        Notify("Item placement out of bounds.", Color.Red);
                        return false;
                    }

                    // Check if already occupied by a solid block or another item
                    if ((currentTile.IsSolid && currentTile.TileId != (int)TileType.Air) || PlatformHelper.IsPlatform(currentTile) || PlantSpecies.IsPlant(currentTile.TileId) || WiringManager.IsPlate(currentTile.TileId) || currentTile.TileId == (int)TileType.Cobweb || RopeHelper.IsRope(currentTile) || currentTile.PlacedItem != null
                        || (currentTile.MultiTileOffset != Point.Zero && !DecorationKind.IsDecoration(currentTile.TileId))
                        || (item.AttachesToBlocks && !IsOpenForAttachedItem(currentTile)) || (item.IsDoor && !IsOpenForBlock(currentTile)))
                    {
                        Notify("Area is already occupied.", Color.Red);
                        return false;
                    }
                }
            }

            // 2. Check for support (Background or other criteria)
            // For multi-tile objects, we check if at least one tile has support? 
            // Or if the bottom row has support? Usually, multi-tile objects need floor support.
            bool hasSupport = false;

            for (int ix = 0; ix < item.Width; ix++)
            {
                // Only its middle touches the floor
                if (item.StandsOnFloor && ix != item.Width / 2) continue;

                if (item.AttachesToBlocks)
                {
                    // Any side of a full block or trunk will do
                    hasSupport = HasBlockToHangFrom(startX, startY, item);
                    if (hasSupport) break;
                }
                else
                {
                    // Check floor support for the bottom row of the object
                    var tileBelow = GetTileAt(startX + ix, startY + item.Height);
                    if (tileBelow != null && (tileBelow.IsSolid || PlatformHelper.IsPlatform(tileBelow)))
                    {
                        hasSupport = true;
                        break;
                    }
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
                Notify(item.AttachesToBlocks
                    ? "Item needs a full block, tree trunk or background wall next to it."
                    : "Item needs support (background wall or solid ground).", Color.Red);
                return false;
            }

            // 3. Placement
            Guid? containerId = null;
            if (item.IsContainer)
            {
                var container = containers.CreateContainer();
                containerId = container.Id;
            }
            else if (item.InteractionType == InteractionType.Processing)
            {
                containerId = stations.Create(item.Name).Id;
            }

            // Someone in the doorway would get stuck in a closed door
            bool isClosedDoor = item.IsDoor && !IsInUse(startX, startY, item);

            for (int ix = 0; ix < item.Width; ix++)
            {
                for (int iy = 0; iy < item.Height; iy++)
                {
                    var currentTile = GetTileAt(startX + ix, startY + iy);
                    DecorationKind.Remove(this, currentTile);
                    // Tall grass would grow through the door, and open its tile when it dies
                    if (item.IsDoor) SetTileAsAir(currentTile);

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
                    currentTile.IsLeverPulled = false;
                    currentTile.IsOccupied = isClosedDoor; // Item-only tile is not a block, unless it is a closed door
                    currentTile.IsSolid = false;    // Items don't block movement normally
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
            return true;
        }

        #region Doors
        // The tiles of a closed door are occupied, which stops everything that moves, but not solid: light and water pass

        /// <summary>The row for the top of a door, or another item that stands on the floor, placed at a tile, so that it stands on the floor right below, wherever along its height the tile is.</summary>
        private int FindTopOnFloor(Tile tile, Item item)
        {
            for (int y = tile.Y; y < tile.Y + item.Height; y++)
            {
                var below = GetTileAt(tile.X, y + 1);
                if (below != null && (below.IsSolid || PlatformHelper.IsPlatform(below))) return y - item.Height + 1;
            }
            return tile.Y;
        }

        /// <summary>The top left tile of the door that a tile is part of, or null. It is occupied while the door is closed.</summary>
        public Tile FindDoor(Tile tile)
        {
            if (tile != null && tile.MultiTileOffset != Point.Zero)
            {
                tile = GetTileAt(tile.X + tile.MultiTileOffset.X, tile.Y + tile.MultiTileOffset.Y);
            }
            return tile?.PlacedItem?.IsDoor == true ? tile : null;
        }

        /// <summary>Whether a tile is part of a closed door that passes for a wall. See <see cref="Item.IsSecret"/>.</summary>
        public bool IsClosedSecretDoor(Tile tile) => tile is { IsOccupied: true, IsSolid: false } && FindDoor(tile)?.PlacedItem.IsSecret == true;

        /// <summary>Whether the player or a mob is where an item is, or would be.</summary>
        private bool IsInUse(int x, int y, Item item) => falling.IsAreaInUse?.Invoke(
            new Rectangle(x * Global.TileSize, y * Global.TileSize, item.Width * Global.TileSize, item.Height * Global.TileSize)) == true;

        /// <summary>Opens a closed door, or closes an open one.</summary>
        /// <returns>False if it can't close because someone is in the way, or if a part of it isn't loaded, which would stay as it is.</returns>
        public bool ToggleDoor(Tile tile)
        {
            var door = FindDoor(tile);
            if (door == null || (!door.IsOccupied && IsInUse(door.X, door.Y, door.PlacedItem))) return false;
            if (GetTileAt(door.X + door.PlacedItem.Width - 1, door.Y + door.PlacedItem.Height - 1) == null) return false;

            SetDoorClosed(door.X, door.Y, door.PlacedItem, !door.IsOccupied);
            return true;
        }

        /// <summary>Adds a blow to a door, on top of those it already has from mobs and tools. Once it breaks, nothing is left of it.</summary>
        /// <returns>Whether it broke.</returns>
        public bool DamageDoor(Tile tile, int damage)
        {
            var door = FindDoor(tile);
            if (door == null) return false;

            door.MiningProgress += damage;
            if (door.MiningProgress < door.PlacedItem.Hardness) return false;

            var item = ClearPlacedItem(door);
            SetDoorClosed(door.X, door.Y, item, false);
            return true;
        }

        private void SetDoorClosed(int left, int top, Item item, bool isClosed)
        {
            for (int x = left; x < left + item.Width; x++)
            {
                for (int y = top; y < top + item.Height; y++)
                {
                    var part = GetTileAt(x, y);
                    if (part == null) continue;
                    part.IsOccupied = isClosed;
                    var chunk = GetChunk(part.ChunkId);
                    if (chunk != null)
                    {
                        chunk.HasBeenModified = true;
                        chunk.NeedUpdate = true;
                    }
                    AddTileToModificationTracker(part);
                }
            }
        }
        #endregion

        /// <summary>Whether a tile is empty enough for items like torches. Tall grass, vines and decorations don't get in the way.</summary>
        private static bool IsOpenForAttachedItem(CollisionTile tile)
        {
            if (tile.Water > 0) return false;
            return tile.TileId == (int)TileType.Air || GrassManager.IsTallGrass(tile.TileId) || DecorationKind.IsDecoration(tile.TileId) || VineManager.IsVine(tile);
        }

        /// <summary>Whether items like torches can hang from a tile: full blocks (not slopes) and tree trunks.</summary>
        private static bool CanHoldAttachedItem(Tile tile)
        {
            return tile != null && !tile.IsSlope && (tile.IsSolid || TreeSpecies.IsTrunk(tile.TileId));
        }

        /// <summary>Whether items like torches can stand on a tile. Platforms hold them too, but only from below.</summary>
        private static bool CanStandAttachedItem(Tile tile) => CanHoldAttachedItem(tile) || PlatformHelper.IsPlatform(tile);

        /// <summary>Whether any side of an item placed at a tile touches something it can hang from.</summary>
        private bool HasBlockToHangFrom(int startX, int startY, Item item)
        {
            for (int x = startX; x < startX + item.Width; x++)
            {
                for (int y = startY; y < startY + item.Height; y++)
                {
                    if (CanStandAttachedItem(GetTileAt(x, y + 1)) || CanHoldAttachedItem(GetTileAt(x, y - 1))
                        || CanHoldAttachedItem(GetTileAt(x - 1, y)) || CanHoldAttachedItem(GetTileAt(x + 1, y)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// How the item at a tile is drawn, depending on what holds it. The floor goes first, then the blocks at its sides.
        /// </summary>
        public AttachedPose GetAttachedPose(Tile tile)
        {
            var item = tile.PlacedItem;
            for (int x = tile.X; x < tile.X + item.Width; x++)
            {
                if (CanStandAttachedItem(GetTileAt(x, tile.Y + item.Height))) return AttachedPose.Upright;
            }
            for (int y = tile.Y; y < tile.Y + item.Height; y++)
            {
                if (CanHoldAttachedItem(GetTileAt(tile.X - 1, y))) return AttachedPose.OnLeftBlock;
                if (CanHoldAttachedItem(GetTileAt(tile.X + item.Width, y))) return AttachedPose.OnRightBlock;
            }
            return AttachedPose.Upright;
        }

        /// <summary>How far to move the item at a tile, in pixels, so it touches the trunk at its side: they are thinner than a tile.</summary>
        public int GetAttachedOffset(Tile tile, AttachedPose pose)
        {
            if (pose == AttachedPose.Upright) return 0;

            bool onLeft = pose == AttachedPose.OnLeftBlock;
            var holder = GetTileAt(onLeft ? tile.X - 1 : tile.X + tile.PlacedItem.Width, tile.Y);
            if (!TreeSpecies.IsTrunk(holder?.TileId)) return 0;
            return onLeft ? -TreeAutotile.TrunkMargin : TreeAutotile.TrunkMargin;
        }

        /// <summary>
        /// Removes the item at a tile if it hangs from blocks and none of them is left.
        /// </summary>
        /// <returns>The removed item, or null if there was none or it stays.</returns>
        private Item TakeUnsupportedItem(Tile tile)
        {
            if (tile == null) return null;
            if (tile.MultiTileOffset != Point.Zero)
            {
                tile = GetTileAt(tile.X + tile.MultiTileOffset.X, tile.Y + tile.MultiTileOffset.Y);
            }
            var item = tile?.PlacedItem;
            if (item == null || !item.AttachesToBlocks || HasBlockToHangFrom(tile.X, tile.Y, item)) return null;

            for (int x = tile.X - 1; x <= tile.X + item.Width; x++)
            {
                for (int y = tile.Y - 1; y <= tile.Y + item.Height; y++)
                {
                    bool insideX = x >= tile.X && x < tile.X + item.Width;
                    bool insideY = y >= tile.Y && y < tile.Y + item.Height;

                    // The block holding it may be in a chunk that isn't loaded, so leave it alone
                    bool insideMap = x >= 0 && y >= 0 && x < TilesWide && y < TilesHigh;
                    if ((insideX || insideY) && insideMap && GetTileAt(x, y) == null) return null;

                    if (insideX && insideY && item.PlaceableOnBackground)
                    {
                        var wall = GetBackgroundTileAt(x, y);
                        if (wall != null && wall.TileId != (int)TileType.Air) return null;
                    }
                }
            }
            return ClearPlacedItem(tile);
        }

        /// <summary>Makes a placed item disappear, whatever it is made of.</summary>
        /// <param name="x">Of its top left tile, like <paramref name="y"/>.</param>
        /// <returns>False while a part of it is not loaded. Then nothing changes.</returns>
        public bool RemovePlacedItem(int x, int y)
        {
            var tile = GetTileAt(x, y);
            if (tile == null) return false;
            if (tile.PlacedItem == null) return true; // already gone

            for (int column = 0; column < tile.PlacedItem.Width; column++)
            {
                for (int row = 0; row < tile.PlacedItem.Height; row++)
                {
                    if (GetTileAt(x + column, y + row) == null) return false;
                }
            }
            ClearPlacedItem(tile);
            return true;
        }

        /// <summary>Takes away the item at a tile, whatever holds it.</summary>
        /// <param name="tile">The top left tile of the item.</param>
        private Item ClearPlacedItem(Tile tile)
        {
            var item = tile.PlacedItem;
            for (int x = tile.X; x < tile.X + item.Width; x++)
            {
                for (int y = tile.Y; y < tile.Y + item.Height; y++)
                {
                    var part = GetTileAt(x, y);
                    if (part == null) continue; // in a chunk that is not loaded
                    part.PlacedItem = null;
                    part.MultiTileOffset = Point.Zero;
                    part.MiningProgress = 0;
                    var chunk = GetChunk(part.ChunkId);
                    if (chunk != null)
                    {
                        chunk.HasBeenModified = true;
                        chunk.NeedUpdate = true;
                    }
                }
            }
            return item;
        }

        /// <summary>
        /// Raised by every blow the player gives to a block, whether it breaks or not, also in the background. Has what the
        /// block was before (see <see cref="TileType"/>) and where, in tiles. Placed items, like chests, don't raise it.
        /// </summary>
        public event Action<int, Point> BlockHit;

        /// <summary>
        /// Raised when the player breaks a block, after the <see cref="BlockHit"/> of the last blow, also in the background.
        /// Has the same as that one. Neither placed items nor what a bomb destroys raise it.
        /// </summary>
        public event Action<int, Point> BlockBroken;

        /// <summary>
        /// Lets the grass and the moss grow, see <see cref="GrowthManager"/>.
        /// Texture and lighting updates follow through the modified-tile tracker.
        /// </summary>
        /// <param name="seconds">The time since the last call.</param>
        /// <param name="onlyChunk">The 1-based id of the only chunk to do it in, or null for all.</param>
        public void UpdatePlants(double seconds, int? onlyChunk = null)
        {
            if (Chunks == null) return;
            int modified = ModifiedTiles.Count;
            growth.Update(seconds, onlyChunk);
            _grownTiles += ModifiedTiles.Count - modified;
        }

        /// <summary>Raised when there is something to tell the player: the text, its color and for how many seconds to show it.</summary>
        public event Action<string, Color, float> Notified;

        /// <summary>Tells the player something, see <see cref="Notified"/>.</summary>
        internal void Notify(string message, Color color, float seconds = 5f) => Notified?.Invoke(message, color, seconds);

        /// <summary>
        /// How much tool power it takes, over one or more blows, to break a block or the item placed there. Always read
        /// from the definitions, so it doesn't matter how the tile was made: generated, loaded or placed.
        /// </summary>
        /// <param name="tile">The top left tile, if it is an item.</param>
        internal static int GetHardness(Tile tile) => tile.PlacedItem?.Hardness ?? Global.ReferenceTiles[tile.TileId].Hardness;

        private static int GetRequiredToolPower(Tile tile) => tile.PlacedItem?.RequiredToolPower ?? Global.ReferenceTiles[tile.TileId].RequiredToolPower;

        /// <summary>The top left tile of the item that a tile is part of, or else the tile itself. Null if that part is not loaded.</summary>
        public CollisionTile GetMasterTile(CollisionTile tile) =>
            tile.MultiTileOffset == Point.Zero ? tile : GetTileAt(tile.X + tile.MultiTileOffset.X, tile.Y + tile.MultiTileOffset.Y);

        /// <summary>
        /// Breaks the blocks and placed items that an explosion gets to, see <see cref="Blast"/>. What they give is returned
        /// by the next <see cref="UpdateModifiedTiles"/>. Chests with something inside and ores that need a better pickaxe
        /// withstand it, and so does the background.
        /// </summary>
        /// <param name="center">In world pixels.</param>
        public void Explode(Vector2 center, Explosive explosive)
        {
            foreach (var position in Blast.FindReached(this, center, explosive.Power))
            {
                var tile = GetTileAt(position.X, position.Y);
                var master = GetMasterTile(tile);
                // It can also be gone with another one, like the rest of a tree
                if (master == null || (master.PlacedItem == null && master.TileId == (int)TileType.Air)) continue;
                if (master.PlacedItem?.IsUnbreakable == true) continue;
                if (master.PlacedItem != null && containers.HasItems(master.ContainerId)) continue;
                if (GetRequiredToolPower(master) > explosive.MiningPower) continue;

                // They give what is under the grass or the moss
                if (GrassManager.IsGrass(tile.TileId)) grass.RemoveGrass(tile);
                else if (MossManager.IsMoss(tile.TileId)) SetTileKeepingSlope(tile, (int)TileType.Stone);

                var dropped = new List<Item>();
                var spilled = new List<InventoryItem>();
                RemoveBlock(tile, master, dropped, spilled);
                foreach (var drop in dropped.GroupBy(item => item)) _fallen.Add(new FallenItem(drop.Key, drop.Count(), position));
                foreach (var stack in spilled) _fallen.Add(new FallenItem(stack.Item, stack.Quantity, position, stack.Enchantment));
            }
        }

        /// <summary>How far the bombs that create something get, in tiles. Only reached in narrow tunnels.</summary>
        private const int MaxFillDistance = 12;

        /// <summary>
        /// Fills the free space around a place with the block or the water of an explosive, the closest tiles first. It goes
        /// around walls, never through them. Placed items stay, and blocks are not put where someone stands. The blocks that
        /// don't fit are returned as items by the next <see cref="UpdateModifiedTiles"/>; water that doesn't is lost.
        /// </summary>
        /// <param name="center">In world pixels.</param>
        public void Fill(Vector2 center, Explosive explosive)
        {
            int tileId = (int)explosive.Creates.Value;
            bool isWater = tileId == (int)TileType.Water;
            int left = explosive.Amount * (isWater ? WaterManager.Full : 1);

            var start = new Point((int)MathF.Floor(center.X / Global.TileSize), (int)MathF.Floor(center.Y / Global.TileSize));
            var seen = new HashSet<Point> { start };
            var next = new PriorityQueue<Point, float>();
            next.Enqueue(start, 0f);
            while (left > 0 && next.TryDequeue(out var position, out _))
            {
                var tile = GetTileAt(position.X, position.Y);
                if (tile == null) continue;

                // Found before it is filled, which closes the way. The bomb can be in the open half of a slope
                if (!tile.IsOccupied || position == start)
                {
                    foreach (var side in _sides)
                    {
                        var other = position + side;
                        float distance = Vector2.Distance(center, (other.ToVector2() + new Vector2(0.5f)) * Global.TileSize);
                        if (distance <= MaxFillDistance * Global.TileSize && seen.Add(other)) next.Enqueue(other, distance);
                    }
                }

                if (isWater)
                {
                    if (!WaterManager.CanHoldWater(tile) || (tile.Water > 0 && tile.IsLava)) continue;
                    int amount = Math.Min(left, WaterManager.Full - tile.Water);
                    water.SetWater(tile, tile.Water + amount);
                    left -= amount;
                }
                else if (IsOpenForBlock(tile) && !CheckTileForPlacedItem(tile) && falling.IsAreaInUse?.Invoke(tile.Rectangle) != true)
                {
                    SetTile(tile, tileId);
                    left--;
                }
            }

            if (!isWater && left > 0) _fallen.Add(new FallenItem(Global.ReferenceItems.First(item => item.IsTile && item.TileId == tileId), left, start));
        }

        /// <summary>
        /// Performs an action on a tile at a given global ID and action
        /// </summary>
        /// <returns>
        /// The items of the tile itself, repeated if it gives several. If a tree comes down with it, the items of the
        /// rest of the tree are returned by the next <see cref="UpdateModifiedTiles"/>.
        /// </returns>
        /// <param name="spilled">Receives what was inside a removed station, like a furnace.</param>
        /// <param name="keepsLeaves">Whether a tree that comes down also gives its leaves, as if they were cut with shears.</param>
        public List<Item> PerformActionOnTile(int chunkId, int globalId, ToolAction action, Item tool = null, List<InventoryItem> spilled = null, bool keepsLeaves = false)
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

                if (masterTile?.PlacedItem?.IsUnbreakable == true)
                {
                    Notify($"Nothing can break the {masterTile.PlacedItem.Name.ToLower()}.", Color.Yellow, 1.7f);
                    return droppedItems;
                }

                // Mining a chest would destroy what is inside
                if (masterTile?.PlacedItem != null && containers.HasItems(masterTile.ContainerId))
                {
                    Notify($"Empty the {masterTile.PlacedItem.Name.ToLower()} first!", Color.Yellow, 1.7f);
                    return droppedItems;
                }

                if (masterTile != null && masterTile.PlacedItem == null && masterTile.TileId != (int)TileType.Air)
                {
                    BlockHit?.Invoke(masterTile.TileId, new Point(masterTile.X, masterTile.Y));
                }

                // Special Case: grass transforms to the dirt or mud under it on first action
                if (masterTile != null && GrassManager.IsGrass(masterTile.TileId))
                {
                    grass.RemoveGrass(masterTile); // keeps slopes
                    return droppedItems;
                }

                // Moss is scraped off the same way
                if (masterTile != null && MossManager.IsMoss(masterTile.TileId))
                {
                    SetTileKeepingSlope(masterTile, (int)TileType.Stone);
                    return droppedItems;
                }

                // Apply damage if tile is not air or is a placed item
                if (masterTile != null && (masterTile.TileId != (int)TileType.Air || masterTile.PlacedItem != null))
                {
                    int damage = tool?.ToolPower ?? 100;
                    int required = GetRequiredToolPower(masterTile);
                    if (damage < required)
                    {
                        Notify($"You need at least the {ReferenceTile.FindTool(required)?.Name.ToLower()} to mine this!", Color.Yellow, 1.7f);
                        return droppedItems;
                    }

                    int hardness = GetHardness(masterTile);
                    masterTile.MiningProgress += damage;

                    if (masterTile.MiningProgress < hardness)
                    {
                        Notify($"{masterTile.PlacedItem?.Name ?? masterTile.Name}: {masterTile.MiningProgress}/{hardness}", Color.White, 0.8f);
                        return droppedItems;
                    }
                    masterTile.MiningProgress = 0;
                }

                int? brokenId = masterTile != null && masterTile.PlacedItem == null && masterTile.TileId != (int)TileType.Air ? masterTile.TileId : null;
                RemoveBlock(targetTile, masterTile, droppedItems, spilled, keepsLeaves);
                if (brokenId != null) BlockBroken?.Invoke(brokenId.Value, new Point(masterTile.X, masterTile.Y));
            }
            else if (action == ToolAction.CutLeaves)
            {
                CutLeaves(targetTile, tool, droppedItems);
            }
            else if (action == ToolAction.TransformBlock)
            {
                // Its next shape could fill the part where they are
                if (targetTile.IsSlope && falling.IsAreaInUse?.Invoke(targetTile.Rectangle) == true) Notify("Someone is in the way.", Color.Yellow, 1.7f);
                else HammerTile(targetTile);
            }

            return droppedItems;
        }

        /// <summary>Cuts a tile of leaves, which gives them, and what it gives to other tools too. Nothing happens to anything else.</summary>
        private void CutLeaves(CollisionTile tile, Item tool, List<Item> droppedItems)
        {
            if (!TreeSpecies.IsFoliage(tile.TileId)) return;

            BlockHit?.Invoke(tile.TileId, new Point(tile.X, tile.Y));
            tile.MiningProgress += tool?.ToolPower ?? 100;
            if (tile.MiningProgress < GetHardness(tile)) return;

            int brokenId = tile.TileId;
            RemoveBlock(tile, tile, droppedItems, null);
            BlockBroken?.Invoke(brokenId, new Point(tile.X, tile.Y));
            droppedItems.Add(Global.ReferenceItems[(int)Items.Leaves]);
        }

        /// <summary>Takes away a block, or the whole item placed there, with what it held up.</summary>
        /// <param name="masterTile">The top left tile of the item, or the tile itself.</param>
        /// <param name="droppedItems">Receives what it gives, repeated if it gives several.</param>
        /// <param name="spilled">Receives what was inside a station, like a furnace.</param>
        /// <param name="keepsLeaves">Whether a tree that comes down also gives its leaves.</param>
        private void RemoveBlock(CollisionTile targetTile, CollisionTile masterTile, List<Item> droppedItems, List<InventoryItem> spilled, bool keepsLeaves = false)
        {
            int minedId = targetTile.TileId;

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
                                    containers.RemoveContainer(part.ContainerId.Value);
                                    var station = stations.Remove(part.ContainerId);
                                    if (station != null) spilled?.AddRange(station.GetContents());
                                }
                                part.PlacedItem = null;
                                part.ContainerId = null;
                                part.MultiTileOffset = Point.Zero;
                                part.MiningProgress = 0;
                                // Every tile of a closed door blocks the way
                                SetTileAsAir(item.IsDoor ? part : targetTile);
                                // It can be in another chunk than the target
                                if (GetChunk(part.ChunkId) is Chunk partChunk) partChunk.HasBeenModified = true;
                            }
                        }
                    }
                    DropUnsupported(targetTile, minedId);
                    return;
                }
            }

            // Standard block removal
            if (targetTile.TileId != (int)TileType.Air)
            {
                foreach (var (item, quantity) in RollDrops(targetTile.TileId))
                {
                    droppedItems.AddRange(Enumerable.Repeat(item, quantity));
                }
                targetTile.MiningProgress = 0;
                SetTileAsAir(targetTile);
                DropUnsupported(targetTile, minedId, keepsLeaves);
            }
        }

        /// <summary>Picks at random what a block gives when it is removed.</summary>
        private static IEnumerable<(Item Item, int Quantity)> RollDrops(int tileId)
        {
            var reference = Global.ReferenceTiles[tileId];
            var item = reference.DropItem != null
                ? Global.ReferenceItems.FirstOrDefault(i => i.Name == reference.DropItem)
                : Global.ReferenceItems.FirstOrDefault(i => i.IsTile && i.TileId == tileId);
            int quantity = Random.Shared.Next(reference.DropMin, reference.DropMax + 1);
            if (item != null && quantity > 0) yield return (item, quantity);

            if (reference.BonusDropItem != null && Random.Shared.NextDouble() < reference.BonusDropChance)
            {
                var bonus = Global.ReferenceItems.FirstOrDefault(i => i.Name == reference.BonusDropItem);
                if (bonus != null) yield return (bonus, Random.Shared.Next(reference.BonusDropMin, reference.BonusDropMax + 1));
            }
        }

        /// <summary>Removes the stalagmite above a block and the stalactite below it, if it no longer holds them. They give nothing.</summary>
        private void RemoveLooseSpikes(Tile root)
        {
            foreach (int rootSide in new[] { -1, 1 })
            {
                var spike = GetTileAt(root.X, root.Y - rootSide);
                if (SpikeAutotile.GetRootSide(spike?.TileId) == rootSide && !SpikeAutotile.CanHold(root, rootSide)) SetTileAsAir(spike);
            }
        }

        /// <summary>Brings down the tree, sapling, plant, pressure plate, decoration, stalactite or stalagmite that stood on, or was held by, a block that was mined.</summary>
        /// <param name="minedId">What the tile was before.</param>
        /// <param name="keepsLeaves">Whether the leaves of the tree drop too, those that shears cut.</param>
        private void DropUnsupported(CollisionTile mined, int minedId, bool keepsLeaves = false)
        {
            bool wasPlant = TreeFelling.IsStem(minedId);
            if (!wasPlant && !Global.ReferenceTiles[minedId].IsSolid) return;

            RemoveLooseSpikes(mined);
            var unsupported = TreeFelling.FindFalling(this, new Point(mined.X, mined.Y), minedId);
            var above = GetTileAt(mined.X, mined.Y - 1);
            DecorationKind.Remove(this, above);
            if (TreeSpecies.IsSapling(above?.TileId) || PlantSpecies.IsPlant(above?.TileId) || WiringManager.IsPlate(above?.TileId)) unsupported.Add(above);

            foreach (var tile in unsupported)
            {
                foreach (var (item, quantity) in RollDrops(tile.TileId)) _fallen.Add(new FallenItem(item, quantity, new Point(tile.X, tile.Y)));
                if (keepsLeaves && TreeSpecies.IsFoliage(tile.TileId)) _fallen.Add(new FallenItem(Global.ReferenceItems[(int)Items.Leaves], 1, new Point(tile.X, tile.Y)));
                SetTileAsAir(tile);
            }
        }

        /// <summary>Removes a trap that is gone after it was used, with what stood on it. It gives nothing.</summary>
        internal void UseUpTrap(CollisionTile trap)
        {
            int trapId = trap.TileId;
            SetTileAsAir(trap);
            DropUnsupported(trap, trapId);
            tileShadeMgr.MarkDirty();
        }

        /// <summary>
        /// Moves a block that falls into the tile below it, which must have room. The water or lava there ends up above it,
        /// and a torch or sapling in the way drops, like the tree that stood on the block. They are returned by the next
        /// <see cref="UpdateModifiedTiles"/>.
        /// </summary>
        internal void DropBlock(CollisionTile tile, CollisionTile below)
        {
            var position = new Point(below.X, below.Y);
            if (below.PlacedItem != null) _fallen.Add(new FallenItem(ClearPlacedItem(below), 1, position));
            foreach (var (item, quantity) in RollDrops(below.TileId)) _fallen.Add(new FallenItem(item, quantity, position));

            int blockId = tile.TileId;
            int liquid = below.Water;
            bool lava = below.IsLava;
            SetTile(below, blockId);
            SetTileAsAir(tile);
            if (liquid > 0) water.SetWater(tile, tile.Water + liquid, lava);
            DropUnsupported(tile, blockId);
        }

        /// <summary>
        /// Turns a block into a slope, if there is a texture for it: the name of its <see cref="TileType"/> followed by "Slope".
        /// </summary>
        /// <param name="slopeRotation">0 rises to the right (/), 1 rises to the left (\), 2 and 3 are upside down.</param>
        /// <returns>False if the tile has no slope texture, in which case it is not changed.</returns>
        public static bool SetSlope(Tile tile, int slopeRotation)
        {
            // Moss is a coat over the slope of the stone, see MossAutotile
            string textureName = (MossManager.IsMoss(tile.TileId) ? TileType.Stone : (TileType)tile.TileId) + "Slope";
            if (!Global.AtlasMap.TryGetValue(textureName, out var data)) return false;

            tile.TextureName = textureName;
            tile.SourceRectangle = data.GetSlope(slopeRotation);
            tile.TextureId = data.TextureId;
            tile.IsSlope = true;
            tile.SlopeRotation = slopeRotation;
            tile.Rotation = slopeRotation * (MathF.PI / 2f);
            return true;
        }

        /// <summary>
        /// Turns a full block into a slope, a slope into the next one, and the last slope back into a full block.
        /// Blocks without a slope texture don't change. Tall grass and decorations over the block are removed, or they would float, and a plant or a pressure plate drops what it gives.
        /// So are the stalactite or stalagmite on a side that is no longer flat.
        /// </summary>
        public void HammerTile(Tile targetTile)
        {
            if (targetTile.IsSlope && targetTile.SlopeRotation == 3)
            {
                var referenceTile = Global.ReferenceTiles[targetTile.TileId];
                targetTile.IsSlope = false;
                targetTile.SlopeRotation = 0;
                targetTile.Rotation = 0f;
                targetTile.TextureName = referenceTile.TextureName;
                targetTile.TextureId = referenceTile.TextureId;
                targetTile.SourceRectangle = GetSourceRectangle(referenceTile.TextureName, targetTile.X, targetTile.Y);
            }
            else if (!SetSlope(targetTile, targetTile.IsSlope ? targetTile.SlopeRotation + 1 : 0))
            {
                return;
            }

            var above = GetTileAt(targetTile.X, targetTile.Y - 1);
            DecorationKind.Remove(this, above);
            if (above != null && GrassManager.IsTallGrass(above.TileId)) SetTileAsAir(above);
            if (PlantSpecies.IsPlant(above?.TileId) || WiringManager.IsPlate(above?.TileId))
            {
                foreach (var (item, quantity) in RollDrops(above.TileId)) _fallen.Add(new FallenItem(item, quantity, new Point(above.X, above.Y)));
                SetTileAsAir(above);
            }
            RemoveLooseSpikes(targetTile);

            var chunk = GetChunk(targetTile.ChunkId);
            if (chunk != null)
            {
                // Otherwise the slope is lost when the chunk is unloaded
                chunk.HasBeenModified = true;
                chunk.NeedUpdate = true;
            }
            AddTileToModificationTracker(targetTile);
        }
        /// <summary>
        /// Updates a given tile with a new reference tile. The result is always a full block, even if the tile was a slope.
        /// <see cref="TileType.Water"/> and <see cref="TileType.Lava"/> are not blocks; they empty the tile and fill it.
        /// A decoration there goes away whole.
        /// </summary>
        public void SetTile(Tile targetTile, int referenceTileId, string textureName = null, float rotation = 0f)
        {
            DecorationKind.Remove(this, targetTile);
            if (referenceTileId == (int)TileType.Water || referenceTileId == (int)TileType.Lava)
            {
                SetTileAsAir(targetTile);
                water.SetWater((CollisionTile)targetTile, WaterManager.Full, lava: referenceTileId == (int)TileType.Lava);
                return;
            }
            var referenceTile = Global.ReferenceTiles[referenceTileId];
            targetTile.Name = ((TileType)referenceTileId).ToString();
            targetTile.SourceRectangle = GetSourceRectangle(referenceTile.TextureName, targetTile.X, targetTile.Y);
            targetTile.TextureName = referenceTile.TextureName;
            targetTile.TileId = referenceTileId;
            targetTile.IsOccupied = referenceTile.IsOccupied;
            targetTile.IsSolid = referenceTile.IsSolid;
            targetTile.TextureId = referenceTile.TextureId;
            targetTile.Rotation = rotation;
            targetTile.IsSlope = false;
            targetTile.SlopeRotation = 0;
            targetTile.MiningProgress = 0;
            var chunk = GetChunk(targetTile.ChunkId);
            if (chunk != null)
            {
                chunk.NeedUpdate = true;
                chunk.HasBeenModified = true;
            }
            AddTileToModificationTracker(targetTile);
        }

        /// <summary>Like <see cref="SetTile(Tile, int, string, float)"/>, but a slope stays one, with its water. For what grows over a block.</summary>
        public void SetTileKeepingSlope(Tile tile, int referenceTileId)
        {
            bool isSlope = tile.IsSlope;
            int slopeRotation = tile.SlopeRotation;
            int liquid = ((CollisionTile)tile).Water;
            bool lava = ((CollisionTile)tile).IsLava;

            SetTile(tile, referenceTileId);

            if (isSlope && SetSlope(tile, slopeRotation)) water.SetWater((CollisionTile)tile, liquid, lava);
        }

        Rectangle GetSourceRectangle(string name, int x, int y)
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
            return Global.AtlasMap[name].GetVariant(x, y);
        }
        /// <summary>
        /// Set a tile as air (empty). A decoration there goes away whole.
        /// </summary>
        public void SetTileAsAir(Tile targetTile)
        {
            DecorationKind.Remove(this, targetTile);
            var referenceTile = Global.ReferenceTiles[0];
            targetTile.Name = referenceTile.Name;
            targetTile.TextureName = referenceTile.TextureName;
            targetTile.TileId = 0;
            targetTile.IsOccupied = referenceTile.IsOccupied;
            targetTile.IsSolid = referenceTile.IsSolid;
            targetTile.TextureId = referenceTile.TextureId;
            targetTile.Rotation = 0;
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
 
        /// <summary>Whether a tile is see-through, like glass. See <see cref="ReferenceTile.IsTransparent"/>.</summary>
        public static bool IsTransparent(Tile tile) => Global.ReferenceTiles[tile.TileId].IsTransparent;

        /// <summary>Whether a tile is a block that light doesn't go through. Secret doors also stop it, see <see cref="IsClosedSecretDoor"/>.</summary>
        public static bool BlocksLight(Tile tile) => tile != null && tile.IsSolid && !IsTransparent(tile);

        /// <summary>Whether a block covers the whole background behind it, so it can't be seen.</summary>
        public static bool HidesBackground(Tile tile) => BlocksLight(tile) && !tile.IsSlope && tile.PlacedItem == null;

        /// <summary>
        /// Places a block in the background for the player. Unlike <see cref="SetBackgroundTile(int, int, int)"/>, it never replaces
        /// another one, and needs the background to be in sight.
        /// </summary>
        /// <returns>True if the block was placed.</returns>
        public bool PlaceBackgroundTile(int globalId, int referenceTileId)
        {
            var wall = GetBackgroundTileByGlobalId(globalId);
            if (wall == null || wall.TileId != (int)TileType.Air || !Global.ReferenceTiles[referenceTileId].IsSolid) return false;
            // Nothing would hold it there, or what it does would be of no use
            if (FallingBlockManager.Falls(referenceTileId) || WiringManager.IsTrap(referenceTileId)) return false;
            if (HidesBackground(GetTileByGlobalId(globalId))) return false;

            SetBackgroundTile(wall, referenceTileId);
            return true;
        }

        /// <summary>
        /// Removes a block from the background, unless a block in front hides it. A torch that only it held falls,
        /// and is returned by the next <see cref="UpdateModifiedTiles"/>.
        /// </summary>
        /// <returns>The items it gives, repeated if there are several.</returns>
        public List<Item> RemoveBackgroundTile(int globalId)
        {
            var droppedItems = new List<Item>();
            var wall = GetBackgroundTileByGlobalId(globalId);
            if (wall == null || wall.TileId == (int)TileType.Air) return droppedItems;
            var front = GetTileByGlobalId(globalId);
            if (HidesBackground(front)) return droppedItems;

            foreach (var (item, quantity) in RollDrops(wall.TileId))
            {
                droppedItems.AddRange(Enumerable.Repeat(item, quantity));
            }
            int hitId = wall.TileId;
            SetBackgroundTile(wall, (int)TileType.Air);
            BlockHit?.Invoke(hitId, new Point(wall.X, wall.Y));
            BlockBroken?.Invoke(hitId, new Point(wall.X, wall.Y));

            var fallen = TakeUnsupportedItem(front);
            if (fallen != null) _fallen.Add(new FallenItem(fallen, 1, new Point(wall.X, wall.Y)));
            return droppedItems;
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


            targetTile.Name = ((TileType)referenceTileId).ToString();
            targetTile.SourceRectangle = GetSourceRectangle(referenceTile.TextureName, targetTile.X, targetTile.Y);
            targetTile.TextureName = referenceTile.TextureName;
            targetTile.TextureId = referenceTile.TextureId;
            targetTile.TileId = referenceTileId;
            targetTile.IsOccupied = referenceTile.IsOccupied;
            targetTile.Rotation = rotation;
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
            water.OnTileChanged((CollisionTile)tile);
            saplings.OnTileChanged(tile);
            falling.OnTileChanged(tile);
            DropRopeUnder(tile);
            vines.OnTileChanged(tile);
            if (TracksChanges && !ModifiedTiles.Contains((CollisionTile)tile))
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
        public void Draw(TileBatch batch, Rectangle visibleTiles)
        {
            if (Chunks == null || visibleTiles.Width <= 0 || visibleTiles.Height <= 0) return;

            cornerLight.Update(visibleTiles, GetTileAt);
            // Blocks cast a shadow on the background around them, or both look the same when they are of the same type
            backgroundCornerLight.Update(visibleTiles, GetBackgroundTileAt, (x, y) => BlocksLight(GetTileAt(x, y)) || IsClosedSecretDoor(GetTileAt(x, y)));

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
                            if (bgTile == null) continue;

                            // Skip drawing background tile if obscured by a solid opaque foreground tile
                            if (HidesBackground(chunk.Tiles[i]))
                            {
                                continue;
                            }

                            if (bgTile.TileId == (int)TileType.Air)
                            {
                                if (IsBelowSky(cy * cs + ly)) DrawDarkness(batch, cx * cs + lx, cy * cs + ly);
                                continue;
                            }

                            // Ensure background tiles are visually dimmed if needed
                            if (bgTile.Color == "Gray" && !bgTile.ColorArgb.HasValue && !bgTile.ColorFilter.HasValue)
                            {
                                bgTile.ColorFilter = Color.Gray;
                            }
                            bgTile.Draw(batch, backgroundCornerLight.Get(cx * cs + lx, cy * cs + ly));
                        }
                    }
                }
            }

            WaterRenderer.Draw(batch, this, visibleTiles, cornerLight, slopes: true);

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
                                var light = cornerLight.Get(cx * cs + lx, cy * cs + ly);
                                var pose = tile.PlacedItem?.UprightTexture != null ? GetAttachedPose(tile) : AttachedPose.Upright;
                                if (tile.PlacedItem is { Texture: null }) Notify($"Placed item {tile.PlacedItem.Name} has no texture!!!", Color.White);
                                tile.Draw(batch, light, pose, GetAttachedOffset(tile, pose), IsPlacedItemActive(tile));
                                MossAutotile.DrawStrands(batch, this, tile, light);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Darkens the distant caves seen through a tile without a wall as much as a wall there would be, or they would
        /// glow in the dark.
        /// </summary>
        private void DrawDarkness(TileBatch batch, int x, int y)
        {
            if (!Global.AtlasMap.TryGetValue("Dirt1", out var opaque)) return;

            var area = new Rectangle(x * Global.TileSize, y * Global.TileSize, Global.TileSize, Global.TileSize);
            batch.Draw(Global.Atlas, area, opaque.Rectangle, backgroundCornerLight.Get(x, y).Select(GetDarkness));
        }

        /// <summary>Black that lets through as much as the light on the background. Any texture turns black with it.</summary>
        public static Color GetDarkness(Color backgroundLight)
        {
            float light = System.Math.Max(backgroundLight.R, System.Math.Max(backgroundLight.G, backgroundLight.B)) / (255f * Global.BackgroundBrightness);
            return Color.Black * (1f - System.Math.Min(1f, light));
        }

        /// <summary>
        /// Draws the water inside <paramref name="visibleTiles"/> (tile coordinates). Goes after everything that can be under it,
        /// with the light and the area of the last <see cref="Draw"/>.
        /// </summary>
        public void DrawWater(TileBatch batch, Rectangle visibleTiles)
        {
            WaterRenderer.Draw(batch, this, visibleTiles, cornerLight, slopes: false);
        }

        /// <summary>Whether any part of an area in world pixels is below the surface of lava.</summary>
        /// <param name="minDepth">Tiles where the lava is less deep than this, in pixels, don't count.</param>
        public bool IsTouchingLava(Rectangle area, int minDepth = 0)
        {
            for (int y = area.Top / Global.TileSize; y <= (area.Bottom - 1) / Global.TileSize; y++)
            {
                for (int x = area.Left / Global.TileSize; x <= (area.Right - 1) / Global.TileSize; x++)
                {
                    var tile = GetTileAt(x, y);
                    if (tile == null || !tile.IsLava) continue;
                    int depth = WaterRenderer.GetDepth(tile, GetTileAt(x, y - 1));
                    if (depth >= minDepth && area.Bottom > (y + 1) * Global.TileSize - depth) return true;
                }
            }
            return false;
        }

        // The spines are drawn a bit inside of their tiles
        private const int ContactMargin = 3;

        /// <summary>The largest <see cref="ReferenceTile.ContactDamage"/> of the tiles touched by an area in world pixels, or 0.</summary>
        public int GetContactDamage(Rectangle area)
        {
            int damage = 0;
            foreach (var tile in GetTouchedTiles(area)) damage = Math.Max(damage, tile.ContactDamage);
            return damage;
        }

        /// <summary>The lowest <see cref="ReferenceTile.PlayerSpeedFactor"/> of the tiles touched by an area in world pixels, or 1.</summary>
        public float GetPlayerSpeedFactor(Rectangle area)
        {
            float factor = 1f;
            foreach (var tile in GetTouchedTiles(area)) factor = Math.Min(factor, tile.PlayerSpeedFactor);
            return factor;
        }

        /// <summary>The definitions of the tiles that an area in world pixels reaches into, not just brushes against.</summary>
        private IEnumerable<ReferenceTile> GetTouchedTiles(Rectangle area)
        {
            area.Inflate(-ContactMargin, -ContactMargin);
            for (int y = area.Top / Global.TileSize; y <= (area.Bottom - 1) / Global.TileSize; y++)
            {
                for (int x = area.Left / Global.TileSize; x <= (area.Right - 1) / Global.TileSize; x++)
                {
                    var tile = GetTileAt(x, y);
                    if (tile != null) yield return Global.ReferenceTiles[tile.TileId];
                }
            }
        }

        /// <summary>Whether a position in world pixels is below the surface of any water or lava.</summary>
        public bool IsUnderwater(Vector2 position)
        {
            int x = (int)MathF.Floor(position.X / Global.TileSize), y = (int)MathF.Floor(position.Y / Global.TileSize);
            var tile = GetTileAt(x, y);
            return tile != null && tile.Water > 0 &&
                   position.Y >= (y + 1) * Global.TileSize - WaterRenderer.GetDepth(tile, GetTileAt(x, y - 1));
        }

        /// <summary>Whether a flame at a position in world pixels goes out: it is below the surface of water. Lava doesn't count.</summary>
        public bool PutsOutFire(Point position) =>
            IsUnderwater(position.ToVector2()) && !GetTileAt(position.X / Global.TileSize, position.Y / Global.TileSize).IsLava;

        /// <summary>Whether rain falls on a position in world pixels: nothing solid is above it, and no wall behind it. Snow doesn't count.</summary>
        public bool IsRainedOn(Point position) => weather.IsRaining && RainManager.IsUnderOpenSky(this, position.ToVector2());

        /// <summary>Whether an area reaches into water. Lava doesn't count.</summary>
        /// <param name="area">In world pixels.</param>
        /// <param name="surface">Top of the highest water in the tiles of the area, in world pixels. It may go on above them.</param>
        /// <param name="orLava">Whether lava counts as water.</param>
        public bool IsTouchingWater(Rectangle area, out int surface, bool orLava = false)
        {
            surface = int.MaxValue;
            for (int y = area.Top / Global.TileSize; y <= (area.Bottom - 1) / Global.TileSize; y++)
            {
                for (int x = area.Left / Global.TileSize; x <= (area.Right - 1) / Global.TileSize; x++)
                {
                    var tile = GetTileAt(x, y);
                    if (tile == null || tile.Water == 0 || (tile.IsLava && !orLava)) continue;

                    int top = (y + 1) * Global.TileSize - WaterRenderer.GetDepth(tile, GetTileAt(x, y - 1));
                    if (top < area.Bottom) surface = Math.Min(surface, top);
                }
            }
            return surface != int.MaxValue;
        }

        /// <summary>Whether no block is on the straight line between two places, in world pixels. Where the map is not loaded, nothing is seen.</summary>
        public bool IsInSight(Vector2 from, Vector2 to)
        {
            Vector2 way = to - from;
            int steps = (int)MathF.Ceiling(way.Length() / (Global.TileSize / 2f));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = from + way * i / Math.Max(1, steps);
                if (GetTileAt((int)point.X / Global.TileSize, (int)point.Y / Global.TileSize)?.IsOccupied != false) return false;
            }
            return true;
        }

        /// <summary>
        /// The light at a position in world pixels, blended between the closest open tiles so things that move
        /// through the world don't change colour abruptly. Never fully dark, so they can still be seen in caves.
        /// </summary>
        public Color GetLightAt(Vector2 position)
        {
            // Relative to the tile centres
            float gx = position.X / Global.TileSize - 0.5f;
            float gy = position.Y / Global.TileSize - 0.5f;
            int x0 = (int)System.Math.Floor(gx);
            int y0 = (int)System.Math.Floor(gy);

            Vector3 sum = Vector3.Zero;
            float totalWeight = 0f;
            for (int dy = 0; dy <= 1; dy++)
            {
                for (int dx = 0; dx <= 1; dx++)
                {
                    var tile = GetTileAt(x0 + dx, y0 + dy);
                    if (tile == null || tile.IsSolid) continue;

                    float weight = (1f - System.Math.Abs(gx - (x0 + dx))) * (1f - System.Math.Abs(gy - (y0 + dy)));
                    sum += tile.GetLight().ToVector3() * weight;
                    totalWeight += weight;
                }
            }
            if (totalWeight <= 0.001f)
            {
                // Inside solid ground, or outside the loaded map
                var tile = GetTileAt((int)System.Math.Floor(gx + 0.5f), (int)System.Math.Floor(gy + 0.5f));
                sum = tile?.GetLight().ToVector3() ?? Vector3.One;
                totalWeight = 1f;
            }
            return new Color(Vector3.Max(sum / totalWeight, new Vector3(Global.MinEntityLight)));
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
        /// <returns>The items that fell because what held them is gone, like torches and felled trees, with the tile each one was on.</returns>
        public List<FallenItem> UpdateModifiedTiles()
        {
            var fallen = new List<FallenItem>(_fallen);
            _fallen.Clear();
            if (ModifiedTiles.Count > 0)
            {
                // Tiles changed, so lighting needs to be recomputed. Plants change little of it, and all the time
                if (ModifiedTiles.Count > _grownTiles) tileShadeMgr.MarkDirty();
                else tileShadeMgr.MarkDirtySoon();
            }
            foreach (var tile in ModifiedTiles)
            {
                // a changed tile can change the grass, moss and material edges of itself and its 8 neighbours
                RefreshGrassVisuals(tile.X - 1, tile.Y - 1, tile.X + 1, tile.Y + 1);
                RefreshTreeVisuals(tile.X, tile.Y, tile.X, tile.Y);

                foreach (var side in _sides)
                {
                    var position = new Point(tile.X + side.X, tile.Y + side.Y);
                    var item = TakeUnsupportedItem(GetTileAt(position.X, position.Y));
                    if (item != null) fallen.Add(new FallenItem(item, 1, position));
                }
            }
            ModifiedTiles.Clear();
            _grownTiles = 0;
            return fallen;
        }

        /// <summary>
        /// Recomputes the texture of the dirt, mud, grass, moss, vine, stalactite and stalagmite tiles, and the edges between materials, in a rectangle of global tile coordinates (inclusive).
        /// </summary>
        public void RefreshGrassVisuals(int minX, int minY, int maxX, int maxY)
        {
            minX = Math.Max(minX, 0);
            minY = Math.Max(minY, 0);
            maxX = Math.Min(maxX, TilesWide - 1);
            maxY = Math.Min(maxY, TilesHigh - 1);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    var tile = GetTileAt(x, y);
                    GrassAutotile.Apply(this, tile);
                    MossAutotile.Apply(this, tile);
                    SpikeAutotile.Apply(this, tile);
                    VineManager.ApplyTexture(this, tile);
                    BlendAutotile.Apply(this, tile);
                }
            }
        }

        /// <summary>
        /// Recomputes the textures of the trunks, leaves and cacti affected by changes in a rectangle of global tile coordinates (inclusive).
        /// </summary>
        public void RefreshTreeVisuals(int minX, int minY, int maxX, int maxY)
        {
            int radius = TreeAutotile.RefreshRadius;
            minX = Math.Max(minX - radius, 0);
            minY = Math.Max(minY - radius, 0);
            maxX = Math.Min(maxX + radius, TilesWide - 1);
            maxY = Math.Min(maxY + radius, TilesHigh - 1);
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    TreeAutotile.Apply(this, GetTileAt(x, y));
                    CactusAutotile.Apply(this, GetTileAt(x, y));
                }
            }
        }

        /// <summary>
        /// Recomputes the grass, moss and tree textures of a chunk and of the border tiles of the chunks around it.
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