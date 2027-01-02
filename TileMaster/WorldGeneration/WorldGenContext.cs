using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Map;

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

        /// <summary>First row where lava can be: the lower two thirds of <see cref="WorldLayer.Deep"/>.</summary>
        public int LavaLevel => DeepLevel + (Height - DeepLevel) / 3;

        /// <summary>Column where new players appear.</summary>
        public int SpawnX => Width / 2;

        /// <summary>
        /// How many times wider the world is than one of some size, for biomes that grow with it. Never below 1, so they
        /// don't get too small in narrower worlds.
        /// </summary>
        public float GetWidthScale(WorldSize size) => Math.Max(1f, Width / (float)(size.Width * Global.ChunkSize));

        /// <summary>Foreground blocks, as <see cref="TileType"/> ids.</summary>
        public int[,] Tiles { get; }
        /// <summary>Background walls, as <see cref="TileType"/> ids.</summary>
        public int[,] Walls { get; }

        /// <summary>Amount of water in each tile, see <see cref="Entity.Tiles.CollisionTile.Water"/>.</summary>
        public ushort[,] Water { get; }
        /// <summary>Whether what <see cref="Water"/> measures is lava, see <see cref="Entity.Tiles.CollisionTile.IsLava"/>.</summary>
        public bool[,] Lava { get; }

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
        /// <summary>The huge chambers in the middle of the fungal biome, which also covers part of the caves around them. They are in <see cref="Caverns"/> too.</summary>
        public List<Cavern> FungalCaverns { get; } = new List<Cavern>();
        /// <summary>The caverns of the underworld, from left to right. They are not in <see cref="Caverns"/>.</summary>
        public List<UnderworldCavern> UnderworldCaverns { get; } = new List<UnderworldCavern>();
        /// <summary>None of the caves open them, nor the rock right around them, see <see cref="Carve"/>.</summary>
        public List<Geode> Geodes { get; } = new List<Geode>();
        /// <summary>Sealed like the geodes.</summary>
        public List<Dungeon> Dungeons { get; } = new List<Dungeon>();
        /// <summary>Everything that the caves keep out of.</summary>
        public IEnumerable<Enclave> Enclaves => Geodes.Concat<Enclave>(Dungeons);
        /// <summary>Middle of each sealed air pocket with moss.</summary>
        public List<(int X, int Y)> MossPockets { get; } = new List<(int X, int Y)>();
        /// <summary>Hollows made to hold water, before the caves that could drain them: an open tile in each, and the highest row of its water.</summary>
        public List<(int X, int Y, int Top)> Pools { get; } = new List<(int X, int Y, int Top)>();
        /// <summary>Columns where a cave opens to the surface.</summary>
        public List<int> Entrances { get; } = new List<int>();
        /// <summary>Null if the map is too small to have one.</summary>
        public Desert Desert { get; set; }
        /// <summary>Null if the map is too small to have one.</summary>
        public Tundra Tundra { get; set; }
        /// <summary>Null if there is no room left for one.</summary>
        public VoidLand Void { get; set; }
        /// <summary>Null if there is no room left for one.</summary>
        public DarkForest DarkForest { get; set; }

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
            Lava = new bool[width, height];
            Caves = new bool[width, height];
            Surface = new int[width];
            RockLine = new int[width];
        }

        public bool Contains(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;

        public bool IsGround(int x, int y) => Contains(x, y) && y >= Surface[x];

        /// <summary>Marks a tile as cave, unless it is on the border of the map, in the sky, or in or next to a geode or a dungeon.</summary>
        public void Carve(int x, int y)
        {
            if (x < Border || x >= Width - Border || y >= Height - Border || !IsGround(x, y)) return;
            foreach (var enclave in Enclaves)
            {
                if (enclave.Contains(x, y, Enclave.Rind)) return;
            }
            Caves[x, y] = true;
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
