using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>
    /// Hides the straight line between two kinds of ground: the softer one spills over the edge of the harder one.
    /// </summary>
    /// <remarks>
    /// The ragged edges are drawn at startup and appended to the atlas, like the tiles of <see cref="MossAutotile"/>.
    /// A tile keeps the index of its edge (<see cref="BaseTile.BlendIndex"/>), which is only computed when the tile or one
    /// next to it changes. Drawing it takes one more sprite from the same atlas, and only for the tiles at a border.
    /// Stone and granite have their faces of rock in the same places, so between them the edge follows the faces instead:
    /// those that cross the side are whole, and of stone with a few grains of granite.
    /// </remarks>
    public static class BlendAutotile
    {
        /// <summary>The materials that spill, from the weakest to the strongest. Each one covers those before it, and granite.</summary>
        private static readonly string[] Textures = { "Stone1", "Ice1", "Clay1", "Dirt1", "Mud1", "Sandstone1", "Sand1", "Snow1", "VoidStone1", "VoidDirt1", "Basalt1", "Ash1" };

        // Key: bits 0-3 sides with the other material (up, right, down, left), bits 4-7 diagonals (up-right, down-right,
        // down-left, up-left). A diagonal is only set when both sides next to it are not.
        private const int KeyBits = 8;
        private const int Variants = 3;
        /// <summary>How far the solid part of the edge can reach into the tile, in pixels.</summary>
        private const int MaxDepth = 4;
        /// <summary>Loose grains get this much further, in pixels.</summary>
        private const int GrainDepth = 2;
        /// <summary>Position in <see cref="Textures"/> of the stone, which only spills over granite.</summary>
        private const int StoneMaterial = 0;

        private static readonly Point[] Sides = { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };
        private static readonly Point[] Diagonals = { new Point(1, -1), new Point(1, 1), new Point(-1, 1), new Point(-1, -1) };

        /// <summary>Position of each key among those that can happen, or -1.</summary>
        private static readonly int[] KeyPositions = new int[1 << KeyBits];
        private static readonly int KeyCount = FindKeys();

        /// <summary>By <see cref="TileType"/>. 0 for what doesn't blend, 1 for granite, and from 2 the <see cref="Textures"/>.</summary>
        private static readonly byte[] Ranks = CreateRanks();

        private static int atlasOriginY;
        private static int tilesPerRow = 25;

        private static int FindKeys()
        {
            int count = 0;
            for (int key = 0; key < KeyPositions.Length; key++)
            {
                bool possible = key != 0;
                for (int i = 0; i < 4; i++)
                {
                    if ((key & 16 << i) != 0 && (key & (1 << i | 1 << (i + 1) % 4)) != 0) possible = false;
                }
                KeyPositions[key] = possible ? count++ : -1;
            }
            return count;
        }

        private static byte[] CreateRanks()
        {
            var ranks = new byte[256];
            ranks[(int)TileType.Granite] = ranks[(int)TileType.VoidGranite] = 1;
            // These are drawn with stone around them, so nothing is needed between them
            ranks[(int)TileType.Stone] = ranks[(int)TileType.IronOre] = ranks[(int)TileType.CopperOre] = ranks[(int)TileType.TinOre] = 2;
            ranks[(int)TileType.RubyOre] = ranks[(int)TileType.EmeraldOre] = ranks[(int)TileType.SapphireOre] = 2;
            foreach (var moss in Manager.MossManager.Types) ranks[(int)moss] = 2;
            ranks[(int)TileType.Ice] = 3;
            ranks[(int)TileType.Clay] = 4;
            ranks[(int)TileType.Dirt] = ranks[(int)TileType.DirtWithGrass] = 5;
            ranks[(int)TileType.Mud] = ranks[(int)TileType.FungalGrass] = ranks[(int)TileType.DarkForestGrass] = 6;
            ranks[(int)TileType.Sandstone] = 7;
            ranks[(int)TileType.Sand] = 8;
            ranks[(int)TileType.Snow] = 9;
            // The void creeps over everything around it
            ranks[(int)TileType.VoidStone] = ranks[(int)TileType.VoidOre] = 10;
            ranks[(int)TileType.VoidDirt] = ranks[(int)TileType.VoidGrass] = 11;
            // And so does the underworld
            ranks[(int)TileType.Basalt] = 12;
            ranks[(int)TileType.Ash] = ranks[(int)TileType.AshGrass] = 13;
            return ranks;
        }

        #region Choosing the edge
        /// <summary>Updates the edge of a tile from its neighbours.</summary>
        public static void Apply(Map map, Tile tile)
        {
            if (tile != null) tile.BlendIndex = ComputeIndex(map, tile);
        }

        private static ushort ComputeIndex(Map map, Tile tile)
        {
            int own = Ranks[tile.TileId];
            // Nothing covers the strongest one. The edge would also fill the open half of a slope
            if (own == 0 || own == Textures.Length + 1 || tile.IsSlope) return 0;

            Span<int> sides = stackalloc int[4];
            int strongest = own;
            for (int i = 0; i < 4; i++)
            {
                sides[i] = GetRank(map.GetTileAt(tile.X + Sides[i].X, tile.Y + Sides[i].Y), i);
                strongest = Math.Max(strongest, sides[i]);
            }

            Span<int> corners = stackalloc int[4];
            for (int i = 0; i < 4; i++)
            {
                // A corner only joins the edges of the two tiles next to it, so both must be there and not cover it themselves
                int first = sides[i], second = sides[(i + 1) % 4];
                if (first == 0 || second == 0) continue;
                int rank = GetRank(map.GetTileAt(tile.X + Diagonals[i].X, tile.Y + Diagonals[i].Y), -1);
                if (rank <= first || rank <= second) continue;
                corners[i] = rank;
                strongest = Math.Max(strongest, rank);
            }
            if (strongest == own) return 0;

            // With several materials around, only the strongest one shows
            int key = 0;
            for (int i = 0; i < 4; i++)
            {
                if (sides[i] == strongest) key |= 1 << i;
                if (corners[i] == strongest) key |= 16 << i;
            }
            return GetIndex(strongest - 2, key, Hash(tile.X, tile.Y) % Variants);
        }

        /// <param name="side">Where the tile is, as a position in <see cref="Sides"/>, or -1 for a diagonal.</param>
        /// <returns>0 also for slopes, unless they fill the whole side.</returns>
        private static int GetRank(Tile tile, int side)
        {
            if (tile == null) return 0;
            if (tile.IsSlope)
            {
                // Rotation 0 (/) fills its right (1) and bottom (2), and each turn moves them clockwise
                int facing = (side + 2) % 4;
                if (side < 0 || (facing != (1 + tile.SlopeRotation) % 4 && facing != (2 + tile.SlopeRotation) % 4)) return 0;
            }
            return Ranks[tile.TileId];
        }

        private static ushort GetIndex(int material, int key, int variant) =>
            (ushort)(1 + (material * KeyCount + KeyPositions[key]) * Variants + variant);

        /// <summary>The part of the atlas with an edge.</summary>
        /// <param name="blendIndex">See <see cref="BaseTile.BlendIndex"/>. Not 0.</param>
        public static Rectangle GetRectangle(int blendIndex)
        {
            int size = Global.TileSize;
            int position = blendIndex - 1;
            return new Rectangle(position % tilesPerRow * size, atlasOriginY + position / tilesPerRow * size, size, size);
        }
        #endregion

        #region Drawing the edges
        /// <summary>Appends every edge below an atlas. What the edges don't cover is transparent.</summary>
        public static Color[] ComposeAtlas(Color[] source, int width, int sourceHeight, out int height)
        {
            int size = Global.TileSize;
            tilesPerRow = width / size;
            atlasOriginY = sourceHeight;
            height = GetRectangle(Textures.Length * KeyCount * Variants).Bottom;

            var result = new Color[width * height];
            Array.Copy(source, result, width * sourceHeight);

            var faces = Global.AtlasMap["StoneFaces"].Rectangle;
            for (int material = 0; material < Textures.Length; material++)
            {
                var texture = Global.AtlasMap[Textures[material]].Rectangle;
                for (int key = 0; key < KeyPositions.Length; key++)
                {
                    if (KeyPositions[key] < 0) continue;
                    var covered = material == StoneMaterial ? FindFaces(source, width, faces, key) : null;
                    for (int variant = 0; variant < Variants; variant++)
                    {
                        var target = GetRectangle(GetIndex(material, key, variant));
                        for (int y = 0; y < size; y++)
                            for (int x = 0; x < size; x++)
                                if (covered != null ? covered[y * size + x] && !IsGraniteGrain(variant, x, y) : IsCovered(key, variant, x, y))
                                    result[(target.Y + y) * width + target.X + x] = source[(texture.Y + y) * width + texture.X + x];
                    }
                }
            }
            return result;
        }

        /// <summary>The pixels of the faces of rock that cross the sides and the corners of a key.</summary>
        /// <param name="map">The part of the atlas with a color for each face.</param>
        private static bool[] FindFaces(Color[] source, int width, Rectangle map, int key)
        {
            int size = Global.TileSize;
            int last = size - 1;
            var found = new bool[size * size];
            var pending = new Stack<Point>();

            Color FaceAt(Point p) => source[(map.Y + p.Y) * width + map.X + p.X];
            void Add(Point p)
            {
                if (found[p.Y * size + p.X]) return;
                found[p.Y * size + p.X] = true;
                pending.Push(p);
            }

            for (int i = 0; i < size; i++)
            {
                if ((key & 1) != 0) Add(new Point(i, 0));
                if ((key & 2) != 0) Add(new Point(last, i));
                if ((key & 4) != 0) Add(new Point(i, last));
                if ((key & 8) != 0) Add(new Point(0, i));
            }
            for (int i = 0; i < 4; i++)
            {
                if ((key & 16 << i) != 0) Add(new Point(Diagonals[i].X > 0 ? last : 0, Diagonals[i].Y > 0 ? last : 0));
            }

            // A face that leaves the tile comes back on the other side, but that part belongs to the next tile
            while (pending.TryPop(out var point))
            {
                foreach (var side in Sides)
                {
                    var next = point + side;
                    if (next.X < 0 || next.Y < 0 || next.X > last || next.Y > last) continue;
                    if (FaceAt(next) == FaceAt(point)) Add(next);
                }
            }
            return found;
        }

        /// <summary>Whether the granite shows through the stone at a pixel. Never at the sides, where the plain stone starts.</summary>
        private static bool IsGraniteGrain(int variant, int x, int y)
        {
            int last = Global.TileSize - 1;
            return x > 0 && y > 0 && x < last && y < last && Hash(x + variant * 31, y + 113) % 14 == 0;
        }

        private static bool IsCovered(int key, int variant, int x, int y)
        {
            int last = Global.TileSize - 1;
            bool isGrain = Hash(x + variant * 31, y + 57) % 4 == 0;
            Span<int> distance = stackalloc int[] { y, last - x, last - y, x };
            for (int i = 0; i < 4; i++)
            {
                if ((key & 1 << i) != 0)
                {
                    // The depth changes every two pixels along the side
                    int along = i % 2 == 0 ? x : y;
                    int depth = 1 + Hash(along / 2 + variant * 17, i + 91) % MaxDepth;
                    if (distance[i] < depth || (isGrain && distance[i] < depth + GrainDepth)) return true;
                }
                if ((key & 16 << i) != 0)
                {
                    int reach = distance[i] + distance[(i + 1) % 4];
                    if (reach < MaxDepth - 1 || (isGrain && reach < MaxDepth - 1 + GrainDepth)) return true;
                }
            }
            return false;
        }

        private static int Hash(int a, int b)
        {
            uint h = unchecked((uint)(a * 374761393 + b * 668265263));
            h = unchecked((h ^ h >> 13) * 1274126177);
            return (int)((h ^ h >> 16) & 0x7fffffff);
        }
        #endregion
    }
}
