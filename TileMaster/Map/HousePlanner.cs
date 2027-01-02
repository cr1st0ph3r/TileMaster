using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;

namespace TileMaster.Map
{
    /// <summary>
    /// Designs the houses of the surface. Each one is different: how wide it is, how many floors it has, its roof, what is built
    /// onto it, and the furniture of its rooms. <see cref="HouseBuilder"/> puts them into the world.
    /// </summary>
    /// <remarks>
    /// Houses are drawn with the entrance on the left, and half of them are mirrored at the end. Columns count from the wall of
    /// the entrance, and rows upwards from the floor.
    /// </remarks>
    public sealed class HousePlanner
    {
        private enum Kind { House, Cottage, Tower, Workshop }

        /// <summary>Rows from a floor to the next. A jump is a bit over 3 tiles high, so there is a landing halfway.</summary>
        public const int FloorHeight = 6;
        public const int LandingHeight = 3;

        /// <summary>Columns of the openings in the floors, which are closed with platforms. The player is two wide.</summary>
        private const int StairWidth = 3;

        private const int DoorHeight = 3;

        /// <summary>How far the roof sticks out over the walls.</summary>
        private const int Eaves = 2;

        /// <summary>A part of the inside of the house. Both columns, and the first row over its floor, are inside.</summary>
        private sealed record Room(int Left, int Right, int Floor, bool IsAttic = false);

        /// <summary>Pieces that stay as they are when the house is mirrored, like a chair on the left of its table. Column and row of each are those of its bottom left tile.</summary>
        private sealed record Group(int Column, int Row, int Width, (Items Item, int Column)[] Pieces);

        private static readonly (Items Item, int Column)[] Dining = { (Items.WoodenChair, 0), (Items.WoodenTable, 1) };

        private readonly Random _random;
        private readonly Kind _kind;
        private readonly Dictionary<Point, char> _front = new();
        private readonly Dictionary<Point, char> _walls = new();
        /// <summary>Where nothing may stand or hang: in front of doors, on the way up, and what is already taken.</summary>
        private readonly HashSet<Point> _busy = new();
        private readonly List<Group> _furniture = new();
        private readonly List<Room> _rooms = new();
        /// <summary>The highest row of the roof in each column.</summary>
        private readonly Dictionary<int, int> _roof = new();

        private HousePlanner(Random random, Kind kind)
        {
            _random = random;
            _kind = kind;
        }

        /// <summary>Designs a house of any size, or a tower.</summary>
        /// <param name="isSmall">Whether it must be a cottage, which fits nearly everywhere.</param>
        public static Structure Plan(Random random, bool isSmall = false) =>
            DrawUntilItFits(random, isSmall ? Kind.Cottage : random.NextDouble() < 0.2 ? Kind.Tower : Kind.House);

        /// <summary>Designs the house with the furnace, the anvil and the chest that every world has.</summary>
        public static Structure PlanWorkshop(Random random) => DrawUntilItFits(random, Kind.Workshop);

        private static Structure DrawUntilItFits(Random random, Kind kind)
        {
            while (true)
            {
                // Now and then there is no place left for the stairs, or for what the workshop must have
                if (new HousePlanner(random, kind).Draw() is Structure plan) return plan;
            }
        }

        private bool Chance(double chance) => _random.NextDouble() < chance;

        private bool IsOpen(int x, int y) => !_front.ContainsKey(new Point(x, y));

        private bool IsInside(int x, int y) => IsOpen(x, y) && _walls.ContainsKey(new Point(x, y));

