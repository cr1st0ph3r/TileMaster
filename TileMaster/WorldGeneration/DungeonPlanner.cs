using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;

namespace TileMaster.WorldGeneration
{
    /// <summary>
    /// Chooses the rooms of a dungeon. It starts with a great hall in the middle, and joins one prefab after another to the openings of
    /// those that are there already, until nothing else fits. Rooms and passages mostly take turns. At the end it links openings
    /// that face each other, so that there is more than one way around, and removes the passages that lead nowhere.
    /// </summary>
    public static class DungeonPlanner
    {
        /// <summary>Tiles of brick around the outside of the rooms, besides their own walls.</summary>
        public const int Shell = 3;

        /// <summary>How often a passage follows a room, and a room follows a passage. Otherwise two of the same kind are joined.</summary>
        private const double PassageAfterRoom = 0.7, RoomAfterPassage = 0.8;
        /// <summary>How many of the passages to the sides are stairs.</summary>
        private const double StairsChance = 0.45;

        private const int MinCorridor = 6, MaxCorridor = 18;
        private const int MinDrop = 4, MaxDrop = 10;
        /// <summary>Length of the shafts, in steps of 3 tiles.</summary>
        private const int MinShaft = 2, MaxShaft = 4;

        /// <summary>Prefabs tried at an opening before it is left closed.</summary>
        private const int Attempts = 25;
        /// <summary>The longest passage between two openings that face each other.</summary>
        private const int MaxLink = 24;

        /// <summary>Fills an empty dungeon with rooms.</summary>
        public static void AddRooms(Dungeon dungeon, Random random)
        {
            var links = new List<(DungeonRoom, DungeonRoom)>();
            var hall = DungeonPrefab.GreatHall;
            var pending = new List<(DungeonRoom Room, DungeonOpening Opening)>();

            void Add(DungeonRoom room)
            {
                dungeon.Rooms.Add(room);
                pending.AddRange(room.Prefab.Openings.Select(opening => (room, opening)));
            }

            Add(new DungeonRoom(hall, dungeon.X - hall.Width / 2, dungeon.Y - hall.Height / 2));
            while (pending.Count > 0)
            {
                int index = random.Next(pending.Count);
                var (room, opening) = pending[index];
                pending.RemoveAt(index);
                if (room.Used.Contains(opening)) continue;

                for (int attempt = 0; attempt < Attempts; attempt++)
                {
                    var prefab = Choose(room.Prefab, opening, random);
                    var fitting = prefab.Openings.Where(other => other.Side == opening.Opposite).ToList();
                    if (fitting.Count == 0) continue;

                    var entrance = fitting[random.Next(fitting.Count)];
                    var next = Join(room, opening, prefab, entrance);
                    if (!Fits(dungeon, next.Area)) continue;

                    Link(links, room, opening, next, entrance);
                    Add(next);
                    break;
                }
            }

            LinkFacing(dungeon, links);
            RemoveDeadEnds(dungeon, links);
        }

        private static DungeonPrefab Choose(DungeonPrefab from, DungeonOpening opening, Random random)
        {
            bool isPassage = random.NextDouble() < (from.IsPassage ? 1 - RoomAfterPassage : PassageAfterRoom);
            DungeonPrefab prefab;
            if (!isPassage)
            {
                int pick = random.Next(DungeonPrefab.Rooms.Sum(room => room.Weight));
                prefab = DungeonPrefab.Rooms.First(room => (pick -= room.Weight) < 0);
            }
            else if (opening.Side is DungeonSide.Top or DungeonSide.Bottom) prefab = DungeonPrefab.Shaft(3 * random.Next(MinShaft, MaxShaft + 1));
            else if (random.NextDouble() < StairsChance) prefab = DungeonPrefab.Stairs(random.Next(MinDrop, MaxDrop + 1));
            else prefab = DungeonPrefab.Corridor(random.Next(MinCorridor, MaxCorridor + 1));
            return random.Next(2) == 0 ? prefab.Mirror() : prefab;
        }

        /// <summary>Puts a prefab next to a room, with an opening of each at the same place.</summary>
        private static DungeonRoom Join(DungeonRoom room, DungeonOpening opening, DungeonPrefab prefab, DungeonOpening entrance) => opening.Side switch
        {
            DungeonSide.Left => new DungeonRoom(prefab, room.Left - prefab.Width, room.Top + opening.Y - entrance.Y),
            DungeonSide.Right => new DungeonRoom(prefab, room.Area.Right, room.Top + opening.Y - entrance.Y),
            DungeonSide.Top => new DungeonRoom(prefab, room.Left + opening.X - entrance.X, room.Top - prefab.Height),
            _ => new DungeonRoom(prefab, room.Left + opening.X - entrance.X, room.Area.Bottom)
        };

        /// <summary>Rooms, without the passages, for each vault.</summary>
        private const int RoomsPerVault = 12;

