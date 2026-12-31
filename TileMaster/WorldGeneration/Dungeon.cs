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
    }

    /// <summary>A maze of rooms of dungeon brick without any entrance. All of its rooms are inside the ellipse, with their walls.</summary>
    public sealed record Dungeon(int X, int Y, int RadiusX, int RadiusY) : Enclave(X, Y, RadiusX, RadiusY)
    {
        /// <summary>The first one is the one in the middle. All of them are linked.</summary>
        public List<DungeonRoom> Rooms { get; } = new List<DungeonRoom>();

        /// <summary>The top left tile of each chest. They are placed when the map has its chunks, like the lights.</summary>
        public List<Point> Chests { get; } = new List<Point>();
        public List<Point> Lights { get; } = new List<Point>();

        /// <summary>The top left tile of the throne of the skeleton king, in the first room. Placed like the chests.</summary>
        public Point? Throne { get; set; }
    }
}
