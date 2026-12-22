using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;

namespace TileMaster.WorldGeneration
{
    /// <summary>A large chamber; the tunnels link these to each other and to the surface.</summary>
    public readonly record struct Cavern(int X, int Y, int RadiusX, int RadiusY);

    /// <summary>The world being generated, shared by all passes.</summary>
    public class WorldGenContext
    {
        /// <summary>Thickness of <see cref="WorldLayer.Surface"/>.</summary>
        public const int SurfaceThickness = 10;
        /// <summary>Tiles at the sides and bottom of the map that caves never open.</summary>
        public const int Border = 3;

        public int Seed { get; }
        public int Width { get; }
        public int Height { get; }
        public int GroundLevel { get; }
        public int RockLevel { get; }

        /// <summary>First row of <see cref="WorldLayer.Deep"/>.</summary>
        public int DeepLevel => RockLevel + (Height - RockLevel) * 55 / 100;

        /// <summary>Column where new players appear.</summary>
        public int SpawnX => Width / 2;

        /// <summary>Foreground blocks, as <see cref="TileType"/> ids.</summary>
        public int[,] Tiles { get; }
        /// <summary>Background walls, as <see cref="TileType"/> ids.</summary>
        public int[,] Walls { get; }

        /// <summary>Amount of water in each tile, see <see cref="Entity.Tiles.CollisionTile.Water"/>.</summary>
        public ushort[,] Water { get; }

        /// <summary>Row of the first block of each column, before any cave opens it.</summary>
        public int[] Surface { get; set; }
        /// <summary>Row where rock takes over from dirt in each column.</summary>
        public int[] RockLine { get; set; }

        /// <summary>
        /// Tiles to be emptied. Cave passes draw here instead of on <see cref="Tiles"/>, so caves can be smoothed
        /// as a whole without losing which material was there.
        /// </summary>
        public bool[,] Caves { get; }
        public List<Cavern> Caverns { get; } = new List<Cavern>();
        /// <summary>Columns where a cave opens to the surface.</summary>
        public List<int> Entrances { get; } = new List<int>();

        public WorldGenContext(int seed, int width, int height, int groundLevel, int rockLevel)
        {
            Seed = seed;
            Width = width;
            Height = height;
            GroundLevel = groundLevel;
            RockLevel = rockLevel;
            Tiles = new int[width, height];
            Walls = new int[width, height];
            Water = new ushort[width, height];
            Caves = new bool[width, height];
            Surface = new int[width];
            RockLine = new int[width];
        }

        public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public bool IsGround(int x, int y) => Contains(x, y) && y >= Surface[x];

        /// <summary>Marks a tile as cave, unless it is on the border of the map or in the sky.</summary>
        public void Carve(int x, int y)
        {
            if (x >= Border && x < Width - Border && y < Height - Border && IsGround(x, y)) Caves[x, y] = true;
        }

        /// <summary>Rows of a single layer in a column: Top is included and Bottom is not. Empty if Top >= Bottom.</summary>
        public (int Top, int Bottom) GetLayerRange(WorldLayer layer, int x)
        {
            int dirtTop = Surface[x] + SurfaceThickness;
            int rockTop = Math.Max(dirtTop, RockLine[x]);
            return layer switch
            {
                WorldLayer.Surface => (Surface[x], dirtTop),
                WorldLayer.Dirt => (dirtTop, rockTop),
                WorldLayer.Rock => (rockTop, DeepLevel),
                WorldLayer.Deep => (DeepLevel, Height),
                _ => throw new ArgumentException($"{layer} is not a single layer", nameof(layer))
            };
        }
    }
}
