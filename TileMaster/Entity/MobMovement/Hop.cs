using Microsoft.Xna.Framework;
using TileMaster.Helper;

namespace TileMaster.Entity.MobMovement
{
    /// <summary>Hops towards the target. Water is solid for it: it lands on the surface and hops across, but never goes under. So is lava for those that it does not harm.</summary>
    public class Hop : Movement
    {
        /// <summary>Steps in the water up to this high (pixels) don't stop it: the surface is uneven while it flows.</summary>
        private const int WaterStep = 4;
        /// <summary>How fast it comes up when water covers it, in pixels per second.</summary>
        private const float FloatSpeed = 100f;

        private float hopTimer = 0f; // Timer for hop interval
        private readonly float hopInterval; // Seconds from the start of a hop to the next
        private bool isHopping = false; // Whether the mob is currently hopping
        private float hopStartX;
        private bool hitSomething; // Whether a block, or the side of water, was in the way of this hop

        /// <summary>A hop that something stopped and that got less far than this (pixels) was in vain.</summary>
        private static float MinHopDistance => 4 * Global.TileSize;

        /// <summary>How many hops were in vain, because of a wall or a ceiling. Each one that wasn't takes one away. In the open there are none, wherever the target goes.</summary>
        public int HopsInVain { get; set; }

        public Hop(float hopInterval = 0.8f)
        {
            this.hopInterval = hopInterval;
            CanJump = true;
        }

        public override void Move(GameTime gameTime, Mob mob, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Update hop timer
            hopTimer += dt;

            bool isUnderwater = FloatUp(mob, map, dt);
            if (isUnderwater)
            {
                mob.IsOnSolidBlock = false;
                mob.velocity.Y = 0f;
            }

            float targetVelX = GetDirection(mob, dt) * mob.MoveSpeed;
            if (mob.Target != null)
            {
                // Apply acceleration/friction (Lerp toward target velocity)
                // It only advances in the air, and rests on the ground until the next hop
                if (mob.IsOnSolidBlock) Rest(mob, dt);
                else mob.velocity.X = MathHelper.Lerp(mob.velocity.X, targetVelX, 2f * dt);

                // Initiate hop periodically if on ground and moving toward target
                if (mob.IsOnSolidBlock && !isHopping && hopTimer >= hopInterval && targetVelX != 0)
                {
                    mob.velocity.X = targetVelX;
                    mob.Jump();
                    isHopping = true;
                    hopTimer = 0f;
                    hopStartX = mob.GetPosition().X;
                    hitSomething = false;
                }
            }
            else
            {
                // Decelerate if no target
                if (mob.IsOnSolidBlock) Rest(mob, dt);
                else mob.velocity.X = MathHelper.Lerp(mob.velocity.X, 0, 2f * dt);
            }

            // Reset hop state when landed
            if (mob.IsOnSolidBlock && isHopping)
            {
                isHopping = false;
                bool wasInVain = hitSomething && System.Math.Abs(mob.GetPosition().X - hopStartX) < MinHopDistance;
                HopsInVain = System.Math.Max(0, HopsInVain + (wasInVain ? 1 : -1));
            }

            // 1.5 Check Ground (Prevent floating over pits)
            DropTowardsTarget(mob);
            bool shouldFall = InputHelper.HandleMovingDown(mob, map);
            mob.IsOnSolidBlock = !isUnderwater && (!shouldFall || IsOnWater(mob, map));

            // 2. Apply Gravity/Vertical Velocity
            if (!mob.IsOnSolidBlock && !isUnderwater && mob.velocity.Y < mob.MaxFallSpeed)
            {
                mob.velocity.Y += Entity.Gravity * dt;
            }

            // 3. Collision Resolution - Horizontal
            Vector2 position = mob.GetPosition();
            Rectangle rectangle = mob.GetRectangle();

            float newX = position.X + mob.velocity.X * dt;
            Rectangle testRectX = new Rectangle((int)newX, (int)position.Y, rectangle.Width, rectangle.Height);

            if (mob.IsRectCollidingWithMap(testRectX, map, out int hitTileX, out int hitTileY, findRightmost: mob.velocity.X < 0))
            {
                // collided on X axis: clamp/stop
                if (mob.velocity.X > 0)
                {
                    mob.SetPosition(new Vector2(hitTileX * Global.TileSize - rectangle.Width, position.Y));
                }
                else if (mob.velocity.X < 0)
                {
                    mob.SetPosition(new Vector2((hitTileX + 1) * Global.TileSize, position.Y));
                }
                // Obstacles need no jump of their own: the next hop goes over them
                hitSomething = true;
                mob.velocity.X = 0f;
            }
            else if (!isUnderwater && map.IsTouchingWater(testRectX, out int waterTop, mob.LivesInLava))
            {
                // The side of the water: over it if it is low, or else it is a wall
                testRectX.Y = waterTop - rectangle.Height;
                if (rectangle.Bottom - waterTop <= WaterStep && !mob.IsRectCollidingWithMap(testRectX, map, out _, out _))
                {
                    mob.SetPosition(new Vector2(newX, testRectX.Y));
                }
                else
                {
                    mob.velocity.X = 0f;
                    hitSomething = true;
                }
            }
            else
            {
                mob.SetPosition(new Vector2(newX, position.Y));
            }
            
            // Re-read position for Y calculation
            position = mob.GetPosition();

            // 4. Collision Resolution - Vertical
            float newY = position.Y + mob.velocity.Y * dt;
            Rectangle testRectY = new Rectangle((int)position.X, (int)newY, rectangle.Width, rectangle.Height);

            bool isBlocked = mob.IsVerticalMoveBlocked(mob.GetRectangle(), testRectY, map, out hitTileX, out hitTileY);
            if (!isUnderwater && TryLandOnWater(mob, map, testRectY.Bottom, out int surface) && (!isBlocked || surface <= hitTileY * Global.TileSize))
            {
                mob.SetPosition(new Vector2(position.X, surface - rectangle.Height));
                mob.IsOnSolidBlock = true;
                mob.velocity.Y = 0f;
            }
            else if (isBlocked)
            {
                if (mob.velocity.Y > 0)
                {
                    // Landed
                    mob.SetPosition(new Vector2(position.X, hitTileY * Global.TileSize - rectangle.Height));
                    mob.IsOnSolidBlock = true;
                }
                else if (mob.velocity.Y < 0)
                {
                    // Head bump
                    hitSomething = true;
                    mob.SetPosition(new Vector2(position.X, (hitTileY + 1) * Global.TileSize));
                }
                mob.velocity.Y = 0f;
            }
            else
            {
                mob.SetPosition(new Vector2(position.X, newY));
                if (mob.velocity.Y > 0) mob.IsOnSolidBlock = false;
            }

            // 5. Update Grid status
            mob.UpdateGridPosition(map);             
        }