        /// <summary>Joins rooms behind secret doors to openings that lead nowhere. Must be called when the others are finished.</summary>
        public static void AddVaults(Dungeon dungeon, Random random)
        {
            int wanted = Math.Max(1, dungeon.Rooms.Count(room => !room.Prefab.IsPassage) / RoomsPerVault);
            // Not in the hall of the skeleton king, where there is no time to look around
            var places = (from room in dungeon.Rooms.Skip(1)
                          where !room.Prefab.IsPassage
                          from opening in room.Prefab.Openings
                          where opening.Side is DungeonSide.Left or DungeonSide.Right && !room.Used.Contains(opening)
                          select (room, opening)).ToArray();
            random.Shuffle(places);
            foreach (var (host, opening) in places)
            {
                if (dungeon.Vaults.Count == wanted) return;
                if (dungeon.Vaults.Exists(vault => vault.Host == host)) continue;

                foreach (var prefab in DungeonPrefab.Vaults.Select(vault => opening.Side == DungeonSide.Right ? vault : vault.Mirror()))
                {
                    var entrance = prefab.Openings[0];
                    var room = Join(host, opening, prefab, entrance);
                    if (!Fits(dungeon, room.Area) || dungeon.Vaults.Exists(vault => vault.Room.Area.Intersects(room.Area))) continue;

                    host.Used.Add(opening);
                    room.Used.Add(entrance);
                    // The door is a tile lower than the opening
                    dungeon.Vaults.Add(new DungeonVault(room, host, new Point(host.Left + opening.X, host.Top + opening.Y + 1)));
                    break;
                }
            }
        }

        /// <summary>Whether an area is free, and inside the dungeon with the shell around it.</summary>
        private static bool Fits(Dungeon dungeon, Rectangle area)
        {
            if (dungeon.Rooms.Exists(room => room.Area.Intersects(area))) return false;
            area.Inflate(Shell, Shell);
            return dungeon.Contains(area.Left, area.Top) && dungeon.Contains(area.Right - 1, area.Top)
                && dungeon.Contains(area.Left, area.Bottom - 1) && dungeon.Contains(area.Right - 1, area.Bottom - 1);
        }

        private static void Link(List<(DungeonRoom, DungeonRoom)> links, DungeonRoom a, DungeonOpening openingOfA, DungeonRoom b, DungeonOpening openingOfB)
        {
            a.Used.Add(openingOfA);
            b.Used.Add(openingOfB);
            links.Add((a, b));
        }

        /// <summary>Joins the closed openings that face each other, with a straight passage if they don't touch.</summary>
        private static void LinkFacing(Dungeon dungeon, List<(DungeonRoom, DungeonRoom)> links)
        {
            foreach (var a in dungeon.Rooms.ToArray())
            {
                foreach (var from in a.Prefab.Openings.Where(opening => opening.Side is DungeonSide.Right or DungeonSide.Bottom))
                {
                    bool isSideways = from.Side == DungeonSide.Right;
                    foreach (var (b, to) in dungeon.Rooms.SelectMany(room => room.Prefab.Openings.Select(opening => (room, opening))).ToList())
                    {
                        if (a.Used.Contains(from)) break;
                        if (to.Side != from.Opposite || b.Used.Contains(to)) continue;

                        bool isFacing = isSideways ? a.Top + from.Y == b.Top + to.Y : a.Left + from.X == b.Left + to.X;
                        int distance = isSideways ? b.Left - a.Area.Right : b.Top - a.Area.Bottom;
                        if (!isFacing || distance is < 0 or 1 or > MaxLink) continue;
                        if (distance == 0)
                        {
                            Link(links, a, from, b, to);
                            continue;
                        }

                        var prefab = isSideways ? DungeonPrefab.Corridor(distance) : DungeonPrefab.Shaft(distance);
                        var entrance = prefab.Openings.First(opening => opening.Side == from.Opposite);
                        var passage = Join(a, from, prefab, entrance);
                        if (!Fits(dungeon, passage.Area)) continue;
                        Link(links, a, from, passage, entrance);
                        Link(links, passage, prefab.Openings.First(opening => opening.Side == from.Side), b, to);
                        dungeon.Rooms.Add(passage);
                    }
                }
            }
        }

        private static void RemoveDeadEnds(Dungeon dungeon, List<(DungeonRoom, DungeonRoom)> links)
        {
            while (dungeon.Rooms.Find(room => room.Prefab.IsPassage && room.Used.Count < 2) is DungeonRoom deadEnd)
            {
                int index = links.FindIndex(link => ReferenceEquals(link.Item1, deadEnd) || ReferenceEquals(link.Item2, deadEnd));
                var (a, b) = links[index];
                var other = ReferenceEquals(a, deadEnd) ? b : a;
                other.Used.RemoveWhere(opening => Touches(other, opening, deadEnd.Area));
                links.RemoveAt(index);
                dungeon.Rooms.Remove(deadEnd);
            }
        }

        /// <summary>Whether an opening of a room leads into an area.</summary>
        private static bool Touches(DungeonRoom room, DungeonOpening opening, Rectangle area)
        {
            int x = room.Left + opening.X, y = room.Top + opening.Y;
            return opening.Side switch
            {
                DungeonSide.Left => area.Contains(x - 1, y),
                DungeonSide.Right => area.Contains(x + 1, y),
                DungeonSide.Top => area.Contains(x, y - 1),
                _ => area.Contains(x, y + 1)
            };
        }
    }
}
