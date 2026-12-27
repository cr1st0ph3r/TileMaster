using Microsoft.Xna.Framework;
using TileMaster.Helper;

namespace TileMaster.Entity.MobMovement
{
    public partial class Snail : Movement
    {
        private Vector2 _gravityDir = new Vector2(0, 1); // Points towards the surface
        private float _currentRotation = 0f;
        /// <summary>Speed away from its surface, in pixels per second, above which it was knocked off instead of crawling.</summary>
        private const float MinThrowSpeed = 1f;

        public Snail()
        {
            CanJump = false;
        }

        private float _lastMoveDir = 0;
        // Whether it left the surface without crawling around its edge, like when it is hit. It holds on to whatever it touches next
        private bool _isFalling = false;

        public override void Move(GameTime gameTime, Mob mob, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

            if (mob.Texture != null)
            {
                mob.Origin = new Vector2(mob.Texture.Width / 2f, mob.Texture.Height / 2f);
            }

            // Diagonals and outer corners have their own way of moving, see Snail.Slopes.cs
            if (_isOnSlope || _isPivoting || TryLeaveFlatSide(mob, map))
            {
                if (_isPivoting) HandlePivot(dt, mob, map);
                else HandleSlopeMovement(dt, mob, map);
                mob.Rotation = _currentRotation;
                return;
            }

            // 1. Check Ground Status First
            Rectangle bounds = mob.GetRectangle();
            Vector2 gravCheckPos = mob.GetPosition() + _gravityDir * 5f;
            Rectangle gravRect = new Rectangle((int)gravCheckPos.X, (int)gravCheckPos.Y, bounds.Width, bounds.Height);
            bool onGround = mob.IsRectCollidingWithMap(gravRect, map, out int gHitX, out int gHitY, ignoresTile: IgnoreSlopes(map, bounds, _gravityDir));

            // 2. Decide Mode: Attached vs Air
            if (onGround)
            {
                HandleAttachedMovement(dt, mob, map, bounds, gHitX, gHitY);
            }
            else
            {
                HandleAirMovement(dt, mob, map, bounds);
            }

            // 3. Apply Rotation
            mob.Rotation = _currentRotation;     
        }

        /// <summary>
        /// Handles the movement logic when the mob is attached to a surface.
        /// </summary>
        /// <param name="dt"></param>
        /// <param name="mob"></param>
        /// <param name="map"></param>
        /// <param name="bounds"></param>
        /// <param name="gHitX"></param>
        /// <param name="gHitY"></param>
        private void HandleAttachedMovement(float dt, Mob mob, Map.Map map, Rectangle bounds, int gHitX, int gHitY)
        {
            // 1. Fixed Direction logic
            // We default to 1 (right/forward) if no direction is set.
            if (_lastMoveDir == 0) _lastMoveDir = 1;

            // 2. Tangent Calculation
            // Tangent is always relative to our current gravity/attachment
            Vector2 tangentDir = new Vector2(_gravityDir.Y, -_gravityDir.X);

            float speed = mob.MoveSpeed * 0.5f;
            Vector2 targetVelocity = tangentDir * _lastMoveDir * speed;

            // Lerp towards target velocity to allow knockback to persist
            mob.velocity = Vector2.Lerp(mob.velocity, targetVelocity, System.Math.Min(1f, 10f * dt));

            _isFalling = false;
            float awaySpeed = -Vector2.Dot(mob.velocity, _gravityDir);
            if (awaySpeed > MinThrowSpeed)
            {
                // Knocked off the surface
                MoveAndHold(mob, map, -_gravityDir * awaySpeed * dt);
            }
            else
            {
                // Rests right on the surface, also after a knock that didn't get it off
                mob.velocity += _gravityDir * awaySpeed;
                mob.SetPosition(SnapToTile(mob.GetPosition(), bounds, _gravityDir, gHitX, gHitY));
            }

            // 3. Along the surface. Walls in the way are climbed
            tangentDir = new Vector2(System.Math.Abs(tangentDir.X), System.Math.Abs(tangentDir.Y));
            MoveAndHold(mob, map, tangentDir * Vector2.Dot(mob.velocity, tangentDir) * dt);

            // Update visuals
            UpdateRotation();
        }

