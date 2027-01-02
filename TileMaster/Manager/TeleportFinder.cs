using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Manager
{
    /// <summary>
    /// Finds a random place of the world where the player can stand, for potions with <see cref="Model.TeleportDestination.Random"/>.
    /// It can be anywhere with flat ground, out of water, lava and what hurts, also where the map is not loaded. Only the
    /// dungeons are left out: they are sealed, and who has no iron pickaxe could neither get in nor out.
    /// </summary>
    public static class TeleportFinder
    {
        /// <summary>How many chunks are looked at. Many have no place, like those in the sky or in the rock.</summary>
        private const int ChunkAttempts = 60;

        /// <summary>The free tiles that the player needs, with flat ground under all of them.</summary>
        private const int Width = 2;
        private const int Height = 3;

        /// <param name="size">The size of the hitbox of the player, in world pixels.</param>
        /// <param name="position">Where its top left corner goes, in world pixels.</param>
        /// <returns>False if none was found.</returns>
        public static bool TryFind(Map.Map map, Point size, Random random, out Vector2 position)
        {
            for (int attempt = 0; attempt < ChunkAttempts; attempt++)
            {
                var chunk = map.mapManager.PeekChunk(random.Next(map.TotalChunks));
                if (chunk == null) continue;

                var places = FindPlaces(chunk);
                if (places.Count == 0) continue;

                // The row of the ground, and the left one of the columns
                var ground = places[random.Next(places.Count)];
                position = new Vector2((ground.X + Width / 2f) * Global.TileSize - size.X / 2f, ground.Y * Global.TileSize - size.Y);
                return true;
            }
            position = Vector2.Zero;
            return false;
        }

        /// <summary>The tiles of the ground under the left side of each place. All of a place is in the chunk, because those around it may not be loaded.</summary>
        private static List<Point> FindPlaces(Chunk chunk)
        {
            var places = new List<Point>();
            for (int y = Height; y < Global.ChunkSize; y++)
            {
                for (int x = 0; x <= Global.ChunkSize - Width; x++)
                {
                    if (!CanStandAt(chunk, x, y)) continue;
                    var ground = chunk.Tiles[y * Global.ChunkSize + x];
                    places.Add(new Point(ground.X, ground.Y));
                }
            }
            return places;
        }

        private static bool CanStandAt(Chunk chunk, int left, int groundRow)
        {
            for (int x = left; x < left + Width; x++)
            {
                var ground = chunk.Tiles[groundRow * Global.ChunkSize + x];
                if (ground is not { IsOccupied: true, IsSolid: true, IsSlope: false } || Hurts(ground)) return false;

                for (int y = groundRow - Height; y < groundRow; y++)
                {
                    int local = y * Global.ChunkSize + x;
                    if (!IsFree(chunk.Tiles[local]) || chunk.BackgroundTiles[local]?.TileId == (int)TileType.DungeonBrick) return false;
                }
            }
            return true;
        }

        // Appearing on a pressure plate would set off its trap
        private static bool IsFree(CollisionTile tile) =>
            tile is { IsOccupied: false, Water: 0 } && tile.TileId != (int)TileType.PressurePlate && !Hurts(tile);

        private static bool Hurts(Tile tile) => Global.ReferenceTiles[tile.TileId].ContactDamage > 0;
    }
}
