using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.WorldGeneration;

namespace TileMaster.Map
{
    /// <summary>A trap of a new world: a plate on the floor, and what it is wired to.</summary>
    public sealed record GeneratedTrap(Point Plate, Point Trap, TileType Type, WireColor Color);

    /// <summary>A trap of a new world that goes off when a chest is opened. The chest is its top left tile.</summary>
    public sealed record ChestTrap(Point Chest, Point Trap, TileType Type, WireColor Color);

    /// <summary>Hides traps in the caves and the dungeons of new worlds.</summary>
    public static class TrapGenerator
    {
        /// <summary>Tiles of the layers with caves for each trap, on average.</summary>
        private const int TilesPerTrap = 5000;
        /// <summary>Random places tried for each trap of the caves before giving up on it.</summary>
        private const int Attempts = 60;
        /// <summary>How far down from a random place in a cave its floor can be.</summary>
        private const int MaxDrop = 20;
        /// <summary>How many of the rooms of a dungeon have a trap, from 0 to 1.</summary>
        private const double RoomChance = 0.7;

        /// <summary>How many of the chests below the surface are wired to a trap, from 0 to 1.</summary>
        private const double ChestChance = 0.35;

        /// <summary>Tiles between two plates, at least: this many to the sides, or this many up or down.</summary>
        private const int DistanceX = 12;
        private const int DistanceY = 8;

        /// <summary>How far a trap is from its plate, in tiles. Closer ones would be seen, and there has to be time to get away.</summary>
        private const int MinSideDistance = 5;
        private const int MaxSideDistance = 24;
        private const int MinHeight = 4;
        private const int MaxHeight = 16;

        /// <summary>How far an explosive trap in a wall is from its plate, in tiles. Further away it would hurt nobody.</summary>
        private const int MinExplosiveDistance = 2;
        private const int MaxExplosiveDistance = 5;
        /// <summary>The hardest floor that an explosive trap is hidden under. Less gets through harder ones.</summary>
        private const int MaxFloorHardness = 70;

        /// <summary>Each trap of the world is one of these at random, or the next one that fits there.</summary>
        private static readonly TileType[] Kinds = { TileType.DartTrap, TileType.DartTrap, TileType.BoulderTrap, TileType.ExplosiveTrap };
        /// <summary>The same for the traps of chests.</summary>
        private static readonly TileType[] ChestKinds = { TileType.ExplosiveTrap, TileType.ExplosiveTrap, TileType.DartTrap, TileType.BoulderTrap };

        /// <summary>Open tiles over a plate, with its own, for someone to walk there.</summary>
        private const int Headroom = 3;

        private static readonly HashSet<TileType> CaveGround = new HashSet<TileType>
        {
            TileType.Stone, TileType.Granite, TileType.Dirt, TileType.Clay, TileType.Mud, TileType.Sandstone, TileType.Ice,
            TileType.VoidStone, TileType.VoidGranite, TileType.VoidDirt, TileType.Basalt, TileType.Ash
        };
        private static readonly HashSet<TileType> DungeonGround = new HashSet<TileType> { TileType.DungeonBrick };
        /// <summary>The blocks around chests: those of the dungeon, and of the buildings of the caves.</summary>
        private static readonly HashSet<TileType> ChestGround = CaveGround.Concat(DungeonGround).Concat(Structure.Underground.Concat(Structure.Underworld).Select(plan => plan.Block)).ToHashSet();

        private static readonly Point[] _sides = { new Point(0, -1), new Point(0, 1), new Point(-1, 0), new Point(1, 0) };

        /// <summary>
        /// Wires some of the chests below the surface to a trap next to who opens them. Must be called before <see cref="Generate"/>,
        /// whose traps have more places to choose from.
        /// </summary>
        public static List<ChestTrap> TrapChests(Map map, Random random)
        {
            var chests = map.Chunks.Where(chunk => chunk != null).SelectMany(chunk => chunk.Tiles)
                .Where(tile => tile?.PlacedItem?.IsContainer == true && map.GetLayer(tile.Y) >= Layer.Caverns).ToList();
            var traps = new List<ChestTrap>();
            foreach (var chest in chests)
            {
                if (random.NextDouble() < ChestChance && TryTrapChest(map, random, chest) is ChestTrap trap) traps.Add(trap);
            }
            return traps;
        }