        /// <summary>
        /// Handles the movement logic when the mob is in the air (falling).
        /// </summary>
        /// <param name="dt"></param>
        /// <param name="mob"></param>
        /// <param name="map"></param>
        /// <param name="bounds"></param>
        private void HandleAirMovement(float dt, Mob mob, Map.Map map, Rectangle bounds)
        {
            // We are in the air.
            // Check if we just went past a ledge (Convex Corner) too fast to pivot around it.
            // We verify this by looking "Diagonally Inwards" from our previous movement.

            bool foundCorner = false;

            bool isThrown = Vector2.Dot(mob.velocity, _gravityDir) < -MinThrowSpeed;
            if (_lastMoveDir != 0 && !_isFalling && !isThrown)
            {
                Vector2 tangentDir = new Vector2(_gravityDir.Y, -_gravityDir.X);
                Vector2 backTangent = -Vector2.Normalize(tangentDir * _lastMoveDir);
                Vector2 diagonalDir = Vector2.Normalize(_gravityDir + backTangent);

                // Look for block in diagonal direction
                // Shift check rect by enough to hit the block we just left
                Vector2 offset = diagonalDir * 10f;

                Rectangle checkRect = new Rectangle((int)(mob.GetPosition().X + offset.X), (int)(mob.GetPosition().Y + offset.Y), bounds.Width, bounds.Height);
                if (mob.IsRectCollidingWithMap(checkRect, map, out int cHitX, out int cHitY, ignoresTile: IgnoreSlopes(map, bounds, backTangent)))
                {
                    // Found corner block!
                    foundCorner = true;

                    _gravityDir = backTangent; // New Gravity is towards the side face
                    mob.velocity = Vector2.Zero; // Stop fall

                    // Precise Snap to Surface
                    // We must overlap the block (cHitX, cHitY) we just attached to.
                    // Adjust Position to sit on the surface defined by New Gravity.

                    float newX = mob.GetPosition().X;
                    float newY = mob.GetPosition().Y;

                    // If Gravity is Horizontal (Sticking to wall)
                    if (System.Math.Abs(_gravityDir.X) > 0.5f)
                    {
                        // Snap X to wall face
                        if (_gravityDir.X > 0) newX = cHitX * Global.TileSize - bounds.Width; // Left Face (Grav points Right) -> Wait. Grav points TO Wall.
                                                                                              // If Grav=(1,0), Wall is Right. Snap to Left side of wall.
                        else newX = (cHitX + 1) * Global.TileSize; // Right Face (Grav points Left) -> Snap to Right side.

                        // Clamp Y to overlap the block
                        // Ensure top/bottom overlaps
                        float blockTop = cHitY * Global.TileSize;
                        float blockBottom = (cHitY + 1) * Global.TileSize;
                        // Center snail on block center? Or clamp? 
                        // Let's just Clamp to ensure significant overlap (at least 4px?)
                        float min = blockTop - bounds.Height + 4;
                        float max = blockBottom - 4;
                        newY = MathHelper.Clamp(newY, min, max);
                    }
                    else // Gravity Vertical (Ceiling/Floor)
                    {
                        // Snap Y to surface
                        if (_gravityDir.Y > 0) newY = cHitY * Global.TileSize - bounds.Height; // Top Face (Grav Down) -> Snap to top.
                        else newY = (cHitY + 1) * Global.TileSize; // Bottom Face (Grav Up) -> Snap to bottom.

                        // Clamp X
                        float blockLeft = cHitX * Global.TileSize;
                        float blockRight = (cHitX + 1) * Global.TileSize;
                        float min = blockLeft - bounds.Width + 4;
                        float max = blockRight - 4;
                        newX = MathHelper.Clamp(newX, min, max);
                    }

                    mob.SetPosition(new Vector2(newX, newY));

                    UpdateRotation();
                }
            }

            if (!foundCorner)
            {
                // True Air / Falling
                // Reset Gravity to Global Down
                _gravityDir = new Vector2(0, 1);
                _isFalling = true;
                _currentRotation = 0;

                // Apply Global Gravity
                mob.velocity.Y += 1000f * dt; // Gravity
                
                // Gradually slow down horizontal movement if in air (friction)
                mob.velocity.X = MathHelper.Lerp(mob.velocity.X, 0, System.Math.Min(1f, 2f * dt));
                mob.velocity.Y = System.Math.Min(mob.velocity.Y, mob.MaxFallSpeed);

                if (!MoveAndHold(mob, map, new Vector2(mob.velocity.X * dt, 0)))
                    MoveAndHold(mob, map, new Vector2(0, mob.velocity.Y * dt));
            }
        }

        /// <summary>Turns the mob so that its foot points towards the surface, which can be a diagonal.</summary>
        private void UpdateRotation()
        {
            _currentRotation = (float)System.Math.Atan2(_gravityDir.Y, _gravityDir.X) - MathHelper.PiOver2;
        }

        /// <summary>
        /// Moves the mob along one axis. If a block is in the way, it stops there and holds on to it.
        /// </summary>
        /// <returns>Whether there was a block.</returns>
        private bool MoveAndHold(Mob mob, Map.Map map, Vector2 step)
        {
            if (step == Vector2.Zero) return false;

            Vector2 nextPos = mob.GetPosition() + step;
            Rectangle bounds = mob.GetRectangle();
            Rectangle nextRect = new Rectangle((int)nextPos.X, (int)nextPos.Y, bounds.Width, bounds.Height);
            // The nearest block in the direction of the move
            if (!mob.IsRectCollidingWithMap(nextRect, map, out int hitX, out int hitY, findRightmost: step.X < 0, findBottommost: step.Y < 0,
                ignoresTile: IgnoreSlopes(map, bounds, Vector2.Normalize(step))))
            {
                if (IsStoppedByDiagonal(mob, map, nextRect, step)) return true;
                mob.SetPosition(nextPos);
                return false;
            }

            _gravityDir = Vector2.Normalize(step);
            mob.SetPosition(SnapToTile(mob.GetPosition(), bounds, _gravityDir, hitX, hitY));
            // Stop, so that it doesn't jitter through the wall
            mob.velocity = Vector2.Zero;
            return true;
        }

        /// <summary>Where the mob touches the side of a tile that faces it.</summary>
        /// <param name="direction">From the mob to the tile, along one axis.</param>
        private static Vector2 SnapToTile(Vector2 position, Rectangle bounds, Vector2 direction, int tileX, int tileY)
        {
            if (direction.X > 0.5f) position.X = tileX * Global.TileSize - bounds.Width;
            else if (direction.X < -0.5f) position.X = (tileX + 1) * Global.TileSize;
            else if (direction.Y > 0.5f) position.Y = tileY * Global.TileSize - bounds.Height;
            else position.Y = (tileY + 1) * Global.TileSize;
            return position;
        }
    }
}