        /// <returns>Null if something that it must have doesn't fit.</returns>
        private Structure Draw()
        {
            int floors = _kind switch
            {
                Kind.Cottage => 1,
                Kind.Workshop => 2,
                Kind.Tower => _random.Next(3, 5),
                _ => _random.NextDouble() switch { < 0.2 => 1, < 0.65 => 2, _ => 3 }
            };
            int inner = _kind switch
            {
                Kind.Cottage => _random.Next(9, 12),
                Kind.Workshop => _random.Next(14, 17),
                Kind.Tower => _random.Next(7, 10),
                _ => floors == 1 ? _random.Next(10, 15) : _random.Next(11, 18)
            };
            double wear = PickWear();

            // What is built onto it: on the side of the entrance, and on the other one
            bool hasPorch = _kind != Kind.Tower && Chance(0.5);
            double back = _kind == Kind.Tower || floors == 1 ? 1 : _random.NextDouble();
            bool hasWing = back < 0.4, hasBalcony = !hasWing && back < 0.75;
            int overhang = _kind != Kind.Tower && floors > 1 && Chance(0.6) ? _random.Next(1, 3) : 0;
            int backOverhang = hasWing ? 0 : overhang;

            bool isStone = _kind == Kind.Tower || Chance(0.45);
            var outer = Enumerable.Range(0, floors).Select(i => i == 0 ? (Left: 0, Right: inner + 1) : (Left: -overhang, Right: inner + 1 + backOverhang)).ToList();
            for (int i = 0; i < floors; i++) DrawFloor(outer[i].Left, outer[i].Right, i * FloorHeight, _kind == Kind.Tower || (isStone && i == 0));
            if (overhang > 0) _front[new Point(-1, FloorHeight - 1)] = '<';
            if (backOverhang > 0) _front[new Point(inner + 2, FloorHeight - 1)] = '>';

            int top = floors * FloorHeight;
            DrawTop(outer[^1].Left, outer[^1].Right, top);

            int porch = hasPorch ? DrawPorch(overhang == 0 && floors > 1) : 0;
            if (hasWing) DrawWing(inner + 1);

            // The entrance
            OpenDoorway(0, 0);
            if (Chance(1 - wear * 2)) AddPiece(Items.WoodenDoor, 0, 1);
            if (hasWing) OpenDoorway(inner + 1, 0);
            if (hasBalcony) DrawBalcony(outer[1].Right, wear);

            bool hasChimney = (_kind == Kind.House && inner >= 12 || _kind == Kind.Workshop) && Chance(0.75);
            if (hasChimney) DrawChimney(inner + 1 - _random.Next(3, 5));

            if (_kind == Kind.Workshop)
            {
                // Before the stairs, which can be nearly anywhere
                foreach (var station in new[] { Items.Furnace, Items.Anvil, Items.Chest })
                {
                    if (!TryStand(_rooms[0], new[] { (station, 0) })) return null;
                }
            }
            for (int i = 0; i < floors; i++)
            {
                bool leadsToTop = i == floors - 1;
                bool hasStairs = DrawStairs(_rooms[i], i * FloorHeight);
                if (!hasStairs && !leadsToTop) return null;
            }

            if (floors > 1)
            {
                for (int i = 1; i < floors; i++)
                {
                    if (Chance(0.6)) AddSideWindow(outer[i].Left, i * FloorHeight);
                    if (Chance(0.6) && !(i == 1 && (hasWing || hasBalcony))) AddSideWindow(outer[i].Right, i * FloorHeight);
                }
            }
            else if (Chance(0.6)) AddSideWindow(inner + 1, 0);

            foreach (var room in _rooms)
            {
                AddWindows(room);
                Furnish(room, wear);
                if (Chance(wear < 0.04 ? 0.75 : 0.35 - wear)) AddLight(room);
            }
            if (wear < 0.12 && Chance(0.7)) AddPiece(Items.Lantern, -1, 4);
            return Finish(wear, porch);
        }

        /// <summary>How much of it is missing. Somebody seems to have left most of them not long ago.</summary>
        private double PickWear()
        {
            if (_kind == Kind.Workshop) return 0.04 + 0.05 * _random.NextDouble();
            double luck = _random.NextDouble(), amount = _random.NextDouble();
            return luck < 0.45 ? 0.03 * amount : luck < 0.8 ? 0.04 + 0.06 * amount : 0.14 + 0.1 * amount;
        }