        private static ChestTrap TryTrapChest(Map map, Random random, Tile chest)
        {
            int bottom = chest.Y + chest.PlacedItem.Height - 1, right = chest.X + chest.PlacedItem.Width - 1;
            // At one side of the chest or the other, where someone stands who opens it
            var sides = new[] { (Edge: chest.X, Stand: chest.X - 1), (Edge: right, Stand: right + 1) };
            var kinds = ChestKinds.ToArray();
            random.Shuffle(sides);
            random.Shuffle(kinds);
            foreach (var kind in kinds)
            {
                foreach (var side in sides)
                {
                    var stand = new Point(side.Stand, bottom);
                    if (!CanStandAt(map, stand, ChestGround)) continue;

                    var places = FindPlaces(map, kind, stand, ChestGround).ToList();
                    if (kind == TileType.ExplosiveTrap) places.Add(FindInFloor(map, stand));
                    var choices = places.ToArray();
                    random.Shuffle(choices);
                    if (TryWire(map, random, new Point(side.Edge, bottom), kind, choices, new Point(chest.X, chest.Y)) is var (trap, color))
                    {
                        return new ChestTrap(new Point(chest.X, chest.Y), trap, kind, color);
                    }
                }
            }
            return null;
        }

        /// <summary>Must be called when everything else of the world is finished.</summary>
        public static List<GeneratedTrap> Generate(Map map, Random random, IEnumerable<Dungeon> dungeons)
        {
            var traps = new List<GeneratedTrap>();
            // The first room belongs to the skeleton king, who is enough
            foreach (var room in dungeons.SelectMany(dungeon => dungeon.Rooms.Skip(1)))
            {
                if (random.NextDouble() < RoomChance) AddToRoom(map, random, room.Area, traps);
            }

            int top = Enumerable.Range(0, map.TilesHigh).First(y => map.GetLayer(y) >= Layer.Caverns);
            int count = map.TilesWide * (map.TilesHigh - top) / TilesPerTrap;
            for (int i = 0; i < count; i++)
            {
                for (int attempt = 0; attempt < Attempts; attempt++)
                {
                    var place = FindFloor(map, random.Next(map.TilesWide), random.Next(top, map.TilesHigh));
                    if (place is Point plate && TryAdd(map, random, plate, CaveGround, traps)) break;
                }
            }
            return traps;
        }

        private static void AddToRoom(Map map, Random random, Rectangle area, List<GeneratedTrap> traps)
        {
            var places = (from y in Enumerable.Range(area.Top, area.Height)
                          from x in Enumerable.Range(area.Left, area.Width)
                          select new Point(x, y)).ToArray();
            random.Shuffle(places);
            foreach (var place in places)
            {
                if (TryAdd(map, random, place, DungeonGround, traps)) return;
            }
        }

        /// <summary>The open tile over the floor below a place, or null if that is inside the ground or too high.</summary>
        private static Point? FindFloor(Map map, int x, int y)
        {
            if (!IsOpen(map.GetTileAt(x, y))) return null;
            for (int drop = 1; drop <= MaxDrop; drop++)
            {
                if (!IsOpen(map.GetTileAt(x, y + drop))) return new Point(x, y + drop - 1);
            }
            return null;
        }

        /// <summary>Whether there is a floor below a place, and room over it for someone.</summary>
        private static bool CanStandAt(Map map, Point place, HashSet<TileType> ground)
        {
            for (int i = 0; i < Headroom; i++)
            {
                if (!IsOpen(map.GetTileAt(place.X, place.Y - i))) return false;
            }
            return map.GetTileAt(place.X, place.Y).Water == 0 && IsGround(map.GetTileAt(place.X, place.Y + 1), ground);
        }

