using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TileMaster.WorldGeneration
{
    /// <summary>A room or passage of a dungeon: a <see cref="DungeonPrefab"/> at a place.</summary>
    /// <param name="Left">Its first column, with the walls.</param>
    /// <param name="Top">Its first row, with the walls.</param>
    public sealed record DungeonRoom(DungeonPrefab Prefab, int Left, int Top)
    {
        public Rectangle Area => new Rectangle(Left, Top, Prefab.Width, Prefab.Height);

        /// <summary>The openings that lead to another room. All the others are walled up.</summary>
        public HashSet<DungeonOpening> Used { get; } = new HashSet<DungeonOpening>();

        /// <summary>Where the first tile of its prefab with a symbol is in the world, or null if it has none.</summary>
        public Point? FindFirst(char symbol)
        {
            int row = System.Array.FindIndex(Prefab.Rows, line => line.Contains(symbol));
            return row < 0 ? null : new Point(Left + Prefab.Rows[row].IndexOf(symbol), Top + row);
        }
    }

    /// <summary>A room with a chest behind a secret door, that no other way leads to.</summary>
    /// <param name="Host">The room with the door in its wall.</param>
    /// <param name="Door">The top tile of the door.</param>
    public sealed record DungeonVault(DungeonRoom Room, DungeonRoom Host, Point Door)
    {
        /// <summary>The top left tile of its chest.</summary>
        public Point Chest => Room.FindFirst('C').Value;
    }

    /// <summary>A maze of rooms of dungeon brick without any entrance. All of its rooms are inside the ellipse, with their walls.</summary>
    public sealed record Dungeon(int X, int Y, int RadiusX, int RadiusY) : Enclave(X, Y, RadiusX, RadiusY)
    {
        /// <summary>The first one is the one in the middle. All of them are linked.</summary>
        public List<DungeonRoom> Rooms { get; } = new List<DungeonRoom>();

        /// <summary>The rooms behind secret doors, which are not in <see cref="Rooms"/>. Their levers are placed by <see cref="Map.SecretDoorWirer"/>.</summary>
        public List<DungeonVault> Vaults { get; } = new List<DungeonVault>();

        /// <summary>The top left tile of each chest. They are placed when the map has its chunks, like the lights.</summary>
        public List<Point> Chests { get; } = new List<Point>();
        public List<Point> Lights { get; } = new List<Point>();

        /// <summary>The top left tile of the throne of the skeleton king, in the first room. Placed like the chests.</summary>
        public Point? Throne { get; set; }
    }
}
