using System;
using Microsoft.Xna.Framework;
using TileMaster.Helper;

namespace TileMaster.Entity.MobMovement
{
    /// <summary>
    /// How the snail crawls over the diagonals of slopes and swings around outer corners. It always goes around with the ground
    /// at its right hand side, so what follows a side is found by looking around the corner of the grid where it ends.
    /// </summary>
    public partial class Snail
    {
        /// <summary>Clockwise, an eighth of a turn apart. Turning clockwise is going over an edge, the other way is climbing.</summary>
        private static readonly Point[] Directions =
        {
            new Point(1, 0), new Point(1, 1), new Point(0, 1), new Point(-1, 1),
            new Point(-1, 0), new Point(-1, -1), new Point(0, -1), new Point(1, -1)
        };

        /// <summary>The sharpest turn there is, in eighths: over the tip of a slope, or into a wedge.</summary>
        private const int SharpestTurn = 3;
        /// <summary>How far (pixels) it may be from where it should be on the surface before it counts as moved by something else.</summary>
        private const float SurfaceTolerance = 2f;

        // The diagonal it is on, from the corner of the grid (in tiles) where it begins
        private bool _isOnSlope;
        private Point _start;
        private int _direction;

        // Swinging around the corner at _start, where the side that goes in _direction ends
        private bool _isPivoting;
        /// <summary>How far it has turned around the corner, in radians.</summary>
        private float _pivotAngle;

        private static float Reach => Global.TileSize / 2f;

        private static bool IsDiagonal(int direction) => direction % 2 != 0;

        private static int Turn(int direction, int eighths) => (direction + eighths + 8) % 8;

        private static Vector2 AsVector(int direction) => Vector2.Normalize(Directions[direction].ToVector2());

        private static Point ToPoint(Vector2 direction) => new Point((int)MathF.Round(direction.X), (int)MathF.Round(direction.Y));

        private static Vector2 GetCenter(Mob mob)
        {
            Rectangle bounds = mob.GetRectangle();
            return mob.GetPosition() + new Vector2(bounds.Width / 2f, bounds.Height / 2f);
        }

        private static void SetCenter(Mob mob, Vector2 center)
        {
            Rectangle bounds = mob.GetRectangle();
            mob.SetPosition(center - new Vector2(bounds.Width / 2f, bounds.Height / 2f));
        }

        /// <summary>
        /// How far (pixels) before an inner corner it goes on to the next side, and also how far from the corner it is there.
        /// Its center is as far from both sides then, so it doesn't jump. Around outer corners it pivots instead.
        /// </summary>
        /// <param name="eighths">How much it turns clockwise: 0 or less.</param>
        private static float GetTurnDistance(int eighths) => Reach * MathF.Tan(-eighths * MathF.PI / 8f);

        private void HandleSlopeMovement(float dt, Mob mob, Map.Map map)
        {
            Vector2 along = AsVector(_direction);
            Vector2 start = _start.ToVector2() * Global.TileSize;
            Vector2 center = GetCenter(mob);
            float distance = Vector2.Dot(center - start, along);
            bool wasMoved = Math.Abs(Vector2.Dot(center - start, -_gravityDir) - Reach) > SurfaceTolerance;

            if (IsThrown(dt, mob, along) || wasMoved || !IsSurface(map, _start, _direction))
            {
                if (!wasMoved) MoveOutOfGround(mob, map, start + along * distance);
                Fall(dt, mob, map);
                return;
            }

            float speed = Vector2.Dot(mob.velocity, along);
            mob.velocity = along * speed;
            // Knocked back, it holds on where the diagonal begins
            distance = Math.Max(distance + speed * dt, 0f);
            SetCenter(mob, start + along * distance - _gravityDir * Reach);
            UpdateRotation();

            Point end = _start + Directions[_direction];
            float ahead = Global.TileSize * MathF.Sqrt(2f) - distance;
            if (TryFindTurn(map, end, _direction, out int turn)) TryTurn(mob, end, _direction, turn, ahead);
            else if (ahead <= 0f) Fall(dt, mob, map);
        }

