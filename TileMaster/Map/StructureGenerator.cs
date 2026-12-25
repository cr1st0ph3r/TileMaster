using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;

namespace TileMaster.Map
{
    /// <summary>Builds a few abandoned buildings on the surface of new worlds. See <see cref="Structure"/> for their plans.</summary>
    public static class StructureGenerator
    {
        /// <summary>Columns of the map for each building, on average.</summary>
        private const int ColumnsPerStructure = 384;

        /// <summary>Tiles kept free on each side of the middle of the map, where new players appear.</summary>
        private const int SpawnClearing = 40;

        /// <summary>How far from the spawn the workshop can be, unless there is no place for it there.</summary>
        private const int WorkshopReach = 350;

        /// <summary>Tiles between two buildings, at least.</summary>
        private const int MinDistance = 80;

        /// <summary>Tiles on each side of a building where no trees grow, or their crowns would get into it.</summary>
        private const int TreeMargin = 8;

        private const int MapMargin = 10;

        /// <summary>The ground under a building may not vary more than this. It is only exceeded to get a workshop into the world.</summary>
        private const int MaxUnevenness = 2;
        private const int MaxWorkshopUnevenness = 12;

        /// <summary>How many of the blocks, and of the walls behind them, are missing, from 0 to 1.</summary>
        private const double BlockDecay = 0.2;
        private const double WallDecay = 0.3;

        /// <summary>What the chest of the workshop has. Hammers and slingshots can't be made, so it always has them.</summary>
        private static readonly (Items Item, int Min, int Max)[] _loot =
        {
            (Items.Hammer, 1, 1),
            (Items.Slingshot, 1, 1),
            (Items.Pebble, 30, 50),
            (Items.Torch, 10, 20),
            (Items.WoodenBlock, 20, 40),
            (Items.RoofTiles, 5, 15),
            (Items.CopperIngot, 3, 6)
        };

        /// <summary>
        /// Builds the workshop and some other structures. Must be called when the map has all its chunks, before
        /// planting trees and making slopes.
        /// </summary>
        /// <returns>The buildings, with the tiles they cover. The last row is the floor.</returns>
        public static List<(Structure Structure, Rectangle Area)> Generate(Map map, Random random)
        {
            var surface = new int[Global.MapWidth];
            for (int x = 0; x < surface.Length; x++) surface[x] = WorldDecorator.FindSurface(map, x);

            var built = new List<(Structure Structure, Rectangle Area)>();
            for (int unevenness = MaxUnevenness; built.Count == 0 && unevenness <= MaxWorkshopUnevenness; unevenness += 2)
            {
                if (!TryBuild(map, random, Structure.Workshop, surface, built, unevenness, WorkshopReach))
                {
                    TryBuild(map, random, Structure.Workshop, surface, built, unevenness, Global.MapWidth);
                }
            }

            for (int count = Global.MapWidth / ColumnsPerStructure; count > 1; count--)
            {
                var structure = Structure.Common[random.Next(Structure.Common.Length)];
                TryBuild(map, random, structure, surface, built, MaxUnevenness, Global.MapWidth);
            }
            return built;
        }

        /// <summary>The columns where nothing else may change the surface: those of the buildings and some around them.</summary>
        public static bool[] GetReservedColumns(IEnumerable<(Structure Structure, Rectangle Area)> built)
        {
            var reserved = new bool[Global.MapWidth];
            foreach (var (_, area) in built)
            {
                int last = Math.Min(reserved.Length, area.Right + TreeMargin);
                for (int x = Math.Max(0, area.Left - TreeMargin); x < last; x++) reserved[x] = true;
            }
            return reserved;
        }

        /// <summary>Builds a structure at a random place, among all those that are good for it.</summary>
        /// <param name="reach">How far from the spawn it can be, in tiles.</param>
        private static bool TryBuild(Map map, Random random, Structure structure, int[] surface,
            List<(Structure Structure, Rectangle Area)> built, int unevenness, int reach)
        {
            int spawn = Global.MapWidth / 2;
            var places = new List<Rectangle>();
            for (int left = MapMargin; left + structure.Width <= Global.MapWidth - MapMargin; left++)
            {
                int right = left + structure.Width;
                if (right > spawn - SpawnClearing && left < spawn + SpawnClearing) continue;
                if (right < spawn - reach || left > spawn + reach) continue;
                if (built.Exists(other => left < other.Area.Right + MinDistance && right > other.Area.Left - MinDistance)) continue;
                if (FindFloor(map, surface, left, right, unevenness) is not int floor || floor < structure.Height) continue;
                places.Add(new Rectangle(left, floor - structure.Height + 1, structure.Width, structure.Height));
            }
            if (places.Count == 0) return false;

            var area = places[random.Next(places.Count)];
            Build(map, structure, area.X, area.Y, random);
            built.Add((structure, area));
            return true;
        }

