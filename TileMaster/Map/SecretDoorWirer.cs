using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.WorldGeneration;

namespace TileMaster.Map
{
    /// <summary>The lever of a secret door of a new world.</summary>
    public sealed record SecretLever(DungeonVault Vault, Point Lever, WireColor Color);

    /// <summary>Hides the levers that open the secret doors of new dungeons, and wires them.</summary>
    public static class SecretDoorWirer
    {
        /// <summary>How far a lever is from its door, in tiles, at most. Further away the door might not be loaded, and nobody would find it.</summary>
        private const int MaxDistanceX = 45;
        private const int MaxDistanceY = 30;
        /// <summary>How high it is over the floor, in tiles.</summary>
        private const int Height = 1;

        /// <summary>Must be called when the doors are there and nothing else changes the rooms, but before the traps, which keep away from the wires.</summary>
        public static List<SecretLever> Generate(Map map, Random random, IEnumerable<Dungeon> dungeons)
        {
            var levers = new List<SecretLever>();
            foreach (var dungeon in dungeons)
            {
                foreach (var vault in dungeon.Vaults)
                {
                    // In another room, or else in the one with the door
                    var others = dungeon.Rooms.Where(room => room != vault.Host).SelectMany(room => FindPlaces(map, room, vault.Door)).ToArray();
                    var own = FindPlaces(map, vault.Host, vault.Door).ToArray();
                    random.Shuffle(others);
                    random.Shuffle(own);
                    foreach (var place in others.Concat(own))
                    {
                        if (TryAdd(map, random, vault, place) is not SecretLever lever) continue;
                        levers.Add(lever);
                        break;
                    }
                }
            }
            return levers;
        }

        /// <summary>The open tiles at the walls of a room, within reach of who stands there.</summary>
        private static IEnumerable<Point> FindPlaces(Map map, DungeonRoom room, Point door)
        {
            for (int x = room.Left; x < room.Area.Right; x++)
            {
                for (int y = room.Top + 1; y < room.Area.Bottom; y++)
                {
                    if (Math.Abs(x - door.X) > MaxDistanceX || Math.Abs(y - door.Y) > MaxDistanceY) continue;
                    bool isOpen = Enumerable.Range(0, Height + 1).All(down => TrapGenerator.IsOpen(map.GetTileAt(x, y + down)));
                    if (isOpen && IsBrick(map.GetTileAt(x, y + Height + 1)) && (IsBrick(map.GetTileAt(x - 1, y)) || IsBrick(map.GetTileAt(x + 1, y)))) yield return new Point(x, y);
                }
            }
        }

        private static bool IsBrick(Tile tile) => tile is { TileId: (int)TileType.DungeonBrick, IsSlope: false };

        private static SecretLever TryAdd(Map map, Random random, DungeonVault vault, Point lever)
        {
            var door = new Point(vault.Door.X, vault.Door.Y + 1);
            // Around one corner or the other
            foreach (var corner in new[] { new Point(lever.X, door.Y), new Point(door.X, lever.Y) })
            {
                var path = GetLine(lever, corner).Union(GetLine(corner, door)).ToList();
                if (TrapGenerator.PickColor(map, random, path, door) is not WireColor color) continue;

                var tile = map.GetTileAt(lever.X, lever.Y);
                if (!map.PlaceItem(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)Items.Lever])) return null;
                foreach (var position in path) map.wiring.Lay(position, color);
                return new SecretLever(vault, lever, color);
            }
            return null;
        }

        private static IEnumerable<Point> GetLine(Point from, Point to)
        {
            var step = new Point(Math.Sign(to.X - from.X), Math.Sign(to.Y - from.Y));
            for (var position = from; position != to; position += step) yield return position;
            yield return to;
        }
    }
}
