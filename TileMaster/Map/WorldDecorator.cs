using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Map
{
    public static class WorldDecorator
    {
        private static Random _random = new Random();

        /// <summary>
        /// Decorates the world with random features like stalactites and stalagmites.
        /// Should be called after the main map generation but before chunk creation.
        /// </summary>
        /// <param name="tiles">The dictionary containing all map tiles.</param>
        public static void DecorateCaves(CollisionTile[] tiles, int mapWidth, int mapHeight)
        {
            // Decoration parameters
            float decorationChance = 0.1f; // 10% chance to place a decoration on a valid spot
            
            for (int globalId = 0; globalId < mapWidth * mapHeight; globalId++)
            {
                var currentTile = tiles[globalId];

                // We only decorate Air tiles (putting things INTO the air, attached to blocks)
                if (currentTile.TileId != (int)TileType.Air || currentTile.Water > 0)
                    continue;

                // Check depth - only decorate below RockLevel
                if (currentTile.Y < Global.RockLevel)
                    continue;

                // Random chance check first to avoid expensive checks
                if (_random.NextDouble() > decorationChance)
                    continue;

                // 1. Identify context
                // We need neighbors: Up, Down
                int upId = globalId - mapWidth;
                int downId = globalId + mapWidth;

                bool hasCeiling = IsSolidBlock(tiles, upId);
                bool hasFloor = IsSolidBlock(tiles, downId);

                if (hasCeiling && hasFloor)
                {
                    // If we have both ceiling and floor (1 block high gap), pick one randomly
                    if (_random.NextDouble() > 0.5)
                    {
                         var newTile = CreateDecorationTile((int)TileType.Stalactite, currentTile.X, currentTile.Y, globalId);
                         tiles[globalId] = newTile;
                    }
                    else
                    {
                         var newTile = CreateDecorationTile((int)TileType.Stalagmite, currentTile.X, currentTile.Y, globalId);
                         tiles[globalId] = newTile;
                    }
                }
                else if (hasCeiling)
                {
                    // Potential Stalactite (hanging from roof)
                    var newTile = CreateDecorationTile((int)TileType.Stalactite, currentTile.X, currentTile.Y, globalId);
                    tiles[globalId] = newTile;
                }
                else if (hasFloor)
                {
                    // Potential Stalagmite (standing on floor)
                    var newTile = CreateDecorationTile((int)TileType.Stalagmite, currentTile.X, currentTile.Y, globalId);
                    tiles[globalId] = newTile;
                }
            }
        }

        /// <summary>The least distance between fungal trees, sideways and up and down.</summary>
        private const int FungalTreeGapX = 5;
        private const int FungalTreeGapY = 4;

        /// <summary>
        /// Plants giant mushrooms on the fungal grass of the caves.
        /// Must be called at the same time as <see cref="PlantTrees"/>.
        /// </summary>
        /// <returns>The number of trees planted.</returns>
        public static int PlantFungalTrees(Map map, Random random)
        {
            var feet = new List<(int X, int Y)>();
            for (int y = 1; y < map.TilesHigh; y++)
            {
                for (int x = 0; x < map.TilesWide; x++)
                {
                    if (map.GetTileAt(x, y)?.TileId != (int)TileType.FungalGrass) continue;
                    if (map.GetTileAt(x, y - 1) is not CollisionTile foot || foot.TileId != (int)TileType.Air || foot.Water > 0) continue;

                    // Some of the places stay empty, or they would be in rows
                    if (random.Next(3) == 0) continue;
                    if (feet.Exists(other => Math.Abs(other.X - x) < FungalTreeGapX && Math.Abs(other.Y - y) < FungalTreeGapY)) continue;
                    if (FeatureGenerator.PlantTree(map, x, y - 1, random, TreeSpecies.Fungal)) feet.Add((x, y));
                }
            }
            return feet.Count;
        }

        /// <summary>The least distance between the burning trees, sideways and up and down.</summary>
        private const int AshTreeGapX = 9;
        private const int AshTreeGapY = 6;

        /// <summary>
        /// Plants burning trees on the ash grass of the underworld.
        /// Must be called at the same time as <see cref="PlantTrees"/>.
        /// </summary>
        /// <param name="reserved">Areas that stay clear, with buildings.</param>
        /// <returns>The number of trees planted.</returns>
        public static int PlantAshTrees(Map map, Random random, IReadOnlyList<Rectangle> reserved)
        {
            var feet = new List<(int X, int Y)>();
            for (int y = map.TilesHigh / 2; y < map.TilesHigh; y++)
            {
                for (int x = 0; x < map.TilesWide; x++)
                {
                    if (map.GetTileAt(x, y)?.TileId != (int)TileType.AshGrass) continue;
                    if (map.GetTileAt(x, y - 1) is not CollisionTile foot || foot.TileId != (int)TileType.Air || foot.Water > 0) continue;
                    if (reserved.Any(area => x >= area.Left - AshTreeGapX && x < area.Right + AshTreeGapX && y >= area.Top && y <= area.Bottom)) continue;

                    // Some of the places stay empty, or they would be in rows
                    if (random.Next(5) != 0) continue;
                    if (feet.Exists(other => Math.Abs(other.X - x) < AshTreeGapX && Math.Abs(other.Y - y) < AshTreeGapY)) continue;
                    if (FeatureGenerator.PlantTree(map, x, y - 1, random)) feet.Add((x, y));
                }
            }
            return feet.Count;
        }

        /// <summary>The least distance between crystal trees, sideways and up and down.</summary>
        private const int CrystalTreeGapX = 11;
        private const int CrystalTreeGapY = 4;

        /// <summary>
        /// Plants crystal trees on the quartz inside the geodes, where there is room for them and no water.
        /// Must be called at the same time as <see cref="PlantTrees"/>.
        /// </summary>
        /// <returns>The number of trees planted.</returns>
        public static int PlantCrystalTrees(Map map, Random random)
        {
            var feet = new List<(int X, int Y)>();
            for (int y = 1; y < map.TilesHigh; y++)
            {
                for (int x = 0; x < map.TilesWide; x++)
                {
                    if (TreeSpecies.FromQuartz(map.GetTileAt(x, y)?.TileId) is not TreeSpecies species) continue;
                    if (map.GetTileAt(x, y - 1) is not CollisionTile foot || foot.TileId != (int)TileType.Air || foot.Water > 0) continue;

                    // Some of the places stay empty, or they would be in rows
                    if (random.Next(3) != 0) continue;
                    if (feet.Exists(other => Math.Abs(other.X - x) < CrystalTreeGapX && Math.Abs(other.Y - y) < CrystalTreeGapY)) continue;
                    if (FeatureGenerator.PlantTree(map, x, y - 1, random, species)) feet.Add((x, y));
                }
            }
            return feet.Count;
        }

        /// <summary>How many of the corners under the ceilings of the underworld have cobwebs, from 0 to 1.</summary>
        private const double CobwebChance = 0.35;

        /// <summary>The most tiles that a cobweb reaches from its corner, along the ceiling and down the wall.</summary>
        private const int MaxCobwebSize = 3;

        /// <summary>
        /// Hangs cobwebs in the corners between the ceilings and the walls of the caves of the underworld, and of the dungeons at any depth.
        /// Must be called after everything else that grows in the caves, which needs the room.
        /// </summary>
        /// <returns>The number of tiles with cobweb.</returns>
        public static int HangCobwebs(Map map, Random random)
        {
            // Not from slopes, which are open towards the corner
            // They would burn in the underworld
            bool IsWall(int x, int y) => IsFullBlock(map, x, y) && (TileType)map.GetTileAt(x, y).TileId is not (TileType.Ash or TileType.AshGrass or TileType.Basalt or TileType.BasaltBrick);

            int hung = 0;
            for (int y = 1; y < map.TilesHigh; y++)
            {
                bool isUnderworld = map.GetLayer(y) == Layer.Underworld;
                for (int x = 0; x < map.TilesWide; x++)
                {
                    if (!IsOpen(map, x, y) || !IsWall(x, y - 1)) continue;
                    if (!isUnderworld && map.GetTileAt(x, y - 1).TileId != (int)TileType.DungeonBrick) continue;
                    bool wallOnLeft = IsWall(x - 1, y);
                    if (!wallOnLeft && !IsWall(x + 1, y)) continue;
                    if (random.NextDouble() >= CobwebChance) continue;

                    // A triangle that fills the corner
                    int size = random.Next(1, MaxCobwebSize + 1);
                    int away = wallOnLeft ? 1 : -1;
                    for (int row = 0; row < size && IsOpen(map, x, y + row); row++)
                    {
                        for (int column = 0; column < size - row && IsOpen(map, x + column * away, y + row); column++)
                        {
                            map.SetTile(map.GetTileAt(x + column * away, y + row), (int)TileType.Cobweb);
                            hung++;
                        }
                    }
                }
            }
            return hung;
        }

        /// <summary>
        /// Scatters rocks, bones, crystals and the like over the ground of the surface and of the caves, see <see cref="DecorationKind"/>.
        /// Must be called when the map has all its chunks, its slopes and everything else that needs the ground, and before it is saved.
        /// </summary>
        /// <param name="reserved">Columns to leave alone on the surface, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        /// <returns>The number of decorations.</returns>
        public static int ScatterDecorations(Map map, Random random, bool[] reserved = null)
        {
            int placed = 0;
            for (int y = 1; y < map.TilesHigh; y++)
            {
                var layer = map.GetLayer(y);
                for (int x = 0; x < map.TilesWide; x++)
                {
                    if (!IsOpen(map, x, y - 1) || map.GetTileAt(x, y)?.IsSolid != true) continue;
                    if (reserved?[x] == true && layer == Layer.Surface) continue;
                    foreach (var kind in DecorationKind.All)
                    {
                        if (!kind.IsFoundOn(map.GetTileAt(x, y).TileId, layer) || random.NextDouble() >= kind.Chance) continue;

                        // There is little room for the wide ones, so they go first more often where they fit
                        var fitting = new List<TileMaster.Model.RectangleData>();
                        foreach (var sprite in kind.Sprites)
                        {
                            if (!CanStandDecoration(map, kind, x, y, sprite.Rectangle.Size, layer, reserved)) continue;
                            for (int i = 0; i < sprite.Rectangle.Width / Global.TileSize; i++) fitting.Add(sprite);
                        }
                        if (fitting.Count > 0)
                        {
                            kind.Place(map, x, y - 1, fitting[random.Next(fitting.Count)]);
                            placed++;
                        }
                        break;
                    }
                }
            }
            return placed;
        }

        /// <param name="x">The left column of the decoration.</param>
        /// <param name="groundY">The row under it.</param>
        /// <param name="size">In pixels.</param>
        private static bool CanStandDecoration(Map map, DecorationKind kind, int x, int groundY, Microsoft.Xna.Framework.Point size, Layer layer, bool[] reserved)
        {
            int width = size.X / Global.TileSize, height = size.Y / Global.TileSize;
            int top = groundY - height;
            if (top < 0 || x + width > map.TilesWide) return false;

            // In a single chunk, so that all of it is loaded whenever a part is
            if (map.GlobalToChunkIndex(x, top) != map.GlobalToChunkIndex(x + width - 1, groundY - 1)) return false;

            for (int column = x; column < x + width; column++)
            {
                if (reserved?[column] == true && layer == Layer.Surface) return false;
                var ground = map.GetTileAt(column, groundY);
                if (ground == null || ground.IsSlope || !kind.IsFoundOn(ground.TileId, layer)) return false;
                for (int row = top; row < groundY; row++)
                {
                    if (!IsOpen(map, column, row)) return false;
                }
            }
            return true;
        }

        /// <summary>Whether there is only air at a tile, without water, lava or items.</summary>
        private static bool IsOpen(Map map, int x, int y) =>
            map.GetTileAt(x, y) is CollisionTile tile && tile.TileId == (int)TileType.Air && tile.Water == 0
            && tile.PlacedItem == null && tile.MultiTileOffset == Microsoft.Xna.Framework.Point.Zero;

        /// <summary>Tiles kept free of trees on each side of the middle of the map, where new players appear.</summary>
        private const int SpawnClearing = 20;

        /// <summary>How many of the trees on grass are ipes, from 0 to 1.</summary>
        private const double IpeChance = 0.15;

        /// <summary>The ground next to a trunk may not be higher or lower than this many tiles.</summary>
        private const int MaxTreeSlope = 3;

        /// <summary>
        /// Plants trees on the grass of the surface, some of them ipes, alternating woods with open stretches that have few trees.
        /// Must be called when the map has all its chunks and before it is saved.
        /// </summary>
        /// <param name="reserved">Columns to leave alone, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        /// <returns>The number of trees planted.</returns>
        public static int PlantTrees(Map map, Random random, bool[] reserved = null)
        {
            int planted = 0;
            bool woods = random.Next(2) == 0;
            int stretchEnd = random.Next(40, 120);
            int nextIpe = random.Next(TreeSpecies.Ipes.Length); // they take turns, so a world has all of them
            int x = random.Next(5, 15);
            while (x < map.TilesWide)
            {
                if (x >= stretchEnd)
                {
                    woods = !woods;
                    stretchEnd = x + (woods ? random.Next(60, 160) : random.Next(40, 100));
                }

                var species = random.NextDouble() < IpeChance ? TreeSpecies.Ipes[nextIpe] : TreeSpecies.Common;
                if (CanPlantTree(map, x, out int groundY, reserved: reserved) && FeatureGenerator.PlantTree(map, x, groundY - 1, random, species))
                {
                    planted++;
                    if (species != TreeSpecies.Common) nextIpe = (nextIpe + 1) % TreeSpecies.Ipes.Length;
                    x += woods ? random.Next(9, 18) : random.Next(25, 50);
                }
                else
                {
                    x++;
                }
            }
            return planted;
        }

        /// <summary>How far from the water of an oasis palms grow, in tiles.</summary>
        private const int OasisReach = 14;

        /// <summary>
        /// Plants palms on the sand around water, and cacti on the rest of the sand.
        /// Must be called at the same time as <see cref="PlantTrees"/>.
        /// </summary>
        /// <param name="reserved">Columns to leave alone, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        public static void PlantDesert(Map map, Random random, bool[] reserved = null)
        {
            var nearWater = new bool[map.TilesWide];
            for (int x = 0; x < map.TilesWide; x++)
            {
                if (!(map.GetTileAt(x, FindSurface(map, x) - 1)?.Water > 0)) continue;
                int last = Math.Min(map.TilesWide - 1, x + OasisReach);
                for (int near = Math.Max(0, x - OasisReach); near <= last; near++) nearWater[near] = true;
            }

            for (int x = random.Next(5, 15); x < map.TilesWide; x++)
            {
                if (!CanPlantTree(map, x, out int groundY, TileType.Sand, reserved)) continue;
                bool planted = nearWater[x]
                    ? FeatureGenerator.PlantTree(map, x, groundY - 1, random)
                    : FeatureGenerator.PlantCactus(map, x, groundY - 1, random);
                if (planted) x += nearWater[x] ? random.Next(4, 9) : random.Next(9, 28);
            }
        }

        /// <summary>
        /// Covers the snow with a dense wood of snowy pines.
        /// Must be called at the same time as <see cref="PlantTrees"/>.
        /// </summary>
        /// <param name="reserved">Columns to leave alone, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        public static void PlantTundra(Map map, Random random, bool[] reserved = null)
        {
            for (int x = random.Next(5, 15); x < map.TilesWide; x++)
            {
                if (!CanPlantTree(map, x, out int groundY, TileType.Snow, reserved)) continue;
                if (FeatureGenerator.PlantTree(map, x, groundY - 1, random)) x += random.Next(6, 14);
            }
        }

        /// <summary>
        /// Leaves a few dead trees on the grass of the void, far from each other.
        /// Must be called at the same time as <see cref="PlantTrees"/>.
        /// </summary>
        /// <param name="reserved">Columns to leave alone, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        public static void PlantVoid(Map map, Random random, bool[] reserved = null)
        {
            for (int x = random.Next(5, 15); x < map.TilesWide; x++)
            {
                if (!CanPlantTree(map, x, out int groundY, TileType.VoidGrass, reserved)) continue;
                if (FeatureGenerator.PlantTree(map, x, groundY - 1, random)) x += random.Next(12, 34);
            }
        }

        /// <summary>
        /// Covers the grass of the dark forest with a dense wood of big trees. Their vines come with <see cref="Manager.VineManager.HangInWorld"/>.
        /// Must be called at the same time as <see cref="PlantTrees"/>.
        /// </summary>
        /// <param name="reserved">Columns to leave alone, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        public static void PlantDarkForest(Map map, Random random, bool[] reserved = null)
        {
            for (int x = random.Next(5, 15); x < map.TilesWide; x++)
            {
                if (!CanPlantTree(map, x, out int groundY, TileType.DarkForestGrass, reserved)) continue;
                if (FeatureGenerator.PlantTree(map, x, groundY - 1, random)) x += random.Next(6, 12);
            }
        }

        /// <summary>
        /// Turns one-tile steps of the surface into slopes. Smooth stretches alternate with others that keep
        /// their blocky steps, except sand, snow, clay and mud, which are always smooth. Higher steps always stay as cliffs.
        /// Must be called after planting the trees and before the map is saved.
        /// </summary>
        /// <param name="reserved">Columns to leave alone, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        /// <returns>The number of slopes made.</returns>
        public static int AddSlopes(Map map, Random random, bool[] reserved = null)
        {
            var surface = new int[map.TilesWide];
            for (int x = 0; x < surface.Length; x++) surface[x] = FindSurface(map, x);

            int slopes = 0;
            bool smooth = random.Next(2) == 0;
            int stretchEnd = random.Next(MinSlopeStretch, MaxSlopeStretch);
            for (int x = 1; x < surface.Length - 1; x++)
            {
                if (x >= stretchEnd)
                {
                    smooth = !smooth;
                    stretchEnd = x + random.Next(MinSlopeStretch, MaxSlopeStretch);
                }
                if (reserved?[x] == true) continue;
                if (!smooth && !IsLoose(map.GetTileAt(x, surface[x]))) continue;

                bool risesRight = surface[x - 1] == surface[x] + 1;
                bool risesLeft = surface[x + 1] == surface[x] + 1;
                if (risesRight == risesLeft) continue; // flat, a cliff, or a bump one tile wide

                int lowSide = risesRight ? x - 1 : x + 1;
                int highSide = risesRight ? x + 1 : x - 1;
                if (TryAddSlope(map, x, surface[x], lowSide, highSide, risesRight ? 0 : 1)) slopes++;
            }
            return slopes;
        }

        private const int MinSlopeStretch = 20;
        private const int MaxSlopeStretch = 60;

        /// <summary>Rows that share their smooth stretches in the caves, so that the ones above each other are not all smooth in the same columns.</summary>
        private const int SlopeBandHeight = 24;

        /// <summary>Free rows over a slope on the floor of a cave. The tallest that walk need them, or it would push them into the ceiling.</summary>
        private const int SlopeHeadroom = 3;

        /// <summary>
        /// Turns one-tile steps in the floors and ceilings of the caves into slopes, in stretches like those of <see cref="AddSlopes"/>.
        /// Must be called at the same time as it.
        /// </summary>
        /// <param name="reserved">Columns to leave alone in the layer of the surface, see <see cref="StructureGenerator.GetReservedColumns"/>.</param>
        /// <param name="buildings">Areas to leave alone, see <see cref="StructureGenerator.GetReservedAreas"/>.</param>
        /// <returns>The number of slopes made.</returns>
        public static int AddCaveSlopes(Map map, Random random, bool[] reserved = null, IReadOnlyCollection<Rectangle> buildings = null)
        {
            var surface = new int[map.TilesWide];
            for (int x = 0; x < surface.Length; x++) surface[x] = FindSurface(map, x);

            int slopes = 0;
            bool[] smooth = null;
            for (int y = 1; y < map.TilesHigh - 1; y++)
            {
                if (smooth == null || y % SlopeBandHeight == 0) smooth = CreateSmoothStretches(map.TilesWide, random);
                bool isSurfaceLayer = map.GetLayer(y) == Layer.Surface;
                for (int x = 1; x < map.TilesWide - 1; x++)
                {
                    // The ground under the open sky is for AddSlopes
                    if (y <= surface[x] || !IsFullBlock(map, x, y)) continue;
                    // The stairs of the dungeons are always smooth
                    if (!smooth[x] && !IsLoose(map.GetTileAt(x, y)) && map.GetTileAt(x, y).TileId != (int)TileType.DungeonBrick) continue;
                    if (GetCaveSlope(map, x, y) is not int rotation) continue;
                    if (isSurfaceLayer && reserved?[x] == true) continue;
                    if (buildings?.Any(area => area.Contains(x, y)) == true) continue;

                    int highSide = rotation is 0 or 3 ? x + 1 : x - 1;
                    if (TryAddSlope(map, x, y, 2 * x - highSide, highSide, rotation)) slopes++;
                }
            }
            return slopes;
        }

        /// <summary>Which columns are smooth, in stretches that alternate with others that are not.</summary>
        private static bool[] CreateSmoothStretches(int width, Random random)
        {
            var smooth = new bool[width];
            bool isSmooth = random.Next(2) == 0;
            int stretchEnd = random.Next(MinSlopeStretch, MaxSlopeStretch);
            for (int x = 0; x < width; x++)
            {
                if (x >= stretchEnd)
                {
                    isSmooth = !isSmooth;
                    stretchEnd = x + random.Next(MinSlopeStretch, MaxSlopeStretch);
                }
                smooth[x] = isSmooth;
            }
            return smooth;
        }

        /// <summary>The rotation of the slope that smooths a block at a step of one tile in a floor or a ceiling, or null if it is not at one.</summary>
        private static int? GetCaveSlope(Map map, int x, int y)
        {
            bool isFloor = IsAir(map, x, y - 1);
            if (isFloor == IsAir(map, x, y + 1)) return null; // inside the rock, or a ledge too thin

            int open = isFloor ? -1 : 1; // the way from the block to the air
            if (!IsFullBlock(map, x, y - open)) return null;

            bool openLeft = IsAir(map, x - 1, y);
            if (openLeft == IsAir(map, x + 1, y)) return null; // flat, or a bump one tile wide
            int lowSide = openLeft ? x - 1 : x + 1;
            if (map.GetTileAt(lowSide, y - open)?.IsSolid != true) return null; // higher than a step

            if (!isFloor) return openLeft ? 3 : 2;
            for (int column = x - 1; column <= x + 1; column++)
            {
                for (int up = 1; up <= SlopeHeadroom; up++)
                {
                    if (map.GetTileAt(column, y - up)?.IsSolid != false) return null;
                }
            }
            return openLeft ? 0 : 1;
        }

        private static bool IsAir(Map map, int x, int y) => map.GetTileAt(x, y)?.TileId == (int)TileType.Air;

        private static bool IsFullBlock(Map map, int x, int y) => map.GetTileAt(x, y) is { IsSolid: true, IsSlope: false };

        /// <summary>Soft ground that never keeps blocky steps.</summary>
        private static bool IsLoose(Tile tile) => (TileType?)tile?.TileId is TileType.Sand or TileType.Snow or TileType.Clay or TileType.Mud;

        /// <param name="lowSide">The column next to the block that is open.</param>
        /// <param name="highSide">The column of the block that the slope leans on.</param>
        /// <param name="rotation">See <see cref="Map.SetSlope"/>.</param>
        private static bool TryAddSlope(Map map, int x, int y, int lowSide, int highSide, int rotation)
        {
            var tile = map.GetTileAt(x, y);
            if (tile == null) return false;

            // The row it is open to: above on the ground, and below on a ceiling
            int openRow = rotation < 2 ? y - 1 : y + 1;

            // Keep full blocks under and next to trees, and where stalactites and stalagmites grow
            if (!IsAir(map, x, openRow) || !IsAir(map, lowSide, y)) return false;

            // On a ceiling right next to the bottom of a lake, it would let it out into the cave below
            if (openRow > y && map.GetTileAt(lowSide, y).Water > 0 && map.GetTileAt(x, openRow).Water == 0) return false;

            // A slope has to lean on a full block, so bumps two tiles wide don't end up as a spike
            if (!IsFullBlock(map, highSide, y)) return false;

            if (!Map.SetSlope(tile, rotation)) return false;

            // On a shore, the water reaches into the half that is now open
            tile.Water = map.GetTileAt(lowSide, y).Water;
            tile.IsLava = map.GetTileAt(lowSide, y).IsLava;

            // The wall behind would fill the open half of the slope. Inside cave entrances there is
            // also wall there, and removing a single tile of it would leave a hole.
            var wall = map.GetBackgroundTileAt(x, y);
            if (wall != null && map.GetBackgroundTileAt(x, openRow)?.TileId == (int)TileType.Air) map.SetBackgroundTile(wall, (int)TileType.Air);
            return true;
        }

        private static bool CanPlantTree(Map map, int x, out int groundY, TileType soil = TileType.DirtWithGrass, bool[] reserved = null)
        {
            groundY = FindSurface(map, x);
            if (reserved?[x] == true) return false;
            if (Math.Abs(x - map.TilesWide / 2) < SpawnClearing) return false;
            if (map.GetTileAt(x, groundY)?.TileId != (int)soil) return false;

            // not in lakes
            if (map.GetTileAt(x, groundY - 1)?.Water > 0) return false;

            // not on cliffs or inside narrow pits
            return Math.Abs(FindSurface(map, x - 3) - groundY) <= MaxTreeSlope &&
                   Math.Abs(FindSurface(map, x + 3) - groundY) <= MaxTreeSlope;
        }

        /// <summary>Row of the first solid block from the top; trees and plants are not solid.</summary>
        internal static int FindSurface(Map map, int x)
        {
            for (int y = 0; y < map.TilesHigh; y++)
            {
                var tile = map.GetTileAt(x, y);
                if (tile != null && tile.IsSolid) return y;
            }
            return map.TilesHigh;
        }

        private static bool IsSolidBlock(CollisionTile[] tiles, int globalId)
        {
            if (globalId >= 0 && globalId < tiles.Length)
            {
                var tile = tiles[globalId];
                // Simple solid check. Refine if we have specific non-solid blocks to exclude (like other decorations)
                // Assuming Air is 0. 
                // Also check if it's not another non-solid block like Water or TallGrass if they exist at this stage.
                return tile.TileId != (int)TileType.Air && 
                       tile.TileId != (int)TileType.Water && 
                       tile.TileId != (int)TileType.TallGrass &&
                       tile.TileId != (int)TileType.Stalactite && 
                       tile.TileId != (int)TileType.Stalagmite &&
                       // They are made of stone, and would be in the way of the fungal trees
                       tile.TileId != (int)TileType.Mud &&
                       tile.TileId != (int)TileType.FungalGrass &&
                       tile.TileId != (int)TileType.DarkForestGrass &&
                       // Nor do stones of another color belong in the geodes, the void and the underworld
                       !WorldGeneration.Geode.IsQuartz(tile.TileId) &&
                       (TileType)tile.TileId is not (TileType.VoidDirt or TileType.VoidStone or TileType.VoidGranite or TileType.VoidOre or TileType.VoidGrass
                           or TileType.Ash or TileType.Basalt or TileType.AshGrass
                           // Nor in the rooms of the dungeon, which were built
                           or TileType.DungeonBrick);
            }
            return false; // Out of bounds is not solid for attachment purposes usually
        }

        private static CollisionTile CreateDecorationTile(int tileTypeId, int x, int y, int globalId)
        {
            var tType = Global.ReferenceTiles[tileTypeId];
            return new CollisionTile(tType, x, y, 0, globalId);
        }
    }
}