        /// <summary>Swings around an outer corner, with its foot on it.</summary>
        private void HandlePivot(float dt, Mob mob, Map.Map map)
        {
            Vector2 corner = _start.ToVector2() * Global.TileSize;
            bool wasMoved = Vector2.Distance(GetCenter(mob), corner - _gravityDir * Reach) > SurfaceTolerance;
            // Any of the blocks around it may be gone, or new
            bool isCorner = TryFindTurn(map, _start, _direction, out int turn) && turn > 0;

            if (IsThrown(dt, mob, GetForward()) || wasMoved || !isCorner)
            {
                if (!wasMoved) MoveOutOfGround(mob, map, corner);
                Fall(dt, mob, map);
                return;
            }

            float speed = Vector2.Dot(mob.velocity, GetForward());
            // Knocked back, it holds on where it began to turn
            _pivotAngle = Math.Max(_pivotAngle + speed * dt / Reach, 0f);
            if (_pivotAngle >= turn * MathF.PI / 4f)
            {
                StartSide(mob, _start, Turn(_direction, turn), 0f, speed);
                return;
            }

            _gravityDir = Vector2.Transform(AsVector(Turn(_direction, 2)), Matrix.CreateRotationZ(_pivotAngle));
            mob.velocity = GetForward() * speed;
            SetCenter(mob, corner - _gravityDir * Reach);
            UpdateRotation();
        }

        /// <summary>Along the surface, the way it crawls.</summary>
        private Vector2 GetForward() => new Vector2(_gravityDir.Y, -_gravityDir.X);

        /// <summary>Speeds up along the surface, and tells whether something knocked it off.</summary>
        private bool IsThrown(float dt, Mob mob, Vector2 along)
        {
            mob.velocity = Vector2.Lerp(mob.velocity, along * mob.MoveSpeed * 0.5f, Math.Min(1f, 10f * dt));
            return -Vector2.Dot(mob.velocity, _gravityDir) > MinThrowSpeed;
        }

        /// <summary>
        /// Its hitbox doesn't turn, so unless it is on a flat side a corner of it is in the ground. It must not fall from there.
        /// </summary>
        /// <param name="foot">Where it touches the ground.</param>
        private void MoveOutOfGround(Mob mob, Map.Map map, Vector2 foot)
        {
            // A bit more, because the hitbox is in whole pixels
            float distance = Reach / Math.Max(Math.Abs(_gravityDir.X), Math.Abs(_gravityDir.Y)) + 0.1f;
            SetCenter(mob, foot - _gravityDir * distance);

            // There may be no room in a narrow gap. Where it began to turn there was
            if (_isPivoting && !IsDiagonal(_direction) && mob.IsRectCollidingWithMap(mob.GetRectangle(), map, out _, out _))
                SetCenter(mob, foot - AsVector(Turn(_direction, 2)) * Reach);
        }

        private void Fall(float dt, Mob mob, Map.Map map)
        {
            _isOnSlope = false;
            _isPivoting = false;
            _isFalling = true;
            HandleAirMovement(dt, mob, map, mob.GetRectangle());
        }

        /// <summary>Leaves the flat side it is on for a diagonal or around an outer corner, if it is there already.</summary>
        private bool TryLeaveFlatSide(Mob mob, Map.Map map)
        {
            if (_isFalling || -Vector2.Dot(mob.velocity, _gravityDir) > MinThrowSpeed) return false;

            Point ground = ToPoint(_gravityDir);
            int direction = Array.IndexOf(Directions, new Point(ground.Y, -ground.X));
            Vector2 along = AsVector(direction);
            Vector2 foot = (GetCenter(mob) + _gravityDir * Reach) / Global.TileSize;
            var corner = new Point((int)MathF.Round(foot.X), (int)MathF.Round(foot.Y));
            if (Math.Abs(Vector2.Dot(foot - corner.ToVector2(), _gravityDir)) * Global.TileSize > SurfaceTolerance) return false;

            // The nearest corner may be behind it already
            for (int i = 0; i < 3; i++, corner += Directions[direction])
            {
                if (!IsSurface(map, corner - Directions[direction], direction)) continue;
                if (!TryFindTurn(map, corner, direction, out int turn)) return false;
                if (turn == 0) continue;

                // Flat walls are climbed when its hitbox touches them, see MoveAndHold
                if (turn < 0 && !IsDiagonal(Turn(direction, turn))) return false;
                return TryTurn(mob, corner, direction, turn, Vector2.Dot(corner.ToVector2() - foot, along) * Global.TileSize);
            }
            return false;
        }