        #region Walls and roofs
        private void DrawFloor(int left, int right, int floor, bool isStone)
        {
            bool isGround = floor == 0;
            for (int x = left; x <= right; x++) _front[new Point(x, floor)] = isGround ? 'S' : x == left || x == right ? (isStone ? 'S' : 'B') : '-';
            for (int y = floor + 1; y < floor + FloorHeight; y++)
            {
                _front[new Point(left, y)] = _front[new Point(right, y)] = isStone ? 'S' : 'B';
            }
            DrawRoomWalls(left + 1, right - 1, floor, FloorHeight - 1, isStone);
            _rooms.Add(new Room(left + 1, right - 1, floor));
        }

        /// <summary>The background of a room: panels between posts, over a row of planks.</summary>
        private void DrawRoomWalls(int left, int right, int floor, int height, bool isStone)
        {
            int bays = Math.Max(1, (int)Math.Round((right - left + 1) / 5.5));
            var posts = Enumerable.Range(1, bays - 1).Select(i => left - 1 + (right - left + 2) * i / bays).ToHashSet();
            for (int x = left; x <= right; x++)
            {
                for (int y = floor + 1; y <= floor + height; y++)
                {
                    _walls[new Point(x, y)] = posts.Contains(x) ? 'B' : isStone ? 'S' : y == floor + 1 ? '-' : '#';
                }
            }
        }

        private void DrawTop(int left, int right, int top)
        {
            if (_kind == Kind.Tower && Chance(0.5))
            {
                // Open, with battlements
                for (int x = left - 1; x <= right + 1; x++)
                {
                    _front[new Point(x, top)] = 'S';
                    if ((x - left) % 2 != 0 || x == right + 1) _front[new Point(x, top + 1)] = 'S';
                }
                return;
            }

            for (int x = left; x <= right; x++) _front[new Point(x, top)] = x == left || x == right ? 'B' : '-';
            // Columns for each row: towers have a steep roof, and wide houses can have a flat one
            double slope = _kind == Kind.Tower ? 0.5 : right - left > 13 && Chance(0.45) ? 2 : 1;
            DrawRoof(left, right, top, slope);

            var inside = Enumerable.Range(left, right - left + 1).Where(x => Enumerable.Range(1, 4).All(up => IsInside(x, top + up))).ToList();
            if (inside.Count >= StairWidth) _rooms.Add(new Room(inside[0], inside[^1], top, IsAttic: true));
        }

        private void DrawRoof(int left, int right, int top, double slope)
        {
            for (int row = 0; ; row++)
            {
                int first = left - Eaves + (int)Math.Floor(row * slope), last = right + Eaves - (int)Math.Floor(row * slope);
                // The row before is the ridge. A single tile on it would look like a chimney
                if (first >= last) break;

                int thickness = Math.Max(2, (int)slope + 1);
                // On a steep roof only every second row is cut
                bool isCut = slope >= 1 || row % 2 == 1;
                for (int x = first; x <= last; x++)
                {
                    var tile = new Point(x, top + row);
                    if (row == 0 && x >= left && x <= right) continue;
                    if (x >= first + thickness && x <= last - thickness)
                    {
                        _walls[tile] = '#';
                        continue;
                    }
                    _front[tile] = !isCut ? 'R' : x == first ? '/' : x == last ? '\\' : 'R';
                    _roof[x] = tile.Y;
                }
            }
        }

        private void DrawChimney(int column)
        {
            for (int x = column; x < column + 2; x++)
            {
                int y = 1;
                // Behind the rooms, up to the roof
                for (; !_roof.TryGetValue(x, out int roof) || y <= roof; y++)
                {
                    var tile = new Point(x, y);
                    if (_walls.ContainsKey(tile)) _walls[tile] = 'S';
                    else if (_front.GetValueOrDefault(tile) is 'R' or '/' or '\\') _front[tile] = 'S';
                }
            }
            int top = Math.Max(_roof[column], _roof[column + 1]) + 2;
            for (int x = column; x < column + 2; x++)
            {
                for (int y = _roof[x] + 1; y <= top; y++) _front[new Point(x, y)] = 'S';
            }
            for (int x = column - 1; x <= column + 2; x++) _front[new Point(x, top + 1)] = 'S';

            if (_kind != Kind.Workshop && Chance(0.6)) AddPiece(Items.Campfire, column, 1);
        }
        #endregion

