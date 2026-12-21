using System;
using System.Collections.Generic;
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
        /// <param name="mapDictionary">The dictionary containing all map tiles.</param>
        public static void DecorateCaves(Dictionary<int, CollisionTile> mapDictionary)
        {
            // Decoration parameters
            float decorationChance = 0.1f; // 10% chance to place a decoration on a valid spot
            
            // We iterate through a snapshot of keys or standard loop if we are sure we won't modify the collection structure (we won't remove keys, only update values)
            // Since we might need to access neighbors, working with the dictionary is fine.

            // Get map dimensions from Global to avoid iterating everything to find bounds is risky if map is irregular, 
            // but MapManager guarantees a rectangular map of Global.MapWidth x Global.MapHeight
            
            int mapWidth = Global.MapWidth;
            int mapHeight = Global.MapHeight;

            for (int globalId = 0; globalId < mapWidth * mapHeight; globalId++)
            {
                if (!mapDictionary.TryGetValue(globalId, out var currentTile))
                    continue;

                // We only decorate Air tiles (putting things INTO the air, attached to blocks)
                if (currentTile.TileId != (int)TileType.Air)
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

                bool hasCeiling = IsSolidBlock(mapDictionary, upId);
                bool hasFloor = IsSolidBlock(mapDictionary, downId);

                if (hasCeiling && hasFloor)
                {
                    // If we have both ceiling and floor (1 block high gap), pick one randomly
                    if (_random.NextDouble() > 0.5)
                    {
                         var newTile = CreateDecorationTile((int)TileType.Stalactite, currentTile.X, currentTile.Y, globalId);
                         mapDictionary[globalId] = newTile;
                    }
                    else
                    {
                         var newTile = CreateDecorationTile((int)TileType.Stalagmite, currentTile.X, currentTile.Y, globalId);
                         mapDictionary[globalId] = newTile;
                    }
                }
                else if (hasCeiling)
                {
                    // Potential Stalactite (hanging from roof)
                    var newTile = CreateDecorationTile((int)TileType.Stalactite, currentTile.X, currentTile.Y, globalId);
                    mapDictionary[globalId] = newTile;
                }
                else if (hasFloor)
                {
                    // Potential Stalagmite (standing on floor)
                    var newTile = CreateDecorationTile((int)TileType.Stalagmite, currentTile.X, currentTile.Y, globalId);
                    mapDictionary[globalId] = newTile;
                }
            }
        }

        /// <summary>Tiles kept free of trees on each side of the middle of the map, where new players appear.</summary>
        private const int SpawnClearing = 20;

        /// <summary>The ground next to a trunk may not be higher or lower than this many tiles.</summary>
        private const int MaxTreeSlope = 3;

        /// <summary>
        /// Plants trees on the grass of the surface, alternating woods with open stretches that have few trees.
        /// Must be called when the map has all its chunks and before it is saved.
        /// </summary>
        /// <returns>The number of trees planted.</returns>
        public static int PlantTrees(Map map, Random random)
        {
            int planted = 0;
            bool woods = random.Next(2) == 0;
            int stretchEnd = random.Next(40, 120);
            int x = random.Next(5, 15);
            while (x < Global.MapWidth)
            {
                if (x >= stretchEnd)
                {
                    woods = !woods;
                    stretchEnd = x + (woods ? random.Next(60, 160) : random.Next(40, 100));
                }

                if (CanPlantTree(map, x, out int groundY) && FeatureGenerator.PlantTree(map, x, groundY - 1, random))
                {
                    planted++;
                    x += woods ? random.Next(9, 18) : random.Next(25, 50);
                }
                else
                {
                    x++;
                }
            }
            return planted;
        }

        private static bool CanPlantTree(Map map, int x, out int groundY)
        {
            groundY = FindSurface(map, x);
            if (Math.Abs(x - Global.MapWidth / 2) < SpawnClearing) return false;
            if (map.GetTileAt(x, groundY)?.TileId != (int)TileType.DirtWithGrass) return false;

            // not on cliffs or inside narrow pits
            return Math.Abs(FindSurface(map, x - 3) - groundY) <= MaxTreeSlope &&
                   Math.Abs(FindSurface(map, x + 3) - groundY) <= MaxTreeSlope;
        }

        /// <summary>Row of the first solid block from the top; trees and plants are not solid.</summary>
        private static int FindSurface(Map map, int x)
        {
            for (int y = 0; y < Global.MapHeight; y++)
            {
                var tile = map.GetTileAt(x, y);
                if (tile != null && tile.IsSolid) return y;
            }
            return Global.MapHeight;
        }

        private static bool IsSolidBlock(Dictionary<int, CollisionTile> map, int globalId)
        {
            if (map.TryGetValue(globalId, out var tile))
            {
                // Simple solid check. Refine if we have specific non-solid blocks to exclude (like other decorations)
                // Assuming Air is 0. 
                // Also check if it's not another non-solid block like Water or TallGrass if they exist at this stage.
                return tile.TileId != (int)TileType.Air && 
                       tile.TileId != (int)TileType.Water && 
                       tile.TileId != (int)TileType.TallGrass &&
                       tile.TileId != (int)TileType.Stalactite && 
                       tile.TileId != (int)TileType.Stalagmite;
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
