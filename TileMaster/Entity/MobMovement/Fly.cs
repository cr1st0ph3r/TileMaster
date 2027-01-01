using System;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Entity.MobMovement
{
    /// <summary>
    /// Flies to the target, through platforms but not blocks, and never stops in mid-air. Its speed only changes little by little, so
    /// it flies past the target, slows down and swoops around to come back. It can start hanging from a ceiling, see <see cref="Roost"/>.
    /// </summary>
    public class Fly : Movement
    {
        /// <summary>How close (pixels) the target has to come to wake a mob that roosts: 10 tiles.</summary>
        public static float WakeDistance => 10 * Global.TileSize;

        /// <summary>The most its speed changes, in pixels per second each second, as a part of <see cref="Entity.MoveSpeed"/>. The lower, the wider its turns.</summary>
        public const float DefaultAcceleration = 1.8f;
        private readonly float _acceleration;
        /// <summary>It is never slower than this part of <see cref="Entity.MoveSpeed"/>, not even while it turns around.</summary>
        public const float MinSpeedFactor = 0.35f;
        /// <summary>The part of its speed that is left after flying into a block.</summary>
        private const float BounceFactor = 0.6f;

        /// <summary>Seconds it looks for another way after a block between it and its target stopped it.</summary>
        private const float MinDetourTime = 0.4f;
        private const float MaxDetourTime = 1f;
        /// <summary>When it is stopped again this soon (seconds) after a detour, the next one is longer: the way around is further.</summary>
        private const float RetryTime = 2f;
        private const float RetryFactor = 1.6f;
        private const float MaxRetryTime = 4f;
        /// <summary>How much it leans towards the block while it follows it, to get around its end.</summary>
        private const float DetourLean = 0.35f;

        /// <summary>It flutters up and down around the straight way: how much of its speed goes into it, and how fast (radians per second).</summary>
        private const float FlutterStrength = 0.4f;
        private const float FlutterSpeed = 5f;

        // Anywhere in the flutter, so that mobs that fly together don't move as one
        private float _flutter = Random.Shared.NextSingle() * MathHelper.TwoPi;
        private int _wanderDirection = Random.Shared.Next(2) * 2 - 1;
        private Vector2 _detour;
        private float _detourLength;
        // Seconds left of the detour. Below 0, those since it ended
        private float _detourTimer = -RetryTime;

        /// <param name="acceleration">See <see cref="DefaultAcceleration"/>.</param>
        public Fly(float acceleration = DefaultAcceleration)
        {
            _acceleration = acceleration;
            CanJump = false;
        }

        /// <summary>Whether it hangs still from a ceiling or a branch. Once it flies it never goes back to it.</summary>
        public bool IsRoosting { get; private set; }

        /// <summary>Hangs it from the block or branch above, until its target comes near, something hurts it or what it hangs from is gone.</summary>
        public void Roost() => IsRoosting = true;

        /// <summary>Makes it fly, if it was hanging.</summary>
        public void Wake() => IsRoosting = false;

        /// <summary>The tile a mob that roosts hangs from. Null while the chunk is not loaded.</summary>
        public static Tile GetPerch(Mob mob, Map.Map map)
        {
            Rectangle bounds = mob.GetRectangle();
            // Under a branch it is a bit higher, within the tile of the branch
            return map.GetTileAt(bounds.Center.X / Global.TileSize, (bounds.Top + TreeAutotile.BranchMargin) / Global.TileSize - 1);
        }

        public override void Move(GameTime gameTime, Mob mob, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            mob.IsOnSolidBlock = false;

            if (IsRoosting)
            {
                if (!ShouldWake(mob, map))
                {
                    mob.velocity = Vector2.Zero;
                    mob.UpdateGridPosition(map);
                    return;
                }
                IsRoosting = false;
                // Lets go of the ceiling, besides the push of what woke it
                mob.velocity.Y += mob.MoveSpeed * MinSpeedFactor;
            }

            _flutter = (_flutter + FlutterSpeed * dt) % MathHelper.TwoPi;
            _detourTimer -= dt;

            bool isInLiquid = IsTouchingLiquid(mob.GetRectangle(), map);
            Steer(mob, isInLiquid ? -Vector2.UnitY : GetHeading(mob, map, dt), dt);
            MoveHorizontally(mob, map, dt, isInLiquid);
            MoveVertically(mob, map, dt, isInLiquid);
            mob.UpdateGridPosition(map);
        }

        private static bool ShouldWake(Mob mob, Map.Map map)
        {
            if (mob.Health < mob.MaxHealth) return true;

            Rectangle bounds = mob.GetRectangle();
            if (GetPerch(mob, map) is Tile perch && !perch.IsOccupied && !TreeSpecies.IsTrunk(perch.TileId)) return true;

            return mob.Target != null
                && Vector2.Distance(mob.Target.GetRectangle().Center.ToVector2(), bounds.Center.ToVector2()) <= WakeDistance;
        }

        /// <summary>The direction it wants to fly in, of length 1.</summary>
        protected virtual Vector2 GetHeading(Mob mob, Map.Map map, float dt)
        {
            if (_detourTimer > 0) return _detour;

            float flutter = MathF.Sin(_flutter) * FlutterStrength;
            if (mob.Target == null) return Vector2.Normalize(new Vector2(_wanderDirection, flutter));

            Vector2 way = GetWayToTarget(mob);
            if (way.Length() >= 1f) return Vector2.Normalize(Vector2.Normalize(way) + new Vector2(0f, flutter));
            // Right on the target it goes on as it was
            return mob.velocity == Vector2.Zero ? new Vector2(_wanderDirection, 0f) : Vector2.Normalize(mob.velocity);
        }

        // The hitbox of a target far away, like that of a mob that retreats, may have no size
        private static Vector2 GetWayToTarget(Mob mob)
        {
            Vector2 size = mob.Target.GetRectangle().Size.ToVector2();
            return mob.Target.GetPosition() + size / 2f - mob.GetRectangle().Center.ToVector2();
        }

        /// <summary>Changes the speed towards the one it wants, by no more than its acceleration allows, and without ever stopping.</summary>
        private void Steer(Mob mob, Vector2 heading, float dt)
        {
            Vector2 change = heading * mob.MoveSpeed - mob.velocity;
            float maxChange = mob.MoveSpeed * _acceleration * dt;
            if (change.Length() > maxChange) change = Vector2.Normalize(change) * maxChange;
            mob.velocity += change;

            float minSpeed = mob.MoveSpeed * MinSpeedFactor;
            if (mob.velocity.Length() >= minSpeed) return;

            // While it turns around it keeps moving to a side, which makes the turn a swoop
            var side = new Vector2(-heading.Y, heading.X);
            float forward = Vector2.Dot(mob.velocity, heading);
            float sideways = MathF.Sqrt(MathF.Max(0f, minSpeed * minSpeed - forward * forward));
            if (Vector2.Dot(mob.velocity, side) < 0) sideways = -sideways;
            mob.velocity = heading * forward + side * sideways;
        }

        private void MoveHorizontally(Mob mob, Map.Map map, float dt, bool isInLiquid)
        {
            Vector2 position = mob.GetPosition();
            Rectangle bounds = mob.GetRectangle();
            float newX = position.X + mob.velocity.X * dt;
            int direction = Math.Sign(mob.velocity.X);
            var moved = new Rectangle((int)MathF.Floor(newX), bounds.Y, bounds.Width, bounds.Height);

            if (mob.IsRectCollidingWithMap(moved, map, out int tileX, out _, findRightmost: direction < 0))
            {
                newX = direction > 0 ? tileX * Global.TileSize - bounds.Width : direction < 0 ? (tileX + 1) * Global.TileSize : position.X;
            }
            else if (newX < 0 || moved.Right > map.TilesWide * Global.TileSize)
            {
                newX = MathHelper.Clamp(newX, 0, map.TilesWide * Global.TileSize - bounds.Width);
            }
            else if (!isInLiquid && IsTouchingLiquid(moved, map))
            {
                newX = position.X;
            }
            else
            {
                mob.SetPosition(new Vector2(newX, position.Y));
                return;
            }

            mob.SetPosition(new Vector2(newX, position.Y));
            if (direction == 0) return;

            mob.velocity.X = Bounce(mob, mob.velocity.X);
            _wanderDirection = -direction;
            // Up or down along the wall. If that is not the way, it may try the other after the next bounce
            if (mob.Target != null && Math.Sign(GetWayToTarget(mob).X) == direction)
            {
                StartDetour(new Vector2(direction * DetourLean, Random.Shared.Next(2) * 2 - 1));
            }
        }

        private void MoveVertically(Mob mob, Map.Map map, float dt, bool isInLiquid)
        {
            Vector2 position = mob.GetPosition();
            Rectangle bounds = mob.GetRectangle();
            float newY = position.Y + mob.velocity.Y * dt;
            int direction = Math.Sign(mob.velocity.Y);
            var moved = new Rectangle(bounds.X, (int)MathF.Floor(newY), bounds.Width, bounds.Height);

            if (mob.IsRectCollidingWithMap(moved, map, out _, out int tileY, findBottommost: direction < 0))
            {
                newY = direction > 0 ? tileY * Global.TileSize - bounds.Height : direction < 0 ? (tileY + 1) * Global.TileSize : position.Y;
            }
            else if (newY < 0 || moved.Bottom > map.TilesHigh * Global.TileSize)
            {
                newY = MathHelper.Clamp(newY, 0, map.TilesHigh * Global.TileSize - bounds.Height);
            }
            else if (!isInLiquid && IsTouchingLiquid(moved, map))
            {
                newY = position.Y;
            }
            else
            {
                mob.SetPosition(new Vector2(position.X, newY));
                return;
            }

            mob.SetPosition(new Vector2(position.X, newY));
            if (direction == 0) return;

            mob.velocity.Y = Bounce(mob, mob.velocity.Y);
            // Along the floor or the ceiling, the way it was already going. Inside the target it is just the ground it stands on
            if (mob.Target != null && Math.Sign(GetWayToTarget(mob).Y) == direction && !mob.GetRectangle().Intersects(mob.Target.GetRectangle()))
            {
                StartDetour(new Vector2(mob.velocity.X < 0 ? -1f : 1f, direction * DetourLean));
            }
        }

        private static float Bounce(Mob mob, float speed) =>
            -Math.Sign(speed) * MathF.Max(Math.Abs(speed) * BounceFactor, mob.MoveSpeed * MinSpeedFactor);

        private void StartDetour(Vector2 way)
        {
            // It leans on the block all the way, so it keeps touching it
            if (_detourTimer > 0) return;

            _detour = Vector2.Normalize(way);
            _detourLength = _detourTimer > -RetryTime
                ? MathF.Min(_detourLength * RetryFactor, MaxRetryTime)
                : MathHelper.Lerp(MinDetourTime, MaxDetourTime, Random.Shared.NextSingle());
            _detourTimer = _detourLength;
        }

        /// <summary>Water and lava are like the ground for it: it doesn't go into them on its own.</summary>
        private static bool IsTouchingLiquid(Rectangle bounds, Map.Map map) => map.IsTouchingWater(bounds, out _) || map.IsTouchingLava(bounds);
    }
}
