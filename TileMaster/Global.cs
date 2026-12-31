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
        /// The row the surface is around in new worlds, see <see cref="Map.Map.GroundLevel"/>.
        /// It is the same in worlds of every size: the larger ones are deeper, but have the same sky
        /// </summary>
        public static readonly int GroundLevel = (int)(Map.WorldSize.Small.Height * ChunkSize * 0.3);

        /// <summary>
        /// Rows below <see cref="GroundLevel"/> where a missing background wall stops being a hole to the sky, and shows
        /// distant caves instead. It is further down than what is on screen from <see cref="Entity.Enums.Layer.Surface"/>,
        /// where the landscape is drawn behind the walls
        /// </summary>
        public const int OpenSkyDepth = 120;

        /// <summary>
        /// Rows above the bottom of the map where the fires in the distance light the caves that have no background wall.
        /// The caverns of the underworld are all within them.
        /// </summary>
        public const int EmberRows = 100;

        /// <summary>
        /// Defines where the rock is allowed to spawn (world generation)
        /// </summary>
        public static readonly int RockLevel = (int)(Map.WorldSize.Small.Height * ChunkSize * 0.4);

        /// <summary>
        /// Current window width. <see cref="Game"/> sets it to fit the display as soon as it has a window
        /// </summary>
        public static int WindowWidth = 1280;

        /// <summary>
        /// Current window height, see <see cref="WindowWidth"/>
        /// </summary>
        public static int WindowHeight = 720;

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
        public static readonly float LightDecayBackgroundAir = 0.04f;

        /// <summary>
        /// Brightness of the background relative to the light on it, to tell it apart from the blocks in front
        /// </summary>
        public static readonly float BackgroundBrightness = 0.5f;

        /// <summary>
        /// The light lost on each open tile in front. Full brightness reaches about 15 tiles
        /// </summary>
        public static readonly float LightDecayAir = 0.065f;

        /// <summary>
        /// The light lost on each solid tile in front. Full brightness gets about 6 tiles into a wall
        /// </summary>
        public static readonly float LightDecayTiles = 0.15f;

        /// <summary>
        /// The least light the player, mobs and other moving things are drawn with, from 0 to 1
        /// </summary>
        public static readonly float MinEntityLight = 0.08f;

        /// <summary>
        /// Mobs are despawned once they leave the persistence area: the visible area expanded on each side
        /// by this fraction of its width (left/right) and height (top/bottom). 0.5 = twice the screen size.
        /// </summary>
        public static readonly float MobPersistenceMarginFraction = 0.5f;

        public static List<ReferenceTile> ReferenceTiles { get; set; } = new List<ReferenceTile>();
        public static List<Item> ReferenceItems { get; set; } = new List<Item>();
        public static List<ItemSet> ItemSets { get; set; } = new List<ItemSet>();
        /// <summary>From the top of the world to the bottom.</summary>
        public static List<LootTier> LootTiers { get; set; } = new List<LootTier>();
        public static List<FishingCatch> FishingCatches { get; set; } = new List<FishingCatch>();
        public static List<ReferenceMob> ReferenceMobs { get; set; } = new List<ReferenceMob>();
        public static Dictionary<string, RectangleData> AtlasMap { get; set; } = new Dictionary<string, RectangleData>();
        public static Texture2D Atlas { get; set; }

        //Files and folders locations
        public static readonly string SaveDataFolderName = "SaveData";
        public static readonly string TileDataLocation = "Data/Tiles.json";
        public static readonly string ItemsDataLocation = "Data/Items.json";
        public static readonly string ItemSetsDataLocation = "Data/ItemSets.json";
        public static readonly string ChestLootDataLocation = "Data/ChestLoot.json";
        public static readonly string FishingDataLocation = "Data/Fishing.json";
        public static readonly string RecipesDataLocation = "Data/Recipes.json";
        public static readonly string MobsDataLocation = "Data/Mobs.json";
        public static readonly string TileMapDataLocation = "Data/TileMap.json";
        public static readonly string UIIconsLocation = "Content/UI/";
    }
}