        /// <summary>Turns at a corner if it got there.</summary>
        /// <param name="direction">Where it is going.</param>
        /// <param name="eighths">How much to turn clockwise.</param>
        /// <param name="ahead">How far (pixels) the corner is.</param>
        private bool TryTurn(Mob mob, Point corner, int direction, int eighths, float ahead)
        {
            float speed = Vector2.Dot(mob.velocity, AsVector(direction));
            if (eighths <= 0)
            {
                float turnDistance = GetTurnDistance(eighths);
                if (ahead > turnDistance) return false;
                StartSide(mob, corner, Turn(direction, eighths), turnDistance, speed);
                return true;
            }

            if (ahead > 0f) return false;
            _isOnSlope = false;
            _isPivoting = true;
            _start = corner;
            _direction = direction;
            // It may have landed with its foot over the edge
            _pivotAngle = Math.Min(MathF.Atan2(-ahead, Reach), eighths * MathF.PI / 4f);
            _gravityDir = Vector2.Transform(AsVector(Turn(direction, 2)), Matrix.CreateRotationZ(_pivotAngle));
            _lastMoveDir = 1;
            mob.velocity = GetForward() * speed;
            SetCenter(mob, corner.ToVector2() * Global.TileSize - _gravityDir * Reach);
            UpdateRotation();
            return true;
        }

        /// <summary>Puts it on the side that begins at a corner.</summary>
        private void StartSide(Mob mob, Point corner, int direction, float distance, float speed)
        {
            _isPivoting = false;
            _isOnSlope = IsDiagonal(direction);
            _start = corner;
            _direction = direction;
            _gravityDir = AsVector(Turn(direction, 2));
            _lastMoveDir = 1;
            mob.velocity = AsVector(direction) * speed;
            SetCenter(mob, corner.ToVector2() * Global.TileSize + AsVector(direction) * distance - _gravityDir * Reach);
            UpdateRotation();
        }

        /// <summary>Finds where the surface goes on after a corner of the grid.</summary>
        /// <param name="direction">Of the surface that ends there.</param>
        /// <param name="eighths">How much it turns clockwise.</param>
        private static bool TryFindTurn(Map.Map map, Point corner, int direction, out int eighths)
        {
            // From the side of the air, so that the first one is the one it can touch
            for (eighths = -SharpestTurn; eighths <= SharpestTurn; eighths++)
            {
                if (IsSurface(map, corner, Turn(direction, eighths))) return true;
            }
            return false;
        }

        /// <summary>Whether there is a surface from a corner of the grid to the next one, with the ground at the right hand side.</summary>
        private static bool IsSurface(Map.Map map, Point corner, int direction)
        {
            Point step = Directions[direction];
            Point ground = Directions[Turn(direction, 2)];
            if (IsDiagonal(direction))
            {
                var slope = map.GetTileAt(corner.X + Math.Min(step.X, 0), corner.Y + Math.Min(step.Y, 0));
                return slope != null && slope.IsOccupied && slope.IsSlope && SlopeCollisionHelper.GetFilledCorner(slope.SlopeRotation) == ground;
            }

            // The tiles at both sides
            var below = map.GetTileAt(corner.X + Math.Min(step.X + ground.X, 0), corner.Y + Math.Min(step.Y + ground.Y, 0));
            var above = map.GetTileAt(corner.X + Math.Min(step.X - ground.X, 0), corner.Y + Math.Min(step.Y - ground.Y, 0));
            return IsSideSolid(below, new Point(-ground.X, -ground.Y)) && !IsSideSolid(above, ground);
        }

