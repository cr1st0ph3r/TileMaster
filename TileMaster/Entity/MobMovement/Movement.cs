using System;
using Microsoft.Xna.Framework;

namespace TileMaster.Entity.MobMovement
{
    public abstract class Movement
    {
        /// <summary>
        /// Whether the movement type can jump or not.
        /// </summary>
        public bool CanJump { get; set; }

        /// <summary>How close to the target (horizontal pixels) the mob has to be to jump up, or drop through platforms, to reach it.</summary>
        protected const float VerticalChaseDistance = 48f;

        /// <summary>Seconds without getting anywhere after which a mob that chases its target is stuck.</summary>
        public const float StuckTime = 3f;
        /// <summary>How far (pixels) it has to get from where it was to not be stuck.</summary>
        private static float ProgressDistance => 2 * Global.TileSize;
        /// <summary>How far (tiles) it goes away when it is stuck, before it chases again.</summary>
        public const int MinDetourTiles = 4;
        public const int MaxDetourTiles = 8;
        /// <summary>Seconds after which it chases again even if something kept it from getting that far.</summary>
        private const float MaxDetourTime = 4f;
        /// <summary>Horizontal distance (pixels) to the target at which it stops, to prevent jitter.</summary>
        private const float TargetTolerance = 10f;

        // Where it last made progress, and how long ago
        private Vector2? _progressPosition;
        private float _timeWithoutProgress;
        private int _detourDirection;
        private float _detourEndDistance;
        private float _detourStartX;
        private float _detourTime;

        /// <summary>Whether the mob is going away from where it got stuck, instead of chasing.</summary>
        public bool IsOnDetour => _detourDirection != 0;

        /// <summary>
        /// Where the mob wants to go: -1 for left, 1 for right, or 0 to stay. That is towards its target, but when it is stuck,
        /// like behind a wall or right above the target, it goes a few tiles away first, so mobs don't gather in one place.
        /// Call it once per update.
        /// </summary>
        protected int GetDirection(Mob mob, float dt)
        {
            if (mob.Target == null)
            {
                StopDetour();
                return 0;
            }

            Vector2 position = mob.GetPosition();
            float distance = GetDistanceToTarget(mob);
            int chaseDirection = Math.Abs(distance) <= TargetTolerance ? 0 : Math.Sign(distance);

            // Leaving, breaking a door and hitting the target are not being stuck
            if (mob.IsRetreating || mob.DoorCooldown > 0 || mob.GetRectangle().Intersects(mob.Target.GetRectangle()))
            {
                StopDetour();
                return chaseDirection;
            }

            if (IsOnDetour)
            {
                _detourTime += dt;
                if (Math.Abs(position.X - _detourStartX) < _detourEndDistance && _detourTime < MaxDetourTime) return _detourDirection;
                StopDetour();
                return chaseDirection;
            }

            _timeWithoutProgress += dt;
            // Jumping in place is no progress: only where it stands counts
            if (!mob.IsOnSolidBlock) return chaseDirection;

            if (_progressPosition is not Vector2 last || Vector2.Distance(last, position) >= ProgressDistance)
            {
                _progressPosition = position;
                _timeWithoutProgress = 0f;
            }
            else if (_timeWithoutProgress >= StuckTime)
            {
                // Right above or below the target, both sides are as good
                _detourDirection = chaseDirection != 0 ? -chaseDirection : Random.Shared.Next(2) * 2 - 1;
                _detourEndDistance = Random.Shared.Next(MinDetourTiles, MaxDetourTiles + 1) * Global.TileSize;
                _detourStartX = position.X;
                _detourTime = 0f;
                return _detourDirection;
            }
            return chaseDirection;
        }

        /// <summary>Horizontal pixels from the middle of the mob to that of its target, negative to the left. From their corners, large mobs would stop beside it.</summary>
        private static float GetDistanceToTarget(Mob mob) =>
            mob.Target.GetPosition().X + mob.Target.GetRectangle().Width / 2f - mob.GetPosition().X - mob.GetRectangle().Width / 2f;

        private void StopDetour()
        {
            _detourDirection = 0;
            _progressPosition = null;
            _timeWithoutProgress = 0f;
        }

        /// <summary>Lets the mob fall through the platforms between it and a target that stands lower.</summary>
        protected static void DropTowardsTarget(Mob mob)
        {
            // A target in the air may still land on the same platform
            bool isTargetNear = mob.Target != null && mob.Target.IsOnSolidBlock
                && Math.Abs(GetDistanceToTarget(mob)) < VerticalChaseDistance;
            mob.IgnorePlatformsAbove = isTargetNear ? mob.Target.GetRectangle().Bottom : 0f;
        }

        /// <summary>
        /// Moves the mob.
        /// </summary>
        /// <param name="gameTime"></param>
        /// <param name="mob"></param>
        /// <param name="map"></param>
        public abstract void Move(GameTime gameTime, Mob mob, Map.Map map);
    }
}
