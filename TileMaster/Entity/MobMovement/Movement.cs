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

        /// <summary>Lets the mob fall through the platforms between it and a target that stands lower.</summary>
        protected static void DropTowardsTarget(Mob mob)
        {
            // A target in the air may still land on the same platform
            bool isTargetNear = mob.Target != null && mob.Target.IsOnSolidBlock
                && Math.Abs(mob.Target.GetPosition().X - mob.GetPosition().X) < VerticalChaseDistance;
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