        private static bool IsSideSolid(Tiles.CollisionTile tile, Point side)
        {
            if (tile == null || !tile.IsOccupied) return false;
            if (!tile.IsSlope) return true;
            Point filled = SlopeCollisionHelper.GetFilledCorner(tile.SlopeRotation);
            return side.X != 0 ? side.X == filled.X : side.Y == filled.Y;
        }

        /// <summary>
        /// For moves along one axis: which tiles don't stop it because it reaches the open side of a slope, or because a slope
        /// covers them. Maps without slopes have none.
        /// </summary>
        private static Func<int, int, bool> IgnoreSlopes(Map.Map map, Rectangle bounds, Vector2 move)
        {
            Point direction = ToPoint(move);
            var back = new Point(-direction.X, -direction.Y);
            return (x, y) =>
            {
                var cover = map.GetTileAt(x + back.X, y + back.Y);
                if (cover != null && cover.IsSlope && IsSideSolid(cover, direction)) return true;

                var tile = map.GetTileAt(x, y);
                if (!tile.IsSlope) return false;
                if (!IsSideSolid(tile, back)) return true;

                // After leaving a diagonal its hitbox is still over the slope
                float overlap = direction.X > 0 ? bounds.Right - x * Global.TileSize
                    : direction.X < 0 ? (x + 1) * Global.TileSize - bounds.Left
                    : direction.Y > 0 ? bounds.Bottom - y * Global.TileSize
                    : (y + 1) * Global.TileSize - bounds.Top;
                return overlap > SurfaceTolerance;
            };
        }

        /// <summary>Holds on to the diagonal of a slope that it falls on. When it is knocked back against one, it only stops.</summary>
        /// <param name="area">Where the step takes it.</param>
        private bool IsStoppedByDiagonal(Mob mob, Map.Map map, Rectangle area, Vector2 step)
        {
            float forward = Vector2.Dot(step, new Vector2(_gravityDir.Y, -_gravityDir.X));
            // It crawls over what is ahead, see TryLeaveFlatSide
            if (!_isFalling && forward > 0f) return false;

            for (int y = area.Top / Global.TileSize; y <= (area.Bottom - 1) / Global.TileSize; y++)
            {
                for (int x = area.Left / Global.TileSize; x <= (area.Right - 1) / Global.TileSize; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || !tile.IsOccupied || !tile.IsSlope) continue;
                    if (!SlopeCollisionHelper.IsRectangleInsideSlope(area, x, y, tile.SlopeRotation)) continue;

                    Point filled = SlopeCollisionHelper.GetFilledCorner(tile.SlopeRotation);
                    if (Vector2.Dot(mob.velocity, filled.ToVector2()) <= 0f) continue;

                    mob.velocity = Vector2.Zero;
                    if (!_isFalling && forward < 0f) return true;

                    _isOnSlope = true;
                    _isPivoting = false;
                    _isFalling = false;
                    _lastMoveDir = 1;
                    _direction = Turn(Array.IndexOf(Directions, filled), -2);
                    _gravityDir = AsVector(Turn(_direction, 2));
                    Point toEnd = Directions[_direction];
                    _start = new Point(x + (toEnd.X < 0 ? 1 : 0), y + (toEnd.Y < 0 ? 1 : 0));

                    Vector2 start = _start.ToVector2() * Global.TileSize;
                    Vector2 along = AsVector(_direction);
                    float distance = MathHelper.Clamp(Vector2.Dot(GetCenter(mob) - start, along), 0f, Global.TileSize * MathF.Sqrt(2f));
                    SetCenter(mob, start + along * distance - _gravityDir * Reach);
                    UpdateRotation();
                    return true;
                }
            }
            return false;
        }
    }
}
