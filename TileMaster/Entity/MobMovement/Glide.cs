using System;
using Microsoft.Xna.Framework;

namespace TileMaster.Entity.MobMovement
{
    /// <summary>Flies straight to its target, through everything in the way. The further away it is the faster it goes, so that nobody can outrun it. See <see cref="Companion.IsReturning"/>.</summary>
    public class Glide : Movement
    {
        /// <summary>Pixels per second. More than the player walks.</summary>
        private const float MinSpeed = 320f;
        /// <summary>The part of the way it does each second, where that is more than <see cref="MinSpeed"/>.</summary>
        private const float CatchUpRate = 3f;

        public override void Move(GameTime gameTime, Mob mob, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            mob.IsOnSolidBlock = false;
            mob.velocity = Vector2.Zero;

            if (mob.Target != null)
            {
                Rectangle target = mob.Target.GetRectangle();
                // Its upper half, which is never inside a slope
                Vector2 way = new Vector2(target.Center.X, target.Top + target.Height / 4f) - mob.GetRectangle().Center.ToVector2();
                float distance = way.Length();
                // Around a target that stands still it would tremble
                if (distance > 2f)
                {
                    float speed = Math.Min(Math.Max(MinSpeed, distance * CatchUpRate), distance / dt);
                    mob.velocity = way / distance * speed;
                    mob.SetPosition(mob.GetPosition() + mob.velocity * dt);
                }
            }
            mob.UpdateGridPosition(map);
        }
    }
}