        /// <summary>The highest row of the ground between two columns, or null if it is too uneven, under water or not natural soil.</summary>
        private static int? FindFloor(Map map, int[] surface, int left, int right, int unevenness)
        {
            int top = int.MaxValue, bottom = 0;
            for (int x = left; x < right; x++)
            {
                top = Math.Min(top, surface[x]);
                bottom = Math.Max(bottom, surface[x]);
                if (bottom - top > unevenness) return null;

                var ground = map.GetTileAt(x, surface[x]);
                if (ground == null || map.GetTileAt(x, surface[x] - 1)?.Water > 0) return null;
                // Not on the thin roof of a cave
                if (map.GetTileAt(x, surface[x] + 1)?.IsSolid != true || map.GetTileAt(x, surface[x] + 2)?.IsSolid != true) return null;
            }
            return top;
        }

        /// <summary>Builds a worn down structure, facing either side, with its top left corner at a tile.</summary>
        public static void Build(Map map, Structure structure, int left, int top, Random random)
        {
            int floor = top + structure.Height - 1;
            bool mirrored = random.Next(2) == 0;
            bool onSand = map.GetTileAt(left + structure.Width / 2, WorldDecorator.FindSurface(map, left + structure.Width / 2))?.TileId == (int)TileType.Sand;
            var block = onSand ? TileType.SandstoneBrick : structure.Block;
            var roof = onSand ? TileType.SandstoneBrick : structure.Roof;

            var blocks = new Dictionary<Point, TileType>();
            var walls = new HashSet<Point>();
            var items = new List<(Item Item, Point Tile)>();
            for (int row = 0; row < structure.Height; row++)
            {
                for (int column = 0; column < structure.Width; column++)
                {
                    char symbol = structure.Rows[row][column];
                    if (symbol == ' ') continue;

                    var tile = new Point(left + (mirrored ? structure.Width - 1 - column : column), top + row);
                    if (Structure.PlacedItems.TryGetValue(symbol, out var itemId))
                    {
                        var item = Global.ReferenceItems[(int)itemId];
                        // The mirrored tile is the top right one of the item
                        items.Add((item, mirrored ? new Point(tile.X - item.Width + 1, tile.Y) : tile));
                    }

                    bool isFloor = tile.Y == floor;
                    if (symbol is '#' or 'R' or '=' && (isFloor || random.NextDouble() >= BlockDecay))
                    {
                        blocks[tile] = symbol == 'R' ? roof : symbol == '=' ? TileType.WoodenPlatform : block;
                    }
                    if (symbol != '#' && symbol != 'R' && random.NextDouble() >= WallDecay) walls.Add(tile);
                }
            }

            var standing = FindStanding(blocks, walls, floor);
            foreach (var (tile, type) in blocks)
            {
                if (standing.Contains(tile)) map.SetTile(map.GetTileAt(tile.X, tile.Y), (int)type);
            }
            foreach (var tile in walls)
            {
                if (standing.Contains(tile) && map.GetBackgroundTileAt(tile.X, tile.Y) is BackgroundTile wall) map.SetBackgroundTile(wall, (int)block);
            }

            // Down to the ground, where it is lower
            for (int x = left; x < left + structure.Width; x++)
            {
                if (!blocks.ContainsKey(new Point(x, floor))) continue;
                for (int y = floor + 1; map.GetTileAt(x, y) is CollisionTile below && !below.IsSolid; y++) map.SetTile(below, (int)block);
            }

            foreach (var (item, tile) in items)
            {
                var target = map.GetTileAt(tile.X, tile.Y);
                if (map.PlaceItem(target.ChunkId, target.GlobalId, item) && item.IsContainer) FillChest(target.ContainerId.Value, random);
            }
        }

        /// <summary>The blocks and walls that are still joined to the floor, so nothing is left in the air.</summary>
        private static HashSet<Point> FindStanding(Dictionary<Point, TileType> blocks, HashSet<Point> walls, int floor)
        {
            var standing = new HashSet<Point>();
            var pending = new Queue<Point>();
            void Visit(Point tile)
            {
                if ((blocks.ContainsKey(tile) || walls.Contains(tile)) && standing.Add(tile)) pending.Enqueue(tile);
            }

            foreach (var tile in blocks.Keys)
            {
                if (tile.Y == floor) Visit(tile);
            }
            while (pending.TryDequeue(out var tile))
            {
                Visit(new Point(tile.X - 1, tile.Y));
                Visit(new Point(tile.X + 1, tile.Y));
                Visit(new Point(tile.X, tile.Y - 1));
                Visit(new Point(tile.X, tile.Y + 1));
            }
            return standing;
        }

        private static void FillChest(Guid containerId, Random random)
        {
            var container = ContainerManager.GetContainer(containerId);
            for (int slot = 0; slot < _loot.Length; slot++)
            {
                var (item, min, max) = _loot[slot];
                container.Items[slot] = new InventoryItem(Global.ReferenceItems[(int)item], random.Next(min, max + 1));
            }
        }
    }
}
