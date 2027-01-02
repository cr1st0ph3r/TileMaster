using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    /// <summary>What a house is made of.</summary>
    /// <param name="Wall">The panels in the background of its rooms.</param>
    /// <param name="Post">The corners, and the posts between the panels.</param>
    /// <param name="Base">The ground floor and what is below it, the walls of towers, and the chimney.</param>
    public sealed record HouseStyle(TileType Wall, TileType Post, TileType Base, TileType Floor, TileType Roof)
    {
        private static readonly HouseStyle[] Forest =
        {
            new(TileType.Plaster, TileType.TimberBeam, TileType.StoneBrick, TileType.WoodenBlock, TileType.RoofTiles),
            new(TileType.Plaster, TileType.TimberBeam, TileType.StoneBrick, TileType.WoodenBlock, TileType.SlateTiles),
            new(TileType.WoodenBlock, TileType.TimberBeam, TileType.StoneBrick, TileType.WoodenBlock, TileType.RoofTiles),
            new(TileType.WoodenBlock, TileType.TimberBeam, TileType.StoneBrick, TileType.WoodenBlock, TileType.SlateTiles),
            new(TileType.ClayBrick, TileType.TimberBeam, TileType.StoneBrick, TileType.WoodenBlock, TileType.SlateTiles)
        };

        private static readonly HouseStyle[] Desert =
        {
            new(TileType.SandstoneBrick, TileType.PalmWoodBlock, TileType.SandstoneBrick, TileType.PalmWoodBlock, TileType.RoofTiles),
            new(TileType.Plaster, TileType.PalmWoodBlock, TileType.SandstoneBrick, TileType.PalmWoodBlock, TileType.RoofTiles)
        };

        private static readonly HouseStyle[] Tundra =
        {
            new(TileType.BorealWoodBlock, TileType.TimberBeam, TileType.StoneBrick, TileType.BorealWoodBlock, TileType.SlateTiles),
            new(TileType.Plaster, TileType.BorealWoodBlock, TileType.StoneBrick, TileType.BorealWoodBlock, TileType.SlateTiles)
        };

        private static readonly HouseStyle[] DarkForest =
        {
            new(TileType.WoodenBlock, TileType.TimberBeam, TileType.MudBrick, TileType.WoodenBlock, TileType.SlateTiles),
            new(TileType.MudBrick, TileType.TimberBeam, TileType.StoneBrick, TileType.WoodenBlock, TileType.SlateTiles)
        };

        private static readonly HouseStyle[] Void =
        {
            new(TileType.VoidWoodBlock, TileType.TimberBeam, TileType.StoneBrick, TileType.VoidWoodBlock, TileType.SlateTiles)
        };

        /// <summary>The styles that are built on a kind of ground, all of them as likely.</summary>
        public static IReadOnlyList<HouseStyle> For(TileType ground) => ground switch
        {
            TileType.Sand or TileType.Sandstone => Desert,
            TileType.Snow or TileType.Ice => Tundra,
            TileType.DarkForestGrass or TileType.Mud => DarkForest,
            TileType.VoidGrass or TileType.VoidDirt or TileType.VoidStone => Void,
            _ => Forest
        };

        /// <summary>The block that a character of a plan stands for. See <see cref="Structure"/>.</summary>
        public TileType GetBlock(char symbol) => symbol switch
        {
            '#' => Wall,
            'B' or '<' or '>' => Post,
            'S' => Base,
            '-' => Floor,
            'R' or '/' or '\\' => Roof,
            'G' => TileType.Glass,
            '=' => TileType.WoodenPlatform,
            _ => throw new ArgumentOutOfRangeException(nameof(symbol), symbol, "No block has this character.")
        };
    }

    /// <summary>Puts the houses of the <see cref="HousePlanner"/> into the world.</summary>
    public static class HouseBuilder
    {
        /// <summary>The direction of the slopes of a plan, see <see cref="Map.SetSlope"/>.</summary>
        private static readonly Dictionary<char, int> Slopes = new() { ['/'] = 0, ['\\'] = 1, ['>'] = 2, ['<'] = 3 };

        /// <summary>How likely each block around a hole is to be gone too.</summary>
        private const double HoleSpread = 0.45;

        /// <summary>The steps in front of the entrance go at most this far down.</summary>
        private const int MaxSteps = 8;

        /// <summary>Builds a house with its top left corner at a tile, in a style that fits the ground. Its chest is left empty.</summary>
        /// <returns>The tile of the chest, or null if it has none.</returns>
        internal static Tile Build(Map map, Structure plan, int left, int top, Random random)
        {
            int floor = top + plan.Height - 1;
            int middle = left + plan.Width / 2;
            var ground = map.GetTileAt(middle, WorldDecorator.FindSurface(map, middle));
            var styles = HouseStyle.For((TileType)(ground?.TileId ?? (int)TileType.Dirt));
            var style = styles[random.Next(styles.Count)];

            var blocks = Read(plan.Rows, left, top);
            var walls = Read(plan.Walls, left, top);
            WearDown(plan, blocks, walls, left, top, random);

            var standing = StructureGenerator.FindStanding(blocks.Keys, walls.Keys, floor);
            foreach (var (tile, symbol) in blocks)
            {
                if (!standing.Contains(tile)) continue;
                var target = map.GetTileAt(tile.X, tile.Y);
                map.SetTile(target, (int)style.GetBlock(symbol));
                if (Slopes.TryGetValue(symbol, out int direction)) Map.SetSlope(target, direction);
            }
            foreach (var (tile, symbol) in walls)
            {
                if (standing.Contains(tile) && map.GetBackgroundTileAt(tile.X, tile.Y) is BackgroundTile wall) map.SetBackgroundTile(wall, (int)style.GetBlock(symbol));
            }

            for (int x = left; x < left + plan.Width; x++)
            {
                if (blocks.ContainsKey(new Point(x, floor))) FillDown(map, x, floor + 1, style.Base);
            }
            AddSteps(map, left + plan.Entrance, floor, plan.IsEntranceOnTheRight, style.Base);

            Tile chest = null;
            foreach (var (type, place) in plan.Furniture)
            {
                var item = Global.ReferenceItems[(int)type];
                var target = map.GetTileAt(left + place.X, top + place.Y);
                // What hangs on a wall that is gone is gone too
                if (map.PlaceItem(target.ChunkId, target.GlobalId, item) && item.IsContainer) chest = target;
            }
            return chest;
        }

        private static Dictionary<Point, char> Read(string[] rows, int left, int top)
        {
            var tiles = new Dictionary<Point, char>();
            for (int row = 0; row < rows.Length; row++)
                for (int column = 0; column < rows[row].Length; column++)
                    if (rows[row][column] != ' ') tiles[new Point(left + column, top + row)] = rows[row][column];
            return tiles;
        }

        /// <summary>Breaks holes into the house. The lowest floor stays, and so does what the furniture stands on.</summary>
        private static void WearDown(Structure plan, Dictionary<Point, char> blocks, Dictionary<Point, char> walls, int left, int top, Random random)
        {
            int floor = top + plan.Height - 1;
            var kept = new HashSet<Point>();
            foreach (var (type, place) in plan.Furniture)
            {
                var item = Global.ReferenceItems[(int)type];
                if (item.AttachesToBlocks) continue;
                for (int x = 0; x < item.Width; x++) kept.Add(new Point(left + place.X + x, top + place.Y + item.Height));
            }

            foreach (var tiles in new[] { blocks, walls })
            {
                var all = tiles.Keys.Where(tile => tile.Y != floor && !kept.Contains(tile)).ToList();
                int missing = (int)Math.Round(all.Count * plan.Wear);
                int last = tiles.Count - missing;
                while (tiles.Count > last)
                {
                    var hole = all[random.Next(all.Count)];
                    for (int x = hole.X - 1; x <= hole.X + 1; x++)
                    {
                        for (int y = hole.Y - 1; y <= hole.Y + 1; y++)
                        {
                            var tile = new Point(x, y);
                            if (y == floor || kept.Contains(tile) || tiles.Count <= last) continue;
                            if (tile == hole || random.NextDouble() < HoleSpread) tiles.Remove(tile);
                        }
                    }
                }
            }
        }

        private static void FillDown(Map map, int x, int y, TileType block)
        {
            for (; map.GetTileAt(x, y) is CollisionTile { IsSolid: false } tile; y++) map.SetTile(tile, (int)block);
        }

        /// <summary>Where the ground in front of the entrance is lower, slopes lead down to it.</summary>
        private static void AddSteps(Map map, int entrance, int floor, bool isOnTheRight, TileType block)
        {
            for (int step = 0; step < MaxSteps; step++)
            {
                int x = isOnTheRight ? entrance + 1 + step : entrance - 1 - step, y = floor + step;
                if (map.GetTileAt(x, y) is not CollisionTile { IsSolid: false, PlacedItem: null } tile || map.GetTileAt(x, y + 1) == null) return;
                // Level with the ground, or a step that is none
                if (Enumerable.Range(1, MaxSteps).All(down => map.GetTileAt(x, y + down)?.IsSolid != true)) return;
                map.SetTile(tile, (int)block);
                Map.SetSlope(tile, isOnTheRight ? 1 : 0);
                FillDown(map, x, y + 1, block);
            }
        }
    }
}