        #region What is built onto it
        /// <returns>Its columns.</returns>
        private int DrawPorch(bool hasHighRoof)
        {
            int depth = _random.Next(4, 7);
            for (int x = -depth; x < 0; x++) _front[new Point(x, 0)] = 'S';
            for (int y = 1; y < FloorHeight - 1; y++) _walls[new Point(-depth, y)] = 'B';

            for (int row = 0; row < (hasHighRoof ? 2 : 1); row++)
            {
                int first = -depth - 1 + 2 * row;
                for (int x = first; x < 0; x++)
                {
                    var tile = new Point(x, FloorHeight - 1 + row);
                    if (IsOpen(tile.X, tile.Y)) _front[tile] = x == first ? '/' : 'R';
                }
            }
            bool hasFlower = Chance(0.6);
            if (hasFlower) AddPiece(Items.PottedFlower, 1 - depth, 1);
            for (int x = hasFlower ? 2 - depth : 1 - depth; x < -1; x++) AddPiece(Items.WoodenFence, x, 1);
            return depth;
        }

        /// <summary>A room on the ground with a roof that leans on the house.</summary>
        private void DrawWing(int wall)
        {
            int end = wall + _random.Next(7, 10);
            for (int x = wall + 1; x <= end; x++) _front[new Point(x, 0)] = 'S';
            for (int y = 1; y < FloorHeight - 1; y++) _front[new Point(end, y)] = 'B';
            DrawRoomWalls(wall + 1, end - 1, 0, FloorHeight - 2, false);

            for (int row = 0; end + 1 - 2 * row > wall; row++)
            {
                int last = end + 1 - 2 * row;
                for (int x = wall + 1; x <= last; x++)
                {
                    var tile = new Point(x, FloorHeight - 1 + row);
                    if (x < last - 2) _walls[tile] = '#';
                    else _front[tile] = x == last ? '\\' : 'R';
                }
            }
            _rooms.Add(new Room(wall + 1, end - 1, 0));
            if (Chance(0.6)) AddSideWindow(end, 0);
            // The stairs expect the floors of the house first
            var wing = _rooms[^1];
            _rooms.RemoveAt(_rooms.Count - 1);
            _rooms.Insert(_rooms.FindLastIndex(room => !room.IsAttic) + 1, wing);
        }

        private void DrawBalcony(int wall, double wear)
        {
            int width = _random.Next(3, 5);
            for (int x = wall + 1; x <= wall + width; x++) _front[new Point(x, FloorHeight)] = '=';
            OpenDoorway(wall, FloorHeight);
            if (Chance(1 - wear * 2)) AddPiece(Items.WoodenDoor, wall, FloorHeight + 1);
            for (int x = wall + 2; x <= wall + width; x++) AddPiece(Items.WoodenFence, x, FloorHeight + 1);
        }

        private void OpenDoorway(int column, int floor)
        {
            for (int y = floor + 1; y <= floor + DoorHeight; y++)
            {
                _front.Remove(new Point(column, y));
                _walls[new Point(column, y)] = 'B';
                for (int x = column - 2; x <= column + 2; x++) _busy.Add(new Point(x, y));
            }
        }
        #endregion