        /// <summary>Brings the mob up when water has covered it, like when it is poured over it.</summary>
        /// <returns>Whether it is still under water.</returns>
        private static bool FloatUp(Mob mob, Map.Map map, float dt)
        {
            Rectangle bounds = mob.GetRectangle();
            if (!map.IsTouchingWater(bounds, out int surface, mob.LivesInLava)) return false;

            Vector2 position = mob.GetPosition();
            float restY = surface - bounds.Height;
            float newY = position.Y - restY <= WaterStep ? restY : MathHelper.Max(restY, position.Y - FloatSpeed * dt);
            bounds.Y = (int)newY;
            // Under a ceiling it has to get out sideways
            if (mob.IsRectCollidingWithMap(bounds, map, out _, out _)) return true;

            mob.SetPosition(new Vector2(position.X, newY));
            return map.IsTouchingWater(bounds, out _, mob.LivesInLava);
        }

        /// <summary>Whether the feet of the mob are right on the surface.</summary>
        private static bool IsOnWater(Mob mob, Map.Map map)
        {
            Rectangle bounds = mob.GetRectangle();
            return map.IsTouchingWater(new Rectangle(bounds.X, bounds.Bottom, bounds.Width, 1), out _, mob.LivesInLava);
        }

        /// <summary>Looks for water between the feet of a falling mob and where they would be after the move.</summary>
        private static bool TryLandOnWater(Mob mob, Map.Map map, int newBottom, out int surface)
        {
            surface = 0;
            Rectangle bounds = mob.GetRectangle();
            return mob.velocity.Y > 0 && newBottom > bounds.Bottom
                && map.IsTouchingWater(new Rectangle(bounds.X, bounds.Bottom, bounds.Width, newBottom - bounds.Bottom), out surface, mob.LivesInLava);
        }

        private static void Rest(Mob mob, float dt)
        {
            mob.velocity.X = MathHelper.Lerp(mob.velocity.X, 0, 10f * dt);
            // Exactly 0, for the idle animation
            if (System.Math.Abs(mob.velocity.X) < 1f) mob.velocity.X = 0f;
        }
    }
}
