using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using TileMaster.Entity;
using TileMaster.Entity.Tiles;
using TileMaster.Model;

namespace TileMaster
{
    public static class Global
    {
        /// <summary>
        /// Defines the size of each tile
        /// </summary>
        public static readonly int TileSize = 16;    

        /// <summary>
        /// Defines the size of each chunk
        /// </summary>
        public static readonly int ChunkSize = 32;

        /// <summary>
        /// Width of the map in chunks. Change it with <see cref="SetMapSize"/>
        /// </summary>
        public static int MapWidthMultiplier = 48;
        /// <summary>
        /// Height of the map in chunks. Change it with <see cref="SetMapSize"/>
        /// </summary>
        public static int MapHeightMultiplier = 24;

        /// <summary>
        /// defines if the map is loaded or not
        /// </summary>
        public static bool IsMapLoaded = false;

        /// <summary>
        /// X - needs to be a multiple of chunkSize
        /// </summary>
        public static int MapWidth = ChunkSize * MapWidthMultiplier;

        /// <summary>
        /// Y - needs to be a multiple of chunkSize
        /// </summary>
        public static int MapHeight = ChunkSize * MapHeightMultiplier;

        /// <summary>
        /// defines the layers where grass should be planted on map generation.
        /// It is the same in worlds of every size: the larger ones are deeper, but have the same sky
        /// </summary>
        public static int GroundLevel = (int)(MapHeight * 0.3);

        /// <summary>
        /// Rows below <see cref="GroundLevel"/> where a missing background wall stops being a hole to the sky, and shows
        /// distant caves instead. It is further down than what is on screen from <see cref="Entity.Enums.Layer.Surface"/>,
        /// where the landscape is drawn behind the walls
        /// </summary>
        public const int OpenSkyDepth = 120;

        /// <summary>
        /// Whether the sky can't be seen from a row, not even without a background wall. See <see cref="OpenSkyDepth"/>
        /// </summary>
        public static bool IsBelowSky(int gridY) => gridY >= GroundLevel + OpenSkyDepth;

        /// <summary>
        /// Defines where the grass is allowed to grow (world generation)
        /// </summary>
        public static int GrassLevel = GroundLevel + 5;

        /// <summary>
        /// Defines where the rock is allowed to spawn (world generation)
        /// </summary>
        public static int RockLevel = (int)(MapHeight * 0.4);

        /// <summary>
        /// Sets the size of the map, in chunks
        /// </summary>
        public static void SetMapSize(int widthInChunks, int heightInChunks)
        {
            MapWidthMultiplier = widthInChunks;
            MapHeightMultiplier = heightInChunks;
            MapWidth = widthInChunks * ChunkSize;
            MapHeight = heightInChunks * ChunkSize;
        }

        /// <summary>
        /// Variable to store the game's current framerate
        /// </summary>
        public static string FrameRate;

        /// <summary>
        /// Current window width. At the start it is the one used when not in full screen
        /// </summary>
        public static int WindowWidth = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Width-100;

        /// <summary>
        /// Current window height. At the start it is the one used when not in full screen
        /// </summary>
        public static int WindowHeight = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode.Height-100;

        /// <summary>
        /// Mouse coordinates data
        /// </summary>
        public static int CursorX = 0;
        public static int CursorY = 0;

        /// <summary>
        /// Defines if the game is in debug mode
        /// </summary>
        public static bool isDebugging = true;
        /// <summary>
        /// Defines if the game should update the player chunk only
        /// </summary>
        public static bool updatePlayerChunkOnly = false;
        /// <summary>
        /// Paints the tiles at the edge of a chunk of a different color
        /// </summary>
        public static bool MarkTilesOnTheEdge = false;

        /// <summary>
        /// The light decay factor applied to tiles that are on background
        /// </summary>
        public static readonly float LightDecayOnBackground = 0.075f;

        /// <summary>
        /// The light the background loses on each tile that has no block in front
        /// </summary>
        public static readonly float LightDecayBackgroundAir = 0.05f;

        /// <summary>
        /// Brightness of the background relative to the light on it, to tell it apart from the blocks in front
        /// </summary>
        public static readonly float BackgroundBrightness = 0.5f;

        /// <summary>
        /// The light decay factor applied to tiles that are on foreground
        /// </summary>
        public static readonly float LightDecayTiles = 0.25f;

        /// <summary>
        /// The least light the player, mobs and other moving things are drawn with, from 0 to 1
        /// </summary>
        public static readonly float MinEntityLight = 0.25f;

        /// <summary>
        /// Mobs are despawned once they leave the persistence area: the visible area expanded on each side
        /// by this fraction of its width (left/right) and height (top/bottom). 0.5 = twice the screen size.
        /// </summary>
        public static readonly float MobPersistenceMarginFraction = 0.5f;

        public static List<ReferenceTile> ReferenceTiles { get; set; } = new List<ReferenceTile>();
        public static List<Item> ReferenceItems { get; set; } = new List<Item>();
        public static List<ItemSet> ItemSets { get; set; } = new List<ItemSet>();
        public static List<ReferenceMob> ReferenceMobs { get; set; } = new List<ReferenceMob>();
        public static Dictionary<string, RectangleData> AtlasMap { get; set; } = new Dictionary<string, RectangleData>();
        public static Texture2D Atlas { get; set; }
        public static bool UseAlternateTiles = true;

        //Files and folders locations
        public static readonly string SaveDataFolderName = "SaveData";
        public static readonly string TileDataLocation = @"Data\Tiles.json";
        public static readonly string ItemsDataLocation = @"Data\Items.json";
        public static readonly string ItemSetsDataLocation = @"Data\ItemSets.json";
        public static readonly string RecipesDataLocation = @"Data\Recipes.json";
        public static readonly string MobsDataLocation = @"Data\Mobs.json";
        public static readonly string TileMapDataLocation = @"Data\TileMap.json";
        public static readonly string UIIconsLocation = @"content\UI\";
        public static InventoryItem HeldItem { get; set; }
    }
}
