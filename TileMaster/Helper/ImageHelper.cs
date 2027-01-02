using Microsoft.Xna.Framework;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Helper
{
    /// <summary>
    /// Saves maps as PNG images, one pixel per block, to look at them while debugging. It writes the files itself, because
    /// System.Drawing only exists on Windows and the textures of MonoGame need the graphics device, which world generation doesn't have.
    /// </summary>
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
            [TileType.Rope] = Color.Khaki,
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
            [TileType.RubyOre] = Color.Crimson,
            [TileType.EmeraldOre] = Color.Lime,
            [TileType.SapphireOre] = Color.RoyalBlue,
            [TileType.DartTrap] = Color.Red,
            [TileType.PiercingDartTrap] = Color.Red,
            [TileType.BoulderTrap] = Color.Firebrick,
            [TileType.ExplosiveTrap] = Color.DarkRed,
            [TileType.PressurePlate] = Color.OrangeRed,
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
            [TileType.SlateTiles] = Color.SlateGray,
            [TileType.Plaster] = Color.AntiqueWhite,
            [TileType.TimberBeam] = Color.SaddleBrown,
            [TileType.Clay] = Color.Coral,
            [TileType.Mud] = Color.Maroon,
            [TileType.ClayBrick] = Color.Tomato,
            [TileType.MudBrick] = Color.Tan,
            [TileType.Glass] = Color.PaleTurquoise,
            [TileType.FungalGrass] = Color.SpringGreen,
            [TileType.DarkForestGrass] = Color.GreenYellow,
            [TileType.FungalTrunk] = Color.Beige,
            [TileType.FungalCap] = Color.Aquamarine,
            [TileType.BorealTrunk] = Color.DarkOliveGreen,
            [TileType.PalmTrunk] = Color.BurlyWood,
            [TileType.BorealWoodBlock] = Color.DarkSlateBlue,
            [TileType.PalmWoodBlock] = Color.SandyBrown,
            [TileType.IpeWoodBlock] = Color.Wheat,
            [TileType.VoidDirt] = new Color(77, 96, 128),
            [TileType.VoidStone] = new Color(96, 121, 158),
            [TileType.VoidGranite] = new Color(52, 62, 84),
            [TileType.VoidOre] = new Color(214, 60, 190),
            [TileType.VoidGrass] = new Color(28, 34, 50),
            [TileType.VoidTrunk] = new Color(60, 40, 90),
            [TileType.VoidLeaf] = new Color(90, 60, 130),
            [TileType.VoidWoodBlock] = new Color(110, 80, 150),
            [TileType.Quartz] = new Color(0, 255, 214), // white is air
            [TileType.Amethyst] = new Color(160, 70, 255),
            [TileType.Citrine] = new Color(255, 205, 40),
            [TileType.CrystalTrunk] = new Color(120, 116, 150),
            [TileType.QuartzCrystal] = new Color(150, 200, 240),
            [TileType.AmethystCrystal] = new Color(206, 140, 255),
            [TileType.CitrineCrystal] = new Color(255, 170, 60),
            [TileType.QuartzWoodBlock] = new Color(180, 176, 206),
            [TileType.Ash] = new Color(120, 104, 98),
            [TileType.Basalt] = new Color(62, 48, 54),
            [TileType.AshGrass] = new Color(230, 90, 30),
            [TileType.AshTrunk] = new Color(80, 46, 38),
            [TileType.AshLeaf] = new Color(255, 140, 50),
            [TileType.AshWoodBlock] = new Color(150, 138, 131),
            [TileType.BasaltBrick] = new Color(130, 36, 30),
            [TileType.DungeonBrick] = new Color(20, 80, 110)
        };

        private static Color GetMapColor(CollisionTile tile) => GetMapColor(tile.IsLava ? (int)TileType.Lava : tile.Water > 0 ? (int)TileType.Water : tile.TileId);

        private static Color GetMapColor(int id) => MapColors.GetValueOrDefault((TileType)id, Color.LightGray);

        /// <summary>Saves the blocks of a map that is being generated. The ones that are missing are white.</summary>
        /// <param name="tiles">By their global id.</param>
        public static void SaveTilesAsImage(CollisionTile[] tiles, int width, int height, string fileName)
        {
            SaveAsPng(width, height, (x, y) => tiles[y * width + x] is CollisionTile tile ? GetMapColor(tile) : Color.White, fileName);
        }

        /// <summary>Saves the blocks of the chunks, by their id. The ones that are missing are white.</summary>
        public static void SaveChunkDictionaryAsImage(Dictionary<int, Chunk> chunkDict, int width, int height, string fileName)
        {
            var tiles = new CollisionTile[width * height];
            foreach (var chunk in chunkDict.Values)
            {
                foreach (var tile in chunk.Tiles)
                {
                    if (tile != null) tiles[tile.GlobalId] = tile;
                }
            }
            SaveTilesAsImage(tiles, width, height, fileName);
        }

        /// <param name="matrix">Ids of blocks, by column and row.</param>
        public static void SaveMatrixAsImage(int[,] matrix, string fileName)
        {
            SaveAsPng(matrix.GetLength(0), matrix.GetLength(1), (x, y) => GetMapColor(matrix[x, y]), fileName);
        }

        /// <param name="getColor">Gives the color of a pixel by its column and row. The alpha is ignored.</param>
        public static void SaveAsPng(int width, int height, Func<int, int, Color> getColor, string fileName)
        {
            string folder = Path.GetDirectoryName(fileName);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);

            using var file = File.Create(fileName);
            file.Write(new byte[] { 0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A });

            var header = new byte[13];
            BinaryPrimitives.WriteInt32BigEndian(header, width);
            BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
            header[8] = 8; // bits per channel
            header[9] = 2; // red, green and blue
            WriteChunk(file, "IHDR", header);

            using var pixels = new MemoryStream();
            using (var compressed = new ZLibStream(pixels, CompressionLevel.Fastest, leaveOpen: true))
            {
                // The first byte of each row is its filter: 0 is none
                var row = new byte[1 + width * 3];
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        var color = getColor(x, y);
                        row[1 + x * 3] = color.R;
                        row[2 + x * 3] = color.G;
                        row[3 + x * 3] = color.B;
                    }
                    compressed.Write(row);
                }
            }
            WriteChunk(file, "IDAT", pixels.ToArray());
            WriteChunk(file, "IEND", Array.Empty<byte>());
        }

        /// <summary>A part of a PNG file: its length, its name, the data, and a checksum of the last two.</summary>
        private static void WriteChunk(Stream file, string name, byte[] data)
        {
            var number = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            file.Write(number);

            var nameBytes = Encoding.ASCII.GetBytes(name);
            file.Write(nameBytes);
            file.Write(data);

            BinaryPrimitives.WriteUInt32BigEndian(number, ~UpdateCrc(UpdateCrc(uint.MaxValue, nameBytes), data));
            file.Write(number);
        }

        private static uint UpdateCrc(uint crc, byte[] data)
        {
            foreach (byte value in data)
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++) crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320 : crc >> 1;
            }
            return crc;
        }
    }
}