        #region Rooms
        /// <summary>Opens the ceiling of a room, and puts platforms in the hole and halfway up to it.</summary>
        /// <returns>False if there is no place for it, or nothing to go to.</returns>
        private bool DrawStairs(Room room, int floor)
        {
            int ceiling = floor + FloorHeight;
            bool isTower = _kind == Kind.Tower;
            var places = new List<int>();
            for (int first = room.Left; first + StairWidth - 1 <= room.Right; first++)
            {
                var columns = Enumerable.Range(first, StairWidth);
                if (!columns.All(x => _front.GetValueOrDefault(new Point(x, ceiling)) is '-' or 'S')) continue;
                if (columns.Any(x => Enumerable.Range(1, DoorHeight).Any(up => _busy.Contains(new Point(x, floor + up))))) continue;
                // Room to stand, above too
                if (columns.Any(x => Enumerable.Range(1, DoorHeight).Any(up => !IsOpen(x, ceiling + up) || _busy.Contains(new Point(x, ceiling + up))))
                    && !(isTower && !_rooms.Exists(other => other.Floor == ceiling))) continue;
                // Under a roof there is no other way in
                if (_roof.Count > 0 && !columns.All(x => _walls.ContainsKey(new Point(x, ceiling + 1)))) continue;
                places.Add(first);
            }
            if (places.Count == 0) return false;

            // Next to a wall if possible, so that the room is not cut in two
            var corners = places.Where(x => x == places[0] || x == places[^1]).ToList();
            int left = Chance(0.8) ? corners[_random.Next(corners.Count)] : places[_random.Next(places.Count)];
            for (int x = left; x < left + StairWidth; x++)
            {
                _front[new Point(x, ceiling)] = '=';
                _front[new Point(x, floor + LandingHeight)] = '=';
                _walls[new Point(x, ceiling)] = _walls[new Point(x, ceiling - 1)];
                for (int y = floor + 1; y <= ceiling + DoorHeight; y++) _busy.Add(new Point(x, y));
            }
            return true;
        }

        private void AddSideWindow(int column, int floor)
        {
            for (int y = floor + 2; y <= floor + 4; y++) _front[new Point(column, y)] = 'G';
        }

        /// <summary>Windows in the background, in the middle of the panels between the posts.</summary>
        private void AddWindows(Room room)
        {
            int row = room.Floor + (room.IsAttic ? 2 : 3);
            bool IsPost(int x) => _walls.GetValueOrDefault(new Point(x, room.Floor + 2)) == 'B';
            for (int start = room.Left; start <= room.Right; start++)
            {
                if (IsPost(start)) continue;
                int end = start;
                while (end < room.Right && !IsPost(end + 1)) end++;

                int left = (start + end) / 2;
                var panes = from x in Enumerable.Range(left, 2) from y in Enumerable.Range(row, 2) select new Point(x, y);
                bool fits = end - start >= 3 && panes.All(tile => IsInside(tile.X, tile.Y) && !_busy.Contains(tile) && (_walls[tile] == '#' || _walls[tile] == _walls[new Point(start, row)]));
                // Not through the chimney
                if (fits && _walls[new Point(left, 1 + room.Floor)] == _walls[new Point(start, 1 + room.Floor)] && Chance(room.IsAttic ? 0.9 : 0.7))
                {
                    foreach (var pane in panes) _walls[pane] = 'G';
                    foreach (int y in new[] { row, row + 1 })
                    {
                        _walls[new Point(left - 1, y)] = 'B';
                        _walls[new Point(left + 2, y)] = 'B';
                    }
                }
                start = end;
            }
        }

        private void Furnish(Room room, double wear)
        {
            var pieces = new List<(Items Item, int Column)[]>();
            void Add(params Items[] items) => pieces.AddRange(items.Select(item => new[] { (item, 0) }));
            if (room.Floor == 0 && _kind != Kind.Workshop) pieces.Add(Dining);
            if (room.Floor > 0) Add(Items.Bed);
            if (Chance(0.5)) Add(Items.GrandfatherClock);
            Add(Items.Bookcase, Items.PottedFlower);
            if (Chance(0.4)) Add(Items.Bookcase);
            if (Chance(0.4)) Add(Items.PottedFlower);
            // The large ones first, or there would be no place left for them
            foreach (var group in pieces)
            {
                if (Chance(0.95 - wear * 3)) TryStand(room, group);
            }

            foreach (var item in new[] { Items.WallShelf, Items.Painting })
            {
                if (Chance(0.55 - wear * 2)) TryHang(room, item);
            }
        }

        private bool TryStand(Room room, (Items Item, int Column)[] pieces)
        {
            int width = pieces.Max(piece => piece.Column + Global.ReferenceItems[(int)piece.Item].Width);
            var places = Enumerable.Range(room.Left, Math.Max(0, room.Right - room.Left + 2 - width)).Where(left => pieces.All(piece =>
            {
                var item = Global.ReferenceItems[(int)piece.Item];
                return Fits(item, left + piece.Column, room.Floor + 1)
                    && Enumerable.Range(left + piece.Column, item.Width).All(x => _front.GetValueOrDefault(new Point(x, room.Floor)) is '-' or 'S');
            })).ToList();
            if (places.Count == 0) return false;
            AddGroup(new Group(places[_random.Next(places.Count)], room.Floor + 1, width, pieces));
            return true;
        }

