using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using TileMaster.Entity.Enums;

namespace TileMaster.Map
{
    /// <summary>
    /// How far the force of an explosion gets. It goes out in straight lines, and everything on its way takes some of it:
    /// blocks as much as their hardness for each tile. So a crater is smaller in rock than in dirt, lopsided where both
    /// meet, and what is behind a hard wall is protected.
    /// </summary>
    public static class Blast
    {
        /// <summary>
        /// What a tile of air takes, and the least that any other takes. It limits how far explosions get in the open.
        /// </summary>
        public const float AirResistance = 20f;

        /// <summary>How many times the way is looked at in each tile.</summary>
        private const int SamplesPerTile = 8;

        /// <summary>What is left of the force of an explosion at another place. 0 if it doesn't get there, or if the map is not loaded on the way.</summary>
        /// <param name="center">Where it explodes, in world pixels.</param>
        /// <param name="target">In world pixels.</param>
        /// <param name="power">See <see cref="Model.Explosive.Power"/>.</param>
        public static float GetForce(Map map, Vector2 center, Vector2 target, float power)
        {
            Vector2 way = (target - center) / Global.TileSize;
            float distance = way.Length();
            if (distance * AirResistance >= power) return 0f;

            int samples = Math.Max(1, (int)MathF.Ceiling(distance * SamplesPerTile));
            float force = power;
            for (int i = 0; i < samples && force > 0f; i++)
            {
                Vector2 place = center / Global.TileSize + way * ((i + 0.5f) / samples);
                force -= GetResistance(map, (int)MathF.Floor(place.X), (int)MathF.Floor(place.Y)) * distance / samples;
            }
            return Math.Max(0f, force);
        }

        /// <summary>The tiles whose middle the force gets to, also those of air, from the closest to the furthest.</summary>
        public static List<Point> FindReached(Map map, Vector2 center, float power)
        {
            int radius = (int)MathF.Ceiling(power / AirResistance);
            int centerX = (int)MathF.Floor(center.X / Global.TileSize);
            int centerY = (int)MathF.Floor(center.Y / Global.TileSize);

            var reached = new List<(Point Tile, float Distance)>();
            for (int y = centerY - radius; y <= centerY + radius; y++)
            {
                for (int x = centerX - radius; x <= centerX + radius; x++)
                {
                    var middle = new Vector2(x + 0.5f, y + 0.5f) * Global.TileSize;
                    if (GetForce(map, center, middle, power) > 0f) reached.Add((new Point(x, y), Vector2.DistanceSquared(center, middle)));
                }
            }
            reached.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            return reached.ConvertAll(r => r.Tile);
        }

        /// <summary>What a tile takes from the force that crosses it from side to side.</summary>
        private static float GetResistance(Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            if (tile == null) return float.PositiveInfinity;

            var master = map.GetMasterTile(tile) ?? tile;
            if (master.PlacedItem == null && master.TileId == (int)TileType.Air) return AirResistance;
            return Math.Max(AirResistance, Map.GetHardness(master));
        }
    }
}