        /// <summary>Puts a trap in the first of some places that a wire gets to, and lays the wire.</summary>
        /// <param name="source">Where the signal comes from.</param>
        /// <param name="own">A tile of the item that the signal comes from, or null if it isn't there yet.</param>
        private static (Point Trap, WireColor Color)? TryWire(Map map, Random random, Point source, TileType kind, IEnumerable<Point?> places, Point? own = null)
        {
            foreach (var place in places)
            {
                if (place is not Point trap) continue;
                var path = GetPath(source, trap);
                if (PickColor(map, random, path, own) is not WireColor color) continue;

                map.SetTile(map.GetTileAt(trap.X, trap.Y), (int)kind);
                foreach (var position in path) map.wiring.Lay(position, color);
                return (trap, color);
            }
            return null;
        }

        /// <param name="ground">The blocks that the plate can be on, and that the trap can be hidden between.</param>
        private static bool TryAdd(Map map, Random random, Point plate, HashSet<TileType> ground, List<GeneratedTrap> traps)
        {
            if (!CanStandAt(map, plate, ground) || map.GetTileAt(plate.X, plate.Y).Wires != 0) return false;
            if (traps.Any(other => Math.Abs(other.Plate.X - plate.X) < DistanceX && Math.Abs(other.Plate.Y - plate.Y) < DistanceY)) return false;

            var kinds = Kinds.ToArray();
            random.Shuffle(kinds);
            foreach (var kind in kinds)
            {
                var places = FindPlaces(map, kind, plate, ground);
                random.Shuffle(places);
                if (TryWire(map, random, plate, kind, places) is not var (trap, color)) continue;

                map.SetTile(map.GetTileAt(plate.X, plate.Y), (int)TileType.PressurePlate);
                traps.Add(new GeneratedTrap(plate, trap, kind, color));
                return true;
            }
            return false;
        }

        /// <summary>The blocks around a plate that can become a trap of a kind. Null for the directions without any.</summary>
        private static Point?[] FindPlaces(Map map, TileType kind, Point plate, HashSet<TileType> ground)
        {
            Point? Beside(int direction, int min, int max) => FindWall(map, plate + new Point(0, -1), new Point(direction, 0), min, max, ground);
            Point? above = FindWall(map, plate, new Point(0, -1), MinHeight, MaxHeight, ground);
            return kind switch
            {
                TileType.BoulderTrap => new[] { above is Point trap && CanFall(map, trap, plate) ? above : null },
                TileType.ExplosiveTrap => new[]
                {
                    Beside(-1, MinExplosiveDistance, MaxExplosiveDistance),
                    Beside(1, MinExplosiveDistance, MaxExplosiveDistance),
                    FindUnderFloor(map, plate, ground)
                },
                // At the height of the body of who walks there
                _ => new[] { Beside(-1, MinSideDistance, MaxSideDistance), Beside(1, MinSideDistance, MaxSideDistance), above }
            };
        }

        /// <summary>Whether a boulder gets from its trap down to who stands on the plate.</summary>
        private static bool CanFall(Map map, Point trap, Point plate)
        {
            if (Boulder.FindStart(map, trap) is not Vector2 start) return false;
            int top = (int)start.Y - Boulder.Size / 2;
            return !Projectile.IsHittingBlock(new Rectangle((int)start.X - Boulder.Size / 2, top, Boulder.Size, plate.Y * Global.TileSize - top), map);
        }

        /// <summary>The block below the one that the plate is on.</summary>
        private static Point? FindUnderFloor(Map map, Point plate, HashSet<TileType> ground)
        {
            var floor = map.GetTileAt(plate.X, plate.Y + 1);
            var tile = map.GetTileAt(plate.X, plate.Y + 2);
            bool fits = Global.ReferenceTiles[floor.TileId].Hardness <= MaxFloorHardness && IsGround(tile, ground) && tile.Wires == 0;
            return fits ? new Point(plate.X, plate.Y + 2) : null;
        }

