using System;
using Microsoft.Xna.Framework;

namespace TileMaster.Entity.MobMovement
{
    /// <summary>
    /// Like <see cref="Fly"/>, but it never comes down: it stays high above the ground and its target, whether it sees it or not,
    /// and sweeps over it from one side to the other. It climbs before it gets to a hill.
    /// </summary>
    public class Broom : Fly
    {
        /// <summary>The least it flies (tiles) above the ground. Only something in its way, like a ceiling, keeps it lower.</summary>
        public const int MinAltitude = 10;
        /// <summary>How high (tiles) above the ground and its target it wants to be, so that its turns don't take it below <see cref="MinAltitude"/>.</summary>
        public const int Altitude = 12;
        /// <summary>How far (tiles) in front of it it looks for higher ground.</summary>
        private const int LookAhead = 10;
        /// <summary>The highest hill (tiles), from its own height up, that it notices.</summary>
        private const int MaxHill = 40;
        /// <summary>How close (tiles) it has to get to the end of a sweep before it turns around.</summary>
        private const float TurnTiles = 1.5f;
        /// <summary>Seconds after which it turns around anyway, because something may be in the way.</summary>
        private const float MaxSweepTime = 4f;

        /// <summary>How much it goes up or down for each part that goes to the side: the most in each direction, and when it is too low.</summary>
        private const float MaxClimb = 1.5f;
        private const float MaxDescent = 0.5f;
        private const float EscapeClimb = 4f;

        private int _side = Random.Shared.Next(2) * 2 - 1;
        private float _sweepTime;

        protected override Vector2 GetHeading(Mob mob, Map.Map map, float dt)
        {
            if (mob.Target == null) return base.GetHeading(mob, map, dt);

            Rectangle bounds = mob.GetRectangle();
            int direction = GetDirection(mob, bounds, dt);
            int? ground = FindGround(bounds, map, direction);
            if (ground - bounds.Bottom < MinAltitude * Global.TileSize) return Vector2.Normalize(new Vector2(direction, -EscapeClimb));

            // Those that leave stay as high as they are
            int lowest = mob.IsRetreating ? bounds.Bottom : mob.Target.GetRectangle().Bottom - Altitude * Global.TileSize;
            if (ground - Altitude * Global.TileSize is int overGround) lowest = Math.Min(lowest, overGround);
            float climb = MathHelper.Clamp((lowest - bounds.Bottom) / (3f * Global.TileSize), -MaxClimb, MaxDescent);
            return Vector2.Normalize(new Vector2(direction, climb));
        }

        /// <summary>The side it flies to: -1 for left, 1 for right. Never 0, so it doesn't hang still over its target.</summary>
        private int GetDirection(Mob mob, Rectangle bounds, float dt)
        {
            float target = mob.Target.GetPosition().X + mob.Target.GetRectangle().Width / 2f;
            if (mob.IsRetreating) return target < bounds.Center.X ? -1 : 1;

            _sweepTime += dt;
            float GetWay() => target + _side * mob.Throw.KeepDistance * Global.TileSize - bounds.Center.X;
            if (_sweepTime >= MaxSweepTime || Math.Abs(GetWay()) < TurnTiles * Global.TileSize)
            {
                _side = -_side;
                _sweepTime = 0f;
            }
            return GetWay() < 0 ? -1 : 1;
        }

        /// <summary>Whether a place has no ground less than <see cref="MinAltitude"/> below it.</summary>
        public static bool IsHighEnough(Rectangle bounds, Map.Map map) =>
            !(FindGround(bounds, map, 0) - bounds.Bottom < MinAltitude * Global.TileSize);

        /// <summary>The top (pixels) of the highest ground below it and, towards a side, in front of it. Null if there is none near. Water and lava count too.</summary>
        private static int? FindGround(Rectangle bounds, Map.Map map, int direction)
        {
            int left = bounds.Left / Global.TileSize - (direction < 0 ? LookAhead : 1);
            int right = (bounds.Right - 1) / Global.TileSize + (direction > 0 ? LookAhead : 1);
            int row = (bounds.Bottom - 1) / Global.TileSize;
            int? highest = null;
            for (int x = left; x <= right; x++)
            {
                int y = row;
                if (IsGround(map, x, y))
                {
                    while (y > row - MaxHill && IsGround(map, x, y - 1)) y--;
                }
                else
                {
                    while (y <= row + Altitude && !IsGround(map, x, y)) y++;
                    if (y > row + Altitude) continue;
                }
                highest = Math.Min(highest ?? y, y);
            }
            return highest * Global.TileSize;
        }

        private static bool IsGround(Map.Map map, int x, int y) => map.GetTileAt(x, y) is { } tile && (tile.IsOccupied || tile.Water > 0);
    }
}
