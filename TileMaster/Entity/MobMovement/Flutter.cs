using System;
using Microsoft.Xna.Framework;

namespace TileMaster.Entity.MobMovement
{
    /// <summary>
    /// Flies around without a target and close to the ground, where a bug net reaches, like a butterfly. It takes off from the ground,
    /// so unlike those with <see cref="Fly"/> it appears there.
    /// </summary>
    public class Flutter : Fly
    {
        /// <summary>How high (tiles) it flies above the ground or the water. Where there is none so close, it goes back to where there was.</summary>
        public const int MaxHeight = 4;

        /// <summary>Seconds it goes in one direction.</summary>
        private const float MinTurnTime = 0.4f;
        private const float MaxTurnTime = 1.6f;

        private Vector2 _heading = -Vector2.UnitY;
        private float _turnTimeLeft = MinTurnTime;
        // The last place it was at with ground below, or null if it never was
        private Vector2? _home;

        protected override Vector2 GetHeading(Mob mob, Map.Map map, float dt)
        {
            Vector2 center = mob.GetRectangle().Center.ToVector2();
            if (!IsNearGround(center, map))
            {
                Vector2 way = _home is Vector2 home ? home - center : Vector2.UnitY;
                // Right there, but the ground is gone
                if (way.Length() < Global.TileSize / 2f) way = Vector2.UnitY;
                return Vector2.Normalize(way);
            }

            _home = center;
            _turnTimeLeft -= dt;
            if (_turnTimeLeft <= 0)
            {
                _turnTimeLeft = MathHelper.Lerp(MinTurnTime, MaxTurnTime, Random.Shared.NextSingle());
                // More to the sides than up and down
                float angle = Random.Shared.NextSingle() * MathHelper.TwoPi;
                _heading = Vector2.Normalize(new Vector2(MathF.Cos(angle), MathF.Sin(angle) * 0.6f));
            }
            return _heading;
        }

        private static bool IsNearGround(Vector2 center, Map.Map map)
        {
            int x = (int)center.X / Global.TileSize;
            int y = (int)center.Y / Global.TileSize;
            for (int row = y; row <= y + MaxHeight; row++)
            {
                // Not loaded: it stays where it is until it is
                var tile = map.GetTileAt(x, row);
                if (tile == null || tile.IsOccupied || tile.Water > 0) return true;
            }
            return false;
        }
    }
}