        /// <summary>
        /// The block that someone stands on, if it is too hard to hide a trap under it. It can be seen there, by who looks. With another
        /// one below, it doesn't open a way out of the dungeon.
        /// </summary>
        private static Point? FindInFloor(Map map, Point place)
        {
            var floor = map.GetTileAt(place.X, place.Y + 1);
            bool fits = Global.ReferenceTiles[floor.TileId].Hardness > MaxFloorHardness && floor.Wires == 0
                && IsGround(map.GetTileAt(place.X, place.Y + 2), ChestGround);
            return fits ? new Point(place.X, place.Y + 1) : null;
        }

        /// <summary>Looks for the block at the end of the open way from a place in one direction.</summary>
        /// <returns>Null if it is too close or too far, or can't be a trap.</returns>
        private static Point? FindWall(Map map, Point from, Point direction, int min, int max, HashSet<TileType> ground)
        {
            var position = from;
            for (int distance = 1; distance <= max; distance++)
            {
                position += direction;
                var tile = map.GetTileAt(position.X, position.Y);
                if (IsOpen(tile)) continue;

                // Nothing that needs the block may stand on it. With another one behind, it doesn't open a way into a dungeon when it is mined
                var above = map.GetTileAt(position.X, position.Y - 1);
                var behind = map.GetTileAt(position.X + direction.X, position.Y + direction.Y);
                bool fits = distance >= min && IsGround(tile, ground) && tile.Wires == 0 && IsGround(behind, ground)
                    && (IsOpen(above) || above is { IsSolid: true });
                return fits ? position : null;
            }
            return null;
        }

        internal static bool IsOpen(Tile tile) => tile is { TileId: (int)TileType.Air, IsOccupied: false, PlacedItem: null } && tile.MultiTileOffset == Point.Zero;

        private static bool IsGround(Tile tile, HashSet<TileType> ground) => tile is { IsSlope: false } && ground.Contains((TileType)tile.TileId);

        /// <summary>The tiles of the wire: straight up or down, or through the floor, and from there up or down to the trap.</summary>
        private static List<Point> GetPath(Point plate, Point trap)
        {
            var path = new List<Point>();
            if (trap.X == plate.X)
            {
                for (int y = Math.Min(plate.Y, trap.Y); y <= Math.Max(plate.Y, trap.Y); y++) path.Add(new Point(plate.X, y));
                return path;
            }
            path.Add(plate);
            int step = Math.Sign(trap.X - plate.X);
            for (int x = plate.X; x != trap.X; x += step) path.Add(new Point(x, plate.Y + 1));
            int down = trap.Y > plate.Y + 1 ? 1 : -1;
            for (int y = plate.Y + 1; y != trap.Y + down; y += down) path.Add(new Point(trap.X, y));
            return path;
        }

        private static bool IsSameItem(Map map, CollisionTile tile, Point? other) =>
            other is Point place && map.GetMasterTile(tile) is { PlacedItem: not null } item && item == map.GetMasterTile(map.GetTileAt(place.X, place.Y));

        /// <summary>A color for a wire that doesn't touch the others, or null if there is none or something that reacts to signals is in the way.</summary>
        /// <param name="own">A tile of the door or the chest that it is for, or null for anything else.</param>
        internal static WireColor? PickColor(Map map, Random random, List<Point> path, Point? own = null)
        {
            var free = WiringManager.Colors.ToList();
            foreach (var position in path)
            {
                var tile = map.GetTileAt(position.X, position.Y);
                if (tile == null || (map.wiring.IsDevice(tile) && !IsSameItem(map, tile, own))) return null;
                foreach (var place in _sides.Select(side => position + side).Append(position))
                {
                    free.RemoveAll(color => WiringManager.HasWire(map.GetTileAt(place.X, place.Y), color));
                }
            }
            return free.Count > 0 ? free[random.Next(free.Count)] : null;
        }
    }
}
