using System;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>
    /// Picks the texture of trunk and leaf tiles from their neighbours, so a tree is drawn as one shape
    /// instead of a pile of square blocks. The tiles are drawn at startup and appended to the atlas,
    /// like the ones of <see cref="GrassAutotile"/>.
    /// </summary>
    /// <remarks>
    /// Wood is drawn as strokes that join the sides connected to other wood: straight, bent, forked or ending in a tip.
    /// Leaves are split into quadrants; the sides without foliage get a ragged edge and the corners are rounded.
    /// Wood that touches leaves also gets a darker leaf tile behind it (<see cref="Tile.UnderlaySourceRectangle"/>),
    /// which makes branches look like they go into the crown.
    /// Every species has the same shapes, with its own colors for the bark and the leaves or blossoms. The caps of the
    /// fungal trees are different: smooth, with spots on top and gills below, and the stem ends right under them.
    /// So are the crystals: cut straight, in facets, and never in the shade, because they glow.
    /// Everything derives from the tile types, so nothing extra has to be saved.
    /// </remarks>
    public static class TreeAutotile
    {
        /// <summary>A tile's look depends on tiles up to this distance.</summary>
        public const int RefreshRadius = LeafShades - 1;

        /// <summary>Empty pixels at each side of a vertical trunk, which is thinner than its tile.</summary>
        public const int TrunkMargin = 2;

        /// <summary>Empty pixels above and below a horizontal branch.</summary>
        public const int BranchMargin = 4;

        public const string WoodTextureName = "TreeTrunkAuto1";
        public const string LeafTextureName = "TreeLeafAuto1";

        // Wood key: bits 0-3 joined sides (up, right, down, left), bits 4-7 the quadrant between two sides is all wood
        // (up-right, down-right, down-left, up-left), bit 8 standing on the ground. The last four keys are branches
        // that disappear into the leaves above, right, below and left.
        private const int Ground = 256;
        private const int FirstTipKey = 512;
        public const int WoodKeyCount = FirstTipKey + 4;
        // Leaf key: bits 0-3 open sides (same order), bits 4-7 open diagonals.
        public const int LeafKeyCount = 256;
        public const int LeafVariants = 2;
        /// <summary>Leaves get darker with the amount of foliage above them, up to this many steps.</summary>
        public const int LeafShades = 3;
        private const int LeafTileCount = LeafKeyCount * LeafVariants * LeafShades;

        // The tiles of each trunk come first in the atlas, and then those of each kind of leaves, in this order
        private static readonly TileType[] Trunks = { TileType.TreeTrunk, TileType.BorealTrunk, TileType.PalmTrunk, TileType.IpeTrunk, TileType.FungalTrunk, TileType.VoidTrunk, TileType.CrystalTrunk, TileType.AshTrunk };
        private static readonly TileType[] LeafTypes =
        {
            TileType.TreeLeaf, TileType.YellowIpeBlossom, TileType.PinkIpeBlossom, TileType.PurpleIpeBlossom, TileType.WhiteIpeBlossom,
            TileType.SnowyPineLeaf, TileType.FungalCap, TileType.VoidLeaf, TileType.AshLeaf
        };
        /// <summary>After the leaves. They have a single shade, to save room in the atlas.</summary>
        private static readonly TileType[] CrystalTypes = { TileType.QuartzCrystal, TileType.AmethystCrystal, TileType.CitrineCrystal };
        private const int CrystalTileCount = LeafKeyCount * LeafVariants;
        private static readonly int FirstCrystalTile = WoodKeyCount * Trunks.Length + LeafTileCount * LeafTypes.Length;
        private static readonly int TileCount = FirstCrystalTile + CrystalTileCount * CrystalTypes.Length;

        private enum LeafStyle { Leaves, Cap, Crystal }

        private const int Up = 1, Right = 2, Down = 4, Left = 8;

        private static readonly Point[] Sides = { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };
        private static readonly Point[] Diagonals = { new Point(1, -1), new Point(1, 1), new Point(-1, 1), new Point(-1, -1) };

        private static int atlasOriginY;
        private static int tilesPerRow = 25;

        public static Rectangle GetWoodRectangle(TileType trunk, int key) =>
            GetRectangle(Array.IndexOf(Trunks, trunk) * WoodKeyCount + key);

        /// <param name="shade">Ignored for crystals.</param>
        public static Rectangle GetLeafRectangle(TileType leaf, int key, int variant, int shade)
        {
            int crystal = Array.IndexOf(CrystalTypes, leaf);
            if (crystal >= 0) return GetRectangle(FirstCrystalTile + crystal * CrystalTileCount + variant * LeafKeyCount + key);
            return GetRectangle(Trunks.Length * WoodKeyCount + Array.IndexOf(LeafTypes, leaf) * LeafTileCount +
                                (shade * LeafVariants + variant) * LeafKeyCount + key);
        }

        private static Rectangle GetRectangle(int index)
        {
            int size = Global.TileSize;
            return new Rectangle(index % tilesPerRow * size, atlasOriginY + index / tilesPerRow * size, size, size);
        }

        #region Choosing the tile
        /// <summary>Updates the texture of a trunk or leaf tile; clears the leaves behind any other tile.</summary>
        public static void Apply(Map map, Tile tile)
        {
            if (tile == null) return;
            tile.UnderlaySourceRectangle = null;

            if (TreeSpecies.IsTrunk(tile.TileId))
            {
                tile.TextureName = WoodTextureName;
                tile.SourceRectangle = GetWoodRectangle((TileType)tile.TileId, ComputeWoodKey(map, tile.X, tile.Y));
                if (GoesIntoLeaves(map, tile) && FindTouchingLeaf(map, tile.X, tile.Y) is TileType leaf) tile.UnderlaySourceRectangle = LeafRectangleAt(map, tile, leaf);
            }
            else if (TreeSpecies.IsLeaf(tile.TileId))
            {
                tile.TextureName = LeafTextureName;
                tile.SourceRectangle = LeafRectangleAt(map, tile, (TileType)tile.TileId);
            }
        }

        /// <summary>
        /// Whether leaves are drawn behind a piece of wood that touches them. Never behind the stem of a mushroom, and only behind the
        /// tips that hold a crystal: under any other piece the crystal would stick out.
        /// </summary>
        private static bool GoesIntoLeaves(Map map, Tile wood) => (TileType)wood.TileId switch
        {
            TileType.FungalTrunk => false,
            TileType.CrystalTrunk => IsLeaf(map, wood.X, wood.Y - 1) && (IsLeaf(map, wood.X - 1, wood.Y) || IsLeaf(map, wood.X + 1, wood.Y)),
            _ => true
        };

        private static Rectangle LeafRectangleAt(Map map, Tile tile, TileType leaf)
        {
            // stable per position, so a crown does not change its look when it is refreshed
            uint hash = unchecked((uint)(tile.X * 73856093) ^ (uint)(tile.Y * 19349663));
            hash ^= hash >> 13;
            int shade = 0;
            while (shade < LeafShades - 1 && IsFoliage(map, tile.X, tile.Y - shade - 1)) shade++;
            // Snow also lies in the middle of the crown, where the leaves would be dark
            if (leaf == TileType.SnowyPineLeaf) shade = (hash >> 8) % 5 < 2 ? 0 : Math.Min(shade, 1);
            return GetLeafRectangle(leaf, ComputeLeafKey(map, tile.X, tile.Y), (int)(hash % LeafVariants), shade);
        }

        public static int ComputeWoodKey(Map map, int x, int y)
        {
            int joined = 0, leafSides = 0, count = 0;
            bool isStem = map.GetTileAt(x, y)?.TileId == (int)TileType.FungalTrunk;
            bool onGround = false;
            for (int i = 0; i < 4; i++)
            {
                var neighbour = map.GetTileAt(x + Sides[i].X, y + Sides[i].Y);
                if (neighbour == null) continue;
                bool ground = Sides[i].Y > 0 && neighbour.IsSolid;
                bool underCap = isStem && Sides[i].Y < 0 && neighbour.TileId == (int)TileType.FungalCap;
                if (TreeSpecies.IsTrunk(neighbour.TileId) || ground || underCap)
                {
                    joined |= 1 << i;
                    count++;
                    onGround |= ground;
                }
                else if (TreeSpecies.IsLeaf(neighbour.TileId))
                {
                    leafSides |= 1 << i;
                }
            }

            if (count == 0) return Up | Down; // a single block looks like a piece of trunk
            if (count == 1)
            {
                // the end of a branch runs into the leaves on its other side
                for (int i = 0; i < 4; i++)
                {
                    int opposite = (i + 2) % 4;
                    if (joined == 1 << opposite && (leafSides & 1 << i) != 0) return FirstTipKey + i;
                }
            }

            int key = joined | (onGround ? Ground : 0);
            for (int i = 0; i < 4; i++)
            {
                int next = (i + 1) % 4;
                bool bothSides = (joined & 1 << i) != 0 && (joined & 1 << next) != 0;
                if (bothSides && IsWood(map, x + Sides[i].X, y + Sides[i].Y) &&
                    IsWood(map, x + Sides[next].X, y + Sides[next].Y) &&
                    IsWood(map, x + Diagonals[i].X, y + Diagonals[i].Y))
                {
                    key |= 16 << i;
                }
                // two trunk tiles side by side on the ground
                else if (bothSides && (i == 1 || i == 2) && IsWood(map, x + (i == 1 ? 1 : -1), y) &&
                         IsWood(map, x, y - 1) && IsWood(map, x + (i == 1 ? 1 : -1), y - 1))
                {
                    key |= 16 << i;
                }
            }
            return key;
        }

        public static int ComputeLeafKey(Map map, int x, int y)
        {
            int key = 0;
            for (int i = 0; i < 4; i++)
            {
                if (IsOpen(map, x + Sides[i].X, y + Sides[i].Y)) key |= 1 << i;
                if (IsOpen(map, x + Diagonals[i].X, y + Diagonals[i].Y)) key |= 16 << i;
            }
            return key;
        }

        /// <summary>Whether a tile is wood that goes on to both sides but not down, which is drawn as a horizontal branch.</summary>
        public static bool IsHorizontalBranch(Map map, int x, int y) =>
            IsWood(map, x, y) && IsWood(map, x - 1, y) && IsWood(map, x + 1, y) && !IsWood(map, x, y + 1);

        private static bool IsWood(Map map, int x, int y) => TreeSpecies.IsTrunk(map.GetTileAt(x, y)?.TileId);

        private static bool IsLeaf(Map map, int x, int y) => TreeSpecies.IsLeaf(map.GetTileAt(x, y)?.TileId);

        /// <summary>The leaves or blossoms next to a position, the ones above first, or null if there are none.</summary>
        private static TileType? FindTouchingLeaf(Map map, int x, int y)
        {
            foreach (var side in Sides)
            {
                int? id = map.GetTileAt(x + side.X, y + side.Y)?.TileId;
                if (TreeSpecies.IsLeaf(id)) return (TileType)id.Value;
            }
            return null;
        }

        /// <summary>Whether leaves are drawn at a position: a leaf tile, or wood touching one.</summary>
        private static bool IsFoliage(Map map, int x, int y) =>
            IsLeaf(map, x, y) || (IsWood(map, x, y) && map.GetTileAt(x, y).TileId != (int)TileType.FungalTrunk && Sides.Any(s => IsLeaf(map, x + s.X, y + s.Y)));

        /// <summary>Whether a crown ends towards this position. Blocks and chunks that are not loaded count as covered.</summary>
        private static bool IsOpen(Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            return tile != null && !tile.IsSolid && !IsFoliage(map, x, y);
        }
        #endregion

        #region Drawing the tiles
        /// <summary>
        /// Appends every wood and leaf tile below an atlas. The colors of the common trees come from the TreeTrunk1 and TreeLeaf1 tiles.
        /// </summary>
        public static Color[] ComposeAtlas(Color[] source, int width, int sourceHeight, out int height)
        {
            int size = Global.TileSize;
            tilesPerRow = width / size;
            atlasOriginY = sourceHeight;
            height = sourceHeight + (TileCount + tilesPerRow - 1) / tilesPerRow * size;

            var result = new Color[width * height];
            Array.Copy(source, result, width * sourceHeight);

            void Write(Rectangle target, Color[] pixels)
            {
                for (int y = 0; y < size; y++)
                    Array.Copy(pixels, y * size, result, (target.Y + y) * width + target.X, size);
            }

            foreach (var trunk in Trunks)
            {
                var bark = trunk switch
                {
                    TileType.BorealTrunk => new Color(96, 68, 56),
                    TileType.PalmTrunk => new Color(172, 134, 88),
                    TileType.IpeTrunk => new Color(122, 104, 92),
                    TileType.FungalTrunk => new Color(198, 202, 178),
                    TileType.VoidTrunk => new Color(52, 42, 70),
                    TileType.CrystalTrunk => new Color(164, 160, 194),
                    TileType.AshTrunk => new Color(78, 58, 54),
                    _ => Average(ReadTile(source, width, "TreeTrunk1"))
                };
                for (int key = 0; key < WoodKeyCount; key++) Write(GetWoodRectangle(trunk, key), DrawWood(key, bark));
            }

            var palettes = LeafTypes.Select(leaf => GetPalette(leaf) ?? LeafPalette(ReadTile(source, width, "TreeLeaf1"))).ToArray();
            for (int shade = 0; shade < LeafShades; shade++)
            {
                for (int variant = 0; variant < LeafVariants; variant++)
                {
                    var texture = DrawLeafTexture(variant, shade);
                    var capTexture = DrawCapTexture(variant, shade);
                    for (int key = 0; key < LeafKeyCount; key++)
                    {
                        var leafTones = DrawLeaves(key, variant, texture);
                        var capTones = DrawLeaves(key, variant, capTexture, LeafStyle.Cap);
                        for (int i = 0; i < LeafTypes.Length; i++)
                        {
                            var pixels = Array.ConvertAll(LeafTypes[i] == TileType.FungalCap ? capTones : leafTones, tone => tone < 0 ? Color.Transparent : palettes[i][tone]);
                            Write(GetLeafRectangle(LeafTypes[i], key, variant, shade), pixels);
                        }
                    }
                }
            }

            var crystalPalettes = Array.ConvertAll(CrystalTypes, GetPalette);
            for (int variant = 0; variant < LeafVariants; variant++)
            {
                for (int key = 0; key < LeafKeyCount; key++)
                {
                    var tones = DrawLeaves(key, variant, DrawCrystalTexture(key, variant), LeafStyle.Crystal);
                    for (int i = 0; i < CrystalTypes.Length; i++)
                    {
                        Write(GetLeafRectangle(CrystalTypes[i], key, variant, 0), Array.ConvertAll(tones, tone => tone < 0 ? Color.Transparent : crystalPalettes[i][tone]));
                    }
                }
            }
            return result;
        }

        private static Color[] ReadTile(Color[] atlas, int width, string name)
        {
            int size = Global.TileSize;
            var r = Global.AtlasMap[name].Rectangle;
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++) Array.Copy(atlas, (r.Y + y) * width + r.X, pixels, y * size, size);
            return pixels;
        }

        private static Color[] DrawWood(int key, Color baseColor)
        {
            int size = Global.TileSize;

            int tip = key - FirstTipKey;
            int shape = tip < 0 ? key : 1 << tip | 1 << (tip + 2) % 4;
            int sides = shape & 15;

            // signed distance to the edge of the wood in pixels, positive inside
            var depth = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    depth[y * size + x] = WoodDepth(shape, x + 0.5f, y + 0.5f);

            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = depth[y * size + x];
                    if (d <= 0) continue;

                    // ragged end below the leaves that cover the tip
                    int fromTip = tip switch { 0 => y, 1 => size - 1 - x, 2 => size - 1 - y, 3 => x, _ => size };
                    if (fromTip < 2 + EdgeProfiles[0][tip % 2 == 0 ? x : y]) continue;

                    // light comes from the top left
                    float towardsLight = depth[Math.Max(y - 1, 0) * size + Math.Max(x - 1, 0)];
                    float shade = 1f;
                    if (d <= 1f) shade = 0.48f;
                    else if (d < 3.2f) shade = towardsLight < d - 0.3f ? 1.25f : towardsLight > d + 0.3f ? 0.74f : 1f;

                    // grain along the wood: short streaks, horizontal on horizontal branches
                    bool horizontal = sides == (Left | Right);
                    int alongGrain = horizontal ? x : y, acrossGrain = horizontal ? y : x;
                    int streak = (alongGrain + acrossGrain * 7 % 16) % 16 / 5;
                    float grain = (Hash(acrossGrain, streak) % 5) switch { 0 => 0.8f, 1 => 0.9f, 2 => 1.08f, _ => 1f };
                    pixels[y * size + x] = Scale(baseColor, shade * (d <= 1f ? 1f : grain));
                }
            }
            return pixels;
        }

        private static float WoodDepth(int key, float x, float y)
        {
            const float Center = 8f;
            const float ThickRadius = Center - TrunkMargin;    // vertical wood
            const float ThinRadius = Center - BranchMargin;     // horizontal wood
            const float DiagonalRadius = 4.4f;
            int sides = key & 15;

            // a quadrant surrounded by wood is solid
            if ((key & 16) != 0 && x >= Center && y <= Center) return 8f;
            if ((key & 32) != 0 && x >= Center && y >= Center) return 8f;
            if ((key & 64) != 0 && x <= Center && y >= Center) return 8f;
            if ((key & 128) != 0 && x <= Center && y <= Center) return 8f;

            // Two perpendicular sides: a straight line between the middles of both.
            // In a staircase these lines join into one slanted branch.
            if (sides == (Up | Right) || sides == (Right | Down) || sides == (Down | Left) || sides == (Left | Up))
            {
                float dx = (sides & Right) != 0 ? 16f - x : x;
                float dy = (sides & Down) != 0 ? 16f - y : y;
                return DiagonalRadius - MathF.Abs(dx + dy - Center) / MathF.Sqrt(2f);
            }

            float best = float.MinValue;
            for (int i = 0; i < 4; i++)
            {
                if ((sides & 1 << i) == 0) continue;
                float along = (x - Center) * Sides[i].X + (y - Center) * Sides[i].Y;
                float across = Sides[i].X == 0 ? MathF.Abs(x - Center) : MathF.Abs(y - Center);
                float radius = Sides[i].X == 0 ? ThickRadius : ThinRadius;
                // the foot of a trunk widens towards the ground
                if (i == 2 && (key & Ground) != 0 && y > 9f) radius += (y - 9f) * (y - 9f) * 0.07f;
                float distance = along < 0 ? MathF.Sqrt(along * along + across * across) : across;
                float inside = radius - distance;
                // a trunk ending in side branches stops flush with them
                if (along < 0 && Sides[i].X == 0 && (sides & (Left | Right)) != 0)
                    inside = Math.Min(radius - across, ThinRadius + along);
                best = Math.Max(best, inside);
            }
            return best;
        }

        // How far the edge of a crown is set back, per pixel along the side. Starts and ends equal so any two tiles match.
        private static readonly int[][] EdgeProfiles =
        {
            new[] { 3, 2, 1, 0, 0, 0, 1, 2, 4, 5, 3, 1, 1, 0, 1, 3 },
            new[] { 3, 1, 1, 0, 1, 3, 4, 2, 1, 0, 0, 0, 1, 1, 2, 3 },
            new[] { 3, 4, 2, 1, 0, 0, 1, 1, 3, 2, 1, 0, 0, 1, 2, 3 }
        };

        /// <summary>The leaves as palette indices, -1 where there are none.</summary>
        private static int[] DrawLeaves(int key, int variant, int[] texture, LeafStyle style = LeafStyle.Leaves)
        {
            int size = Global.TileSize;
            var covered = new bool[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    covered[y * size + x] = IsLeafPixel(key, variant, x, y, style);

            // whether the crown continues at a pixel; outside the tile it continues where the closest pixel does,
            // except across an open side
            bool Continues(int x, int y)
            {
                if (y < 0 && (key & Up) != 0) return false;
                if (x >= size && (key & Right) != 0) return false;
                if (y >= size && (key & Down) != 0) return false;
                if (x < 0 && (key & Left) != 0) return false;
                return covered[Math.Clamp(y, 0, size - 1) * size + Math.Clamp(x, 0, size - 1)];
            }

            var tones = new int[size * size];
            Array.Fill(tones, -1);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    if (!covered[y * size + x]) continue;
                    if (style == LeafStyle.Cap && (key & Down) != 0 && y >= size - GillHeight)
                    {
                        tones[y * size + x] = x % 3 == 0 ? 0 : 1;
                        continue;
                    }
                    int tone = texture[y * size + x];
                    if (style == LeafStyle.Crystal)
                    {
                        // A bright edge towards the light and a dark one on the other side
                        if (!Continues(x - 1, y)) tone = LeafTones - 1;
                        else if (!Continues(x + 1, y) || !Continues(x, y + 1)) tone = 0;
                        else if (!Continues(x, y - 1)) tone = LeafTones - 1;
                        tones[y * size + x] = tone;
                        continue;
                    }
                    if (!Continues(x, y - 1) || !Continues(x, y - 2)) tone += 2;                    // lit from above
                    else if (!Continues(x, y - 4)) tone += 1;
                    if (!Continues(x, y + 1) || !Continues(x, y + 2)) tone -= 2;                    // shaded below
                    else if (!Continues(x, y + 5)) tone -= 1;
                    if (!Continues(x + 1, y)) tone -= 1;
                    tones[y * size + x] = Math.Clamp(tone, 0, LeafTones - 1);
                }
            }
            return tones;
        }

        private static bool IsLeafPixel(int key, int variant, int x, int y, LeafStyle style)
        {
            if (style == LeafStyle.Crystal) return IsCrystalPixel(key, x, y);

            const float CornerRadius = 8f;
            int size = Global.TileSize;
            bool right = x >= size / 2, bottom = y >= size / 2;
            bool openX = (key & (right ? Right : Left)) != 0;
            bool openY = (key & (bottom ? Down : Up)) != 0;
            int diagonal = right ? (bottom ? 32 : 16) : (bottom ? 64 : 128);

            // pixels from the closest vertical and horizontal side
            int fromX = right ? size - 1 - x : x;
            int fromY = bottom ? size - 1 - y : y;
            int insetX = EdgeProfiles[(variant + (right ? 1 : 0)) % EdgeProfiles.Length][y];
            int insetY = EdgeProfiles[(variant + (bottom ? 2 : 0)) % EdgeProfiles.Length][x];

            if (style == LeafStyle.Cap) insetX = insetY = 0; // smooth

            if (openX && openY)
            {
                float dx = CornerRadius - fromX - 0.5f, dy = CornerRadius - fromY - 0.5f;
                float reach = CornerRadius - 0.6f * Math.Min(insetX, insetY);
                return dx * dx + dy * dy <= reach * reach;
            }
            if (openX) return fromX >= insetX;
            if (openY) return fromY >= insetY;
            if ((key & diagonal) != 0) return fromX + fromY >= 3; // inner corner
            return true;
        }

        /// <summary>Overlapping little leaves as palette indices; the texture wraps around the tile.</summary>
        private static int[] DrawLeafTexture(int variant, int shade)
        {
            int size = Global.TileSize;
            var random = new Random(4021 + variant);
            var tones = new int[size * size];
            Array.Fill(tones, 2 - shade / 2);

            // one leaf: light top, darker underside
            string[] leaf = { ".45.", "4554", "3443", ".22." };
            for (int i = 0; i < 36; i++)
            {
                // a jittered grid: spread evenly without visible rows
                int px = (i % 6 * 3 + random.Next(5)) % size;
                int py = (i / 6 * 3 + random.Next(6)) % size;
                // the shade changes gradually from this tile to the one below
                double darkness = Math.Min(shade + py / (double)size, LeafShades - 1) * 1.1;
                int darker = (int)Math.Round(darkness + random.NextDouble() - 0.5);
                for (int y = 0; y < leaf.Length; y++)
                {
                    for (int x = 0; x < leaf[y].Length; x++)
                    {
                        if (leaf[y][x] == '.') continue;
                        tones[(py + y) % size * size + (px + x) % size] = Math.Max(0, leaf[y][x] - '0' - darker);
                    }
                }
            }
            return tones;
        }

        /// <summary>Rows of pixels with gills at the bottom of a cap.</summary>
        private const int GillHeight = 4;

        /// <summary>The top of a cap as palette indices: plain, with round spots, and darker towards the bottom.</summary>
        private static int[] DrawCapTexture(int variant, int shade)
        {
            int size = Global.TileSize;
            var spots = variant == 0 ? new[] { (X: 5f, Y: 6f, Radius: 2.6f), (X: 12.5f, Y: 11.5f, Radius: 1.6f) } : new[] { (X: 10.5f, Y: 7.5f, Radius: 2.2f) };
            var tones = new int[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int tone = shade == 0 ? 3 : 2;
                    foreach (var spot in spots)
                    {
                        float dx = x + 0.5f - spot.X, dy = y + 0.5f - spot.Y;
                        if (dx * dx + dy * dy <= spot.Radius * spot.Radius) tone = LeafTones - 1 - shade / 2;
                    }
                    tones[y * size + x] = tone;
                }
            }
            return tones;
        }

        /// <summary>
        /// The inside of a crystal as palette indices: the facet at its left is lit, the one at its right is dark, and those in
        /// between are broken at a slant.
        /// </summary>
        private static int[] DrawCrystalTexture(int key, int variant)
        {
            int size = Global.TileSize;
            bool left = (key & Left) != 0, right = (key & Right) != 0;
            var tones = new int[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // The breaks go on in the tiles around, whatever their variant
                    int tone = (y * 2 + x) % (size * 2) < size ? 3 : 4;
                    if (left && (!right || x < size / 2)) tone = 5;
                    else if (right && x >= (left ? size * 5 / 8 : size / 4)) tone = 2;
                    tones[y * size + x] = tone;
                }
            }
            if (variant == 0)
            {
                for (int i = 0; i < 5; i++) tones[(11 - i) * size + 5 + i / 2] = LeafTones - 1;
            }
            return tones;
        }

        /// <summary>Whether a pixel is part of a crystal, whose corners are cut along the whole tile, and whose ends are a point.</summary>
        private static bool IsCrystalPixel(int key, int x, int y)
        {
            int last = Global.TileSize - 1;
            bool left = (key & Left) != 0, right = (key & Right) != 0;
            foreach (var (isOpen, depth) in new[] { ((key & Up) != 0, y), ((key & Down) != 0, last - y) })
            {
                if (!isOpen) continue;
                if (left && right)
                {
                    if (Math.Abs(2 * x - last) > depth + 1) return false;
                }
                else if ((left && x + depth < last) || (right && last - x + depth < last)) return false;
            }
            return true;
        }

        private const int LeafTones = 7;

        /// <summary>
        /// <see cref="LeafTones"/> tones around the average color of the leaf tile: bluish shadows and yellowish highlights.
        /// </summary>
        private static Color[] LeafPalette(Color[] leaf)
        {
            var middle = Average(leaf);
            var shadow = new Color(12, 38, 36);
            var highlight = new Color(150, 196, 62);
            return new[]
            {
                Color.Lerp(middle, shadow, 0.75f), Color.Lerp(middle, shadow, 0.5f), Color.Lerp(middle, shadow, 0.25f),
                Color.Lerp(middle, highlight, 0.05f), Color.Lerp(middle, highlight, 0.25f),
                Color.Lerp(middle, highlight, 0.5f), Color.Lerp(middle, highlight, 0.8f)
            };
        }

        /// <summary>
        /// The needles of the snowy pine, from shadow to highlight. The highlights are the snow, which is thickest at the top of each tier.
        /// </summary>
        private static readonly Color[] SnowyPinePalette =
        {
            new Color(14, 40, 44), new Color(22, 58, 56), new Color(36, 82, 72), new Color(96, 138, 134),
            new Color(204, 222, 234), new Color(232, 241, 249), new Color(250, 253, 255)
        };

        /// <summary>The tones of the leaves or blossoms of a tree, from shadow to highlight, or null for those of the common trees.</summary>
        private static Color[] GetPalette(TileType leaf)
        {
            (Color Shadow, Color Middle, Color Highlight) colors;
            switch (leaf)
            {
                case TileType.YellowIpeBlossom: colors = (new Color(122, 70, 14), new Color(238, 178, 22), new Color(255, 236, 108)); break;
                case TileType.PinkIpeBlossom: colors = (new Color(112, 34, 74), new Color(230, 112, 164), new Color(255, 200, 222)); break;
                case TileType.PurpleIpeBlossom: colors = (new Color(62, 22, 88), new Color(158, 68, 176), new Color(224, 150, 232)); break;
                case TileType.WhiteIpeBlossom: colors = (new Color(112, 104, 134), new Color(222, 214, 226), new Color(255, 253, 248)); break;
                case TileType.FungalCap: colors = (new Color(10, 58, 66), new Color(36, 158, 134), new Color(206, 255, 214)); break;
                case TileType.VoidLeaf: colors = (new Color(14, 8, 26), new Color(46, 28, 74), new Color(104, 66, 150)); break;
                case TileType.AshLeaf: colors = (new Color(106, 26, 14), new Color(226, 88, 26), new Color(255, 206, 92)); break;
                case TileType.QuartzCrystal: colors = (new Color(112, 126, 172), new Color(204, 217, 240), new Color(255, 255, 255)); break;
                case TileType.AmethystCrystal: colors = (new Color(74, 34, 126), new Color(164, 104, 222), new Color(242, 222, 255)); break;
                case TileType.CitrineCrystal: colors = (new Color(142, 78, 16), new Color(238, 172, 54), new Color(255, 246, 200)); break;
                case TileType.SnowyPineLeaf: return SnowyPinePalette;
                default: return null;
            }

            const int Middle = LeafTones / 2;
            return Enumerable.Range(0, LeafTones).Select(tone => tone <= Middle
                ? Color.Lerp(colors.Shadow, colors.Middle, tone / (float)Middle)
                : Color.Lerp(colors.Middle, colors.Highlight, (tone - Middle) / (float)(LeafTones - 1 - Middle))).ToArray();
        }

        private static Color Average(Color[] pixels) => new Color(
            (int)pixels.Average(c => c.R), (int)pixels.Average(c => c.G), (int)pixels.Average(c => c.B));

        private static int Hash(int a, int b)
        {
            uint h = unchecked((uint)(a * 374761393 + b * 668265263));
            h = unchecked((h ^ h >> 13) * 1274126177);
            return (int)((h ^ h >> 16) & 0x7fffffff);
        }

        private static Color Scale(Color color, float factor) => new Color(
            Math.Min(255, (int)(color.R * factor)),
            Math.Min(255, (int)(color.G * factor)),
            Math.Min(255, (int)(color.B * factor)),
            255);
        #endregion
    }
}