        private void TryHang(Room room, Items type)
        {
            var item = Global.ReferenceItems[(int)type];
            int row = room.Floor + 5 - item.Height;
            var places = Enumerable.Range(room.Left, room.Right - room.Left + 1).Where(left => Fits(item, left, row)).ToList();
            if (places.Count > 0) AddPiece(type, places[_random.Next(places.Count)], row);
        }

        /// <summary>Whether an item has room, and hides no window.</summary>
        private bool Fits(Entity.Item item, int left, int bottom)
        {
            for (int x = left; x < left + item.Width; x++)
            {
                for (int y = bottom; y < bottom + item.Height; y++)
                {
                    if (!IsInside(x, y) || _busy.Contains(new Point(x, y)) || _walls[new Point(x, y)] == 'G') return false;
                }
            }
            return true;
        }

        private void AddLight(Room room)
        {
            var torch = Global.ReferenceItems[(int)Items.Torch];
            var places = Enumerable.Range(room.Left, room.Right - room.Left + 1).Where(x => Fits(torch, x, room.Floor + 4)).ToList();
            if (places.Count == 0) return;
            var posts = places.Where(x => _walls[new Point(x, room.Floor + 4)] == 'B').ToList();
            if (posts.Count > 0) places = posts;
            AddPiece(Items.Torch, places[_random.Next(places.Count)], room.Floor + 4);
        }

        private void AddPiece(Items item, int column, int row) =>
            AddGroup(new Group(column, row, Global.ReferenceItems[(int)item].Width, new[] { (item, 0) }));

        private void AddGroup(Group group)
        {
            _furniture.Add(group);
            foreach (var (type, column) in group.Pieces)
            {
                var item = Global.ReferenceItems[(int)type];
                for (int x = 0; x < item.Width; x++)
                    for (int y = 0; y < item.Height; y++) _busy.Add(new Point(group.Column + column + x, group.Row + y));
            }
        }
        #endregion

        /// <summary>Turns the drawing into a plan, mirrored or not.</summary>
        private Structure Finish(double wear, int porch)
        {
            bool isMirrored = Chance(0.5);
            var all = _front.Keys.Concat(_walls.Keys).ToList();
            int left = all.Min(tile => tile.X), right = all.Max(tile => tile.X), top = all.Max(tile => tile.Y);
            int ToColumn(int x) => isMirrored ? right - x : x - left;

            string[] ToRows(Dictionary<Point, char> tiles)
            {
                var rows = Enumerable.Range(0, top + 1).Select(_ => Enumerable.Repeat(' ', right - left + 1).ToArray()).ToArray();
                foreach (var (tile, symbol) in tiles) rows[top - tile.Y][ToColumn(tile.X)] = !isMirrored ? symbol : symbol switch
                {
                    '/' => '\\',
                    '\\' => '/',
                    '<' => '>',
                    '>' => '<',
                    _ => symbol
                };
                return rows.Select(row => new string(row)).ToArray();
            }

            var furniture = new List<(Items Item, Point Tile)>();
            foreach (var group in _furniture)
            {
                int first = ToColumn(isMirrored ? group.Column + group.Width - 1 : group.Column);
                foreach (var (item, column) in group.Pieces)
                {
                    furniture.Add((item, new Point(first + column, top - group.Row - Global.ReferenceItems[(int)item].Height + 1)));
                }
            }

            return new Structure(_kind.ToString(), TileType.WoodenBlock, TileType.RoofTiles, ToRows(_front))
            {
                Walls = ToRows(_walls),
                Furniture = furniture,
                Wear = wear,
                IsWorkshop = _kind == Kind.Workshop,
                // The steps go down from there
                Entrance = ToColumn(-porch),
                IsEntranceOnTheRight = isMirrored
            };
        }
    }
}
