using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration.Passes
{
    /// <summary>
    /// Builds the dungeons at the places of <see cref="DungeonSitePass"/>, with the rooms of <see cref="DungeonPlanner"/>. Must run after
    /// the caves are carved, and before the water and the lava. Their chests, lights and throne are placed later, by <see cref="Map.StructureGenerator"/>.
    /// </summary>
    public class DungeonPass : IWorldGenPass
    {
        public string Name => "Building dungeons";

        /// <summary>Rooms, without the passages, for each chest. The others that could have one stay empty.</summary>
        private const int RoomsPerChest = 3;
        private const int MinChests = 3;

        public void Apply(WorldGenContext context, Random random)
        {
            foreach (var dungeon in context.Dungeons)
            {
                DungeonPlanner.AddRooms(dungeon, random);
                PlaceChests(dungeon, random);
                DungeonPlanner.AddVaults(dungeon, random);
                var rooms = dungeon.Rooms.Concat(dungeon.Vaults.Select(vault => vault.Room)).ToList();
                foreach (var room in rooms) BuildShell(context, room);
                FillGaps(context, dungeon);
                foreach (var room in rooms) Open(context, dungeon, room);
                foreach (var vault in dungeon.Vaults) FitToDoor(context, vault);
            }
        }

        private static void SetBrick(WorldGenContext context, int x, int y)
        {
            context.Tiles[x, y] = (int)TileType.DungeonBrick;
            context.Walls[x, y] = (int)TileType.DungeonBrick;
        }

        private static void BuildShell(WorldGenContext context, DungeonRoom room)
        {
            var area = room.Area;
            area.Inflate(DungeonPlanner.Shell, DungeonPlanner.Shell);
            for (int x = area.Left; x < area.Right; x++)
                for (int y = area.Top; y < area.Bottom; y++) SetBrick(context, x, y);
        }

        /// <summary>Turns the rock that is enclosed by the dungeon into brick too.</summary>
        private static void FillGaps(WorldGenContext context, Dungeon dungeon)
        {
            var area = new Rectangle(dungeon.X - dungeon.RadiusX - 1, dungeon.Y - dungeon.RadiusY - 1, 2 * dungeon.RadiusX + 3, 2 * dungeon.RadiusY + 3);
            var start = new Point(area.Left, area.Top);
            var outside = new HashSet<Point> { start };
            var queue = new Queue<Point>(outside);
            while (queue.TryDequeue(out var tile))
            {
                foreach (var next in new[] { new Point(tile.X + 1, tile.Y), new Point(tile.X - 1, tile.Y), new Point(tile.X, tile.Y + 1), new Point(tile.X, tile.Y - 1) })
                {
                    if (area.Contains(next) && context.Tiles[next.X, next.Y] != (int)TileType.DungeonBrick && outside.Add(next)) queue.Enqueue(next);
                }
            }
            for (int x = area.Left; x < area.Right; x++)
            {
                for (int y = area.Top; y < area.Bottom; y++)
                {
                    if (!outside.Contains(new Point(x, y))) SetBrick(context, x, y);
                }
            }
        }

        private static void Open(WorldGenContext context, Dungeon dungeon, DungeonRoom room)
        {
            for (int y = 0; y < room.Prefab.Height; y++)
            {
                for (int x = 0; x < room.Prefab.Width; x++)
                {
                    char symbol = room.Prefab.Rows[y][x];
                    var tile = symbol switch
                    {
                        '#' or '<' or '>' or '^' or 'v' => TileType.DungeonBrick,
                        '=' => TileType.WoodenPlatform,
                        _ => TileType.Air
                    };
                    context.Tiles[room.Left + x, room.Top + y] = (int)tile;
                    if (symbol == 'B' && room == dungeon.Rooms[0]) dungeon.Throne ??= new Point(room.Left + x, room.Top + y);
                    if (symbol == 'T') dungeon.Lights.Add(new Point(room.Left + x, room.Top + y));
                }
            }

            foreach (var opening in room.Used)
            {
                bool isInWall = opening.Side is DungeonSide.Left or DungeonSide.Right;
                for (int i = 0; i < DungeonOpening.Size; i++)
                {
                    int x = room.Left + opening.X + (isInWall ? 0 : i), y = room.Top + opening.Y + (isInWall ? i : 0);
                    context.Tiles[x, y] = (int)(opening.Side == DungeonSide.Bottom ? TileType.WoodenPlatform : TileType.Air);
                }
            }
        }

        /// <summary>Lowers the opening of a vault to the height of its door, in the walls of both rooms.</summary>
        private static void FitToDoor(WorldGenContext context, DungeonVault vault)
        {
            int inner = vault.Door.X < vault.Room.Left ? vault.Door.X + 1 : vault.Door.X - 1;
            context.Tiles[vault.Door.X, vault.Door.Y - 1] = (int)TileType.DungeonBrick;
            context.Tiles[inner, vault.Door.Y - 1] = (int)TileType.DungeonBrick;
        }

        /// <summary>Chooses which rooms have a chest: first those at the end of the way, which are worth it then.</summary>
        private static void PlaceChests(Dungeon dungeon, Random random)
        {
            int count = Math.Max(MinChests, dungeon.Rooms.Count(room => !room.Prefab.IsPassage) / RoomsPerChest);
            foreach (var room in dungeon.Rooms.Where(room => room.Prefab.Rows.Any(row => row.Contains('C'))).OrderBy(room => room.Used.Count).ThenBy(_ => random.Next()).Take(count))
            {
                dungeon.Chests.Add(room.FindFirst('C').Value);
            }
        }
    }
}
