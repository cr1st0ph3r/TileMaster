using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>
    /// What the player has seen of the world, one byte for each tile. Tiles are revealed when they are on screen with some
    /// light on them, so a dark cave stays black until the player lights it. A revealed tile keeps the look it had when it was last seen.
    /// </summary>
    public class ExploredMap
    {
        private const byte Unexplored = 0;
        private const byte Sky = 1;
        // Added to the id of a tile, depending on whether it is a block or the wall behind an open tile
        private const byte FirstBlock = 2;
        private const byte FirstWall = 129;

        /// <summary>The least light, from 0 to 255, that reveals a tile. The night sky gives more than this.</summary>
        public const int MinLight = 24;

        /// <summary>Brightness of the walls relative to the blocks of the same kind.</summary>
        private const float WallBrightness = 0.45f;

        private static readonly Color SkyColor = new Color(120, 190, 225);

        private static readonly Dictionary<TileType, Color> BlockColors = new Dictionary<TileType, Color>
        {
            [TileType.Dirt] = new Color(122, 86, 59),
            [TileType.Stone] = new Color(122, 121, 121),
            [TileType.DirtWithGrass] = new Color(92, 172, 40),
            [TileType.Granite] = new Color(155, 110, 103),
            [TileType.TreeTrunk] = new Color(147, 95, 66),
            [TileType.TreeLeaf] = new Color(62, 120, 48),
            [TileType.TallGrass] = new Color(75, 181, 38),
            [TileType.Water] = new Color(30, 100, 215),
            [TileType.Stalactite] = new Color(140, 139, 139),
            [TileType.Stalagmite] = new Color(140, 139, 139),
            [TileType.StoneBrick] = new Color(98, 98, 106),
            [TileType.Sapling] = new Color(63, 99, 44),
            [TileType.RedMoss] = new Color(178, 50, 50),
            [TileType.GreenMoss] = new Color(110, 140, 40),
            [TileType.PurpleMoss] = new Color(130, 60, 160),
            [TileType.TealMoss] = new Color(40, 150, 140),
            [TileType.BlueMoss] = new Color(50, 80, 180),
            [TileType.LavaMoss] = new Color(225, 85, 30),
            [TileType.WoodenPlatform] = new Color(170, 118, 72),
            [TileType.WoodenBlock] = new Color(159, 106, 61),
            [TileType.Lava] = new Color(250, 120, 20),
            [TileType.IronOre] = new Color(190, 135, 110),
            [TileType.CopperOre] = new Color(80, 160, 135),
            [TileType.TinOre] = new Color(205, 207, 195),
            [TileType.Sand] = new Color(216, 189, 122),
            [TileType.Cactus] = new Color(74, 138, 62),
            [TileType.Sandstone] = new Color(168, 134, 80),
            [TileType.SandstoneBrick] = new Color(186, 146, 84),
            [TileType.IpeTrunk] = new Color(130, 90, 75),
            [TileType.YellowIpeBlossom] = new Color(240, 200, 40),
            [TileType.PinkIpeBlossom] = new Color(235, 120, 175),
            [TileType.PurpleIpeBlossom] = new Color(165, 95, 205),
            [TileType.WhiteIpeBlossom] = new Color(230, 228, 240),
            [TileType.YellowIpeSapling] = new Color(63, 99, 44),
            [TileType.PinkIpeSapling] = new Color(63, 99, 44),
            [TileType.PurpleIpeSapling] = new Color(63, 99, 44),
            [TileType.WhiteIpeSapling] = new Color(63, 99, 44),
            [TileType.Snow] = new Color(232, 240, 248),
            [TileType.Ice] = new Color(138, 192, 228),
            [TileType.SnowyPineLeaf] = new Color(150, 184, 184),
            [TileType.RoofTiles] = new Color(160, 68, 49),
            [TileType.SlateTiles] = new Color(76, 91, 114),
            [TileType.Plaster] = new Color(226, 212, 184),
            [TileType.TimberBeam] = new Color(86, 57, 40),
            [TileType.Clay] = new Color(177, 112, 83),
            [TileType.Mud] = new Color(76, 56, 48),
            [TileType.ClayBrick] = new Color(174, 106, 84),
            [TileType.MudBrick] = new Color(118, 90, 68),
            [TileType.Rope] = new Color(158, 138, 74),
            [TileType.Cobweb] = new Color(186, 188, 198),
            [TileType.Glass] = new Color(186, 224, 234),
            [TileType.FungalGrass] = new Color(72, 208, 150),
            [TileType.TallFungalGrass] = new Color(110, 226, 170),
            [TileType.DarkForestGrass] = new Color(140, 208, 30),
            [TileType.TallDarkForestGrass] = new Color(168, 226, 60),
            [TileType.Vine] = new Color(66, 124, 34),
            [TileType.FungalTrunk] = new Color(196, 200, 176),
            [TileType.FungalCap] = new Color(44, 168, 140),
            [TileType.FungalSapling] = new Color(110, 226, 170),
            [TileType.Sunpetal] = new Color(250, 178, 34),
            [TileType.SunpetalSprout] = new Color(62, 150, 48),
            [TileType.Paleroot] = new Color(200, 208, 240),
            [TileType.PalerootSprout] = new Color(144, 152, 204),
            [TileType.Emberbloom] = new Color(255, 98, 64),
            [TileType.EmberbloomSprout] = new Color(132, 58, 112),
            [TileType.BorealTrunk] = new Color(92, 66, 54),
            [TileType.PalmTrunk] = new Color(168, 130, 86),
            [TileType.BorealWoodBlock] = new Color(82, 58, 48),
            [TileType.PalmWoodBlock] = new Color(196, 150, 90),
            [TileType.IpeWoodBlock] = new Color(226, 203, 162),
            [TileType.MossyRocks] = new Color(112, 140, 92),
            [TileType.DeadWood] = new Color(130, 86, 56),
            [TileType.Rubble] = new Color(140, 139, 139),
            [TileType.GraniteRubble] = new Color(170, 124, 116),
            [TileType.Bones] = new Color(220, 207, 174),
            [TileType.SandstoneRocks] = new Color(203, 154, 85),
            [TileType.IceRocks] = new Color(162, 211, 238),
            [TileType.Crystals] = new Color(79, 134, 238),
            [TileType.MinerRelics] = new Color(135, 89, 44),
            [TileType.FungalRocks] = new Color(84, 120, 100),
            [TileType.VoidDirt] = new Color(48, 36, 62),
            [TileType.VoidStone] = new Color(92, 92, 128),
            [TileType.VoidGranite] = new Color(80, 44, 98),
            [TileType.VoidOre] = new Color(214, 84, 196),
            [TileType.VoidGrass] = new Color(112, 72, 176),
            [TileType.TallVoidGrass] = new Color(134, 92, 200),
            [TileType.VoidTrunk] = new Color(54, 42, 74),
            [TileType.VoidLeaf] = new Color(66, 42, 104),
            [TileType.VoidWoodBlock] = new Color(62, 50, 84),
            [TileType.Quartz] = new Color(210, 218, 232),
            [TileType.Amethyst] = new Color(142, 88, 200),
            [TileType.Citrine] = new Color(226, 162, 52),
            [TileType.CrystalTrunk] = new Color(150, 146, 180),
            [TileType.QuartzCrystal] = new Color(232, 240, 252),
            [TileType.AmethystCrystal] = new Color(196, 142, 244),
            [TileType.CitrineCrystal] = new Color(250, 206, 104),
            [TileType.CrystalSapling] = new Color(214, 222, 242),
            [TileType.QuartzWoodBlock] = new Color(178, 174, 204),
            [TileType.Ash] = new Color(92, 80, 76),
            [TileType.Basalt] = new Color(56, 48, 52),
            [TileType.AshGrass] = new Color(206, 84, 32),
            [TileType.TallAshGrass] = new Color(232, 128, 52),
            [TileType.AshTrunk] = new Color(66, 46, 42),
            [TileType.AshLeaf] = new Color(222, 96, 34),
            [TileType.AshWoodBlock] = new Color(118, 107, 103),
            [TileType.BasaltBrick] = new Color(96, 44, 36),
            [TileType.DungeonBrick] = new Color(44, 78, 92),
            [TileType.RubyOre] = new Color(216, 40, 56),
            [TileType.EmeraldOre] = new Color(48, 186, 84),
            [TileType.SapphireOre] = new Color(52, 110, 220),
            // Like stone, or the map would give the traps away
            [TileType.PressurePlate] = new Color(122, 121, 121),
            [TileType.DartTrap] = new Color(122, 121, 121),
            [TileType.PiercingDartTrap] = new Color(122, 121, 121),
            [TileType.BoulderTrap] = new Color(122, 121, 121),
            [TileType.ExplosiveTrap] = new Color(122, 121, 121)
        };

        /// <summary>The color of every possible cell.</summary>
        private static readonly Color[] CellColors = BuildCellColors();

        private byte[] _cells = Array.Empty<byte>();

        public int Width { get; private set; }
        public int Height { get; private set; }

        /// <summary>The tiles that changed since the last <see cref="TakeChanges"/>. Empty if none did.</summary>
        private Rectangle _changes;

        /// <summary>Starts over, for a world of some size in tiles.</summary>
        /// <param name="saved">What <see cref="GetSaveData"/> returned. Nothing is explored without it, or if it is from a world of another size.</param>
        public void Reset(int width, int height, byte[] saved = null)
        {
            int size = width * height;
            _cells = saved != null && saved.Length == size ? saved : new byte[size];
            Width = width;
            Height = height;
            _changes = new Rectangle(0, 0, Width, Height);
        }

        public byte[] GetSaveData() => _cells;

        public bool IsExplored(int x, int y) => _cells[y * Width + x] != Unexplored;

        /// <summary>Black for the tiles that are not explored.</summary>
        public Color GetColor(int x, int y) => CellColors[_cells[y * Width + x]];

        /// <summary>Whether a kind of tile has a color of its own. The others are shown in magenta.</summary>
        public static bool HasColor(TileType type) => BlockColors.ContainsKey(type);

        /// <summary>Reveals the lit tiles of an area, and updates those that were already explored.</summary>
        /// <param name="area">In tile coordinates, inside the map.</param>
        public void Reveal(Map map, Rectangle area)
        {
            for (int y = area.Top; y < area.Bottom; y++)
            {
                for (int x = area.Left; x < area.Right; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null) continue; // not loaded yet

                    var wall = map.GetBackgroundTileAt(x, y);
                    // The background gets more light than the blocks, but can only be seen where there is none in front
                    if (!IsLit(tile) && (tile.IsSolid || map.IsClosedSecretDoor(tile) || wall == null || !IsLit(wall))) continue;

                    // A secret door stays one on the map
                    byte cell = map.IsClosedSecretDoor(tile) ? (byte)(FirstBlock + (int)TileType.DungeonBrick) : GetCell(tile, wall, map.IsBelowSky(y));
                    int i = y * Width + x;
                    if (_cells[i] == cell) continue;

                    _cells[i] = cell;
                    var changed = new Rectangle(x, y, 1, 1);
                    _changes = _changes.IsEmpty ? changed : Rectangle.Union(_changes, changed);
                }
            }
        }

        /// <summary>The area that has to be drawn again, which is then forgotten.</summary>
        public Rectangle TakeChanges()
        {
            var changes = _changes;
            _changes = Rectangle.Empty;
            return changes;
        }

        /// <summary>False also for tiles of newly loaded chunks that no lighting pass has reached yet.</summary>
        private static bool IsLit(Tile tile) =>
            tile.ColorFilter is Color light && Math.Max(light.R, Math.Max(light.G, light.B)) >= MinLight;

        /// <param name="belowSky">A missing wall is shown as one of dirt instead of as sky.</param>
        private static byte GetCell(CollisionTile tile, BackgroundTile wall, bool belowSky)
        {
            if (tile.TileId != (int)TileType.Air) return (byte)(FirstBlock + tile.TileId);
            if (tile.IsSubmerged) return (byte)(FirstBlock + (int)(tile.IsLava ? TileType.Lava : TileType.Water));
            if (wall != null && wall.TileId != (int)TileType.Air) return (byte)(FirstWall + wall.TileId);
            return belowSky ? (byte)(FirstWall + (int)TileType.Dirt) : Sky;
        }

        private static Color[] BuildCellColors()
        {
            var colors = new Color[256];
            Array.Fill(colors, Color.Magenta);
            colors[Unexplored] = Color.Black;
            colors[Sky] = SkyColor;
            foreach (var (type, color) in BlockColors)
            {
                colors[FirstBlock + (int)type] = color;
                colors[FirstWall + (int)type] = new Color(color.ToVector3() * WallBrightness);
            }
            return colors;
        }
    }
}
