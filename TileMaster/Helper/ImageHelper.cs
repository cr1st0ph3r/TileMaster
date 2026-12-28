using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Helper
{
    public static class ImageHelper
    {
        /// <summary>Colors of the blocks in the debug images of the map.</summary>
        private static readonly Dictionary<TileType, Color> MapColors = new Dictionary<TileType, Color>
        {
            [TileType.Air] = Color.White,
            [TileType.Dirt] = Color.Brown,
            [TileType.Stone] = Color.Gray,
            [TileType.StoneBrick] = Color.DimGray,
            [TileType.DirtWithGrass] = Color.Green,
            [TileType.Granite] = Color.DarkRed,
            [TileType.TreeTrunk] = Color.SaddleBrown,
            [TileType.WoodenPlatform] = Color.Peru,
            [TileType.WoodenBlock] = Color.Sienna,
            [TileType.TreeLeaf] = Color.ForestGreen,
            [TileType.Water] = Color.RoyalBlue,
            [TileType.RedMoss] = Color.Firebrick,
            [TileType.GreenMoss] = Color.Olive,
            [TileType.PurpleMoss] = Color.Purple,
            [TileType.TealMoss] = Color.Teal,
            [TileType.BlueMoss] = Color.Navy,
            [TileType.LavaMoss] = Color.OrangeRed,
            [TileType.Lava] = Color.Orange,
            [TileType.IronOre] = Color.Chocolate,
            [TileType.CopperOre] = Color.MediumSeaGreen,
            [TileType.TinOre] = Color.Gainsboro,
            [TileType.Sand] = Color.DarkKhaki,
            [TileType.Cactus] = Color.LimeGreen,
            [TileType.Sandstone] = Color.Peru,
            [TileType.SandstoneBrick] = Color.DarkGoldenrod,
            [TileType.IpeTrunk] = Color.RosyBrown,
            [TileType.YellowIpeBlossom] = Color.Gold,
            [TileType.PinkIpeBlossom] = Color.HotPink,
            [TileType.PurpleIpeBlossom] = Color.MediumOrchid,
            [TileType.WhiteIpeBlossom] = Color.Lavender,
            [TileType.Snow] = Color.LightSeaGreen, // white is air
            [TileType.Ice] = Color.SteelBlue,
            [TileType.SnowyPineLeaf] = Color.DarkSlateGray,
            [TileType.RoofTiles] = Color.IndianRed,
            [TileType.Clay] = Color.Coral,
            [TileType.Mud] = Color.Maroon,
            [TileType.ClayBrick] = Color.Tomato,
            [TileType.MudBrick] = Color.Tan,
            [TileType.Glass] = Color.PaleTurquoise,
            [TileType.FungalGrass] = Color.SpringGreen,
            [TileType.FungalTrunk] = Color.Beige,
            [TileType.FungalCap] = Color.Aquamarine,
            [TileType.BorealTrunk] = Color.DarkOliveGreen,
            [TileType.PalmTrunk] = Color.BurlyWood,
            [TileType.BorealWoodBlock] = Color.DarkSlateBlue,
            [TileType.PalmWoodBlock] = Color.SandyBrown,
            [TileType.IpeWoodBlock] = Color.Wheat,
            [TileType.VoidDirt] = Color.FromArgb(77, 96, 128),
            [TileType.VoidStone] = Color.FromArgb(96, 121, 158),
            [TileType.VoidGranite] = Color.FromArgb(52, 62, 84),
            [TileType.VoidOre] = Color.FromArgb(214, 60, 190),
            [TileType.VoidGrass] = Color.FromArgb(28, 34, 50),
            [TileType.VoidTrunk] = Color.FromArgb(60, 40, 90),
            [TileType.VoidLeaf] = Color.FromArgb(90, 60, 130),
            [TileType.VoidWoodBlock] = Color.FromArgb(110, 80, 150)
        };

        private static Color GetMapColor(CollisionTile tile) => GetMapColor(tile.IsLava ? (int)TileType.Lava : tile.Water > 0 ? (int)TileType.Water : tile.TileId);

        private static Color GetMapColor(int id) => MapColors.GetValueOrDefault((TileType)id, Color.LightGray);

        /// <summary>
        /// Save the current MapDictionary into a PNG image file.
        /// Each tile maps to a single pixel (x = column, y = row). The routine will:
        /// - Prefer a stored ColorArgb on the tile (if present).
        /// - Otherwise fall back to a quick TileType -> color mapping.
        /// </summary>
        /// <param name="fileName">Output file path (png recommended).</param>
        public static void SaveMapDictionaryAsImage(Dictionary<int, CollisionTile> MapDictionary, int width, int height, string fileName)
        {
            if (MapDictionary == null)
                throw new InvalidOperationException("MapDictionary is null.");

            using (var bitmap = new Bitmap(width, height))
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        var globalId = y * width + x;
                        Color pixelColor = Color.White;

                        if (MapDictionary.TryGetValue(globalId, out var tile) && tile != null)
                        {
                            pixelColor = GetMapColor(tile);
                        }

                        bitmap.SetPixel(x, y, pixelColor);
                    }
                }

                // Ensure directory exists
                var dir = Path.GetDirectoryName(fileName);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                bitmap.Save(fileName, ImageFormat.Png);
            }
        }

        /// <summary>
        /// Save the provided chunk dictionary into a PNG image file.
        /// Each tile maps to a single pixel (x = column, y = row).
        /// Preference: use tile entries found in chunks; fall back to a simple TileType -> color mapping.
        /// </summary>
        /// <param name="chunkDict">Chunk dictionary (key = chunkId, value = Chunk)</param>
        /// <param name="fileName">Output file path (png recommended)</param>
        public static void SaveChunkDictionaryAsImage(Dictionary<int, Chunk> chunkDict, int width, int height, string fileName)
        {
            if (chunkDict == null)
                throw new InvalidOperationException("chunkDict is null.");

            // Flatten chunk tiles into a quick lookup of globalId -> CollisionTiles
            var mapLookup = new Dictionary<int, CollisionTile>(width * height);
            foreach (var chunk in chunkDict.Values)
            {
                foreach (var tile in chunk.Tiles)
                {
                    if (tile != null)
                    {
                        // Use globalId as key
                        mapLookup[tile.GlobalId] = tile;
                    }
                }
            }

            using (var bitmap = new System.Drawing.Bitmap(width, height))
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        var globalId = y * width + x;
                        System.Drawing.Color pixelColor = System.Drawing.Color.White;

                        if (mapLookup.TryGetValue(globalId, out var tile) && tile != null)
                        {
                            pixelColor = GetMapColor(tile);
                        }

                        bitmap.SetPixel(x, y, pixelColor);
                    }
                }

                // Ensure directory exists
                var dir = Path.GetDirectoryName(fileName);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                bitmap.Save(fileName, ImageFormat.Png);
            }
        }

        /// <summary>
        /// Save the provided matrix into a PNG image file.
        /// Each tile maps to a single pixel (x = column, y = row).
        /// Preference: use tile entries found in chunks; fall back to a simple TileType -> color mapping.
        /// </summary>
        /// <param name="matrix">Matrix to save</param>
        /// <param name="fileName">Output file path (png recommended)</param>
        public static void SaveMatrixAsImage(int[,] matrix, string fileName)
        {
            int width = matrix.GetLength(0);
            int height = matrix.GetLength(1);

            // Create a new bitmap with the same dimensions as the matrix
            using (System.Drawing.Bitmap bitmap = new System.Drawing.Bitmap(width, height))
            {
                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        bitmap.SetPixel(x, y, GetMapColor(matrix[x, y]));
                    }
                }

                // Save the result as a PNG
                bitmap.Save(fileName, ImageFormat.Png);
            }
        }
    }
}
