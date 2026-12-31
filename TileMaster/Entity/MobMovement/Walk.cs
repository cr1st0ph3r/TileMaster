using System;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Helper;

namespace TileMaster.Entity.MobMovement
{
    /// <summary>
    /// Walks straight towards the target, or away from it to keep its distance, over slopes, and jumps when a wall is in the way or the target stands higher up.
    /// </summary>
    public class Walk : Movement
    {
        /// <summary>Seconds between jumps, so mobs that cannot get past a wall don't bounce against it without a pause.</summary>
        private const float JumpInterval = 0.9f;

        private float _jumpCooldown;

        public Walk()
        {
            CanJump = true;
        }

        public override void Move(GameTime gameTime, Mob mob, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _jumpCooldown -= dt;

            bool isCharging = mob.Action == MobAction.Charging;
            // It stands still to throw, and for most of what else it can do
            bool isBusy = mob.IsThrowing || mob.Action != MobAction.None;
            float targetVelX = isBusy ? 0f : GetDirection(mob, dt) * mob.MoveSpeed;
            float accel = mob.IsOnSolidBlock ? 10f : 6f; // Faster on ground, slower in air
            mob.velocity.X = MathHelper.Lerp(mob.velocity.X, targetVelX, Math.Min(1f, accel * dt));
            if (targetVelX == 0 && Math.Abs(mob.velocity.X) < 1f) mob.velocity.X = 0f;
            if (isCharging) mob.velocity.X = mob.ChargeDirection * mob.ChargeSpeed;

            DropTowardsTarget(mob);
            if (mob.IsBoss && mob.IgnorePlatformsAbove > 0 && !HasRoom(mob, map, mob.GetRectangle().Bottom + Global.TileSize)) mob.IgnorePlatformsAbove = 0f;
            mob.IsOnSolidBlock = !InputHelper.HandleMovingDown(mob, map);

            if (!mob.IsOnSolidBlock && mob.velocity.Y < mob.MaxFallSpeed)
            {
                mob.velocity.Y += Entity.Gravity * dt;
            }

            bool hitWall = MoveHorizontally(mob, map, dt);
            if (isCharging)
            {
                if (hitWall) mob.RunIntoWall();
            }
            else if (!isBusy && (hitWall || !IsOnDetour && !IsKeepingDistance && IsTargetAbove(mob) && (!mob.IsBoss || CanJumpTowardsTarget(mob, map))))
            {
                TryJump(mob);
            }
            MoveVertically(mob, map, dt);
            if (mob.IsOnSolidBlock && mob.velocity.Y >= 0)
            {
                SnapToGround(mob, map);
            }

            mob.UpdateGridPosition(map);
        }

        /// <summary>
        /// Whether a boss that walks could stand a bit higher or lower than it is without getting into an opening of the ceiling or the
        /// floor, which are <see cref="WorldGeneration.DungeonOpening.Size"/> tiles wide. So it never leaves its hall through them.
        /// </summary>
        /// <param name="bottom">Where its feet would be, in world pixels.</param>
        private static bool HasRoom(Mob mob, Map.Map map, int bottom)
        {
            Rectangle bounds = mob.GetRectangle();
            int width = Math.Max(bounds.Width, (WorldGeneration.DungeonOpening.Size + 1) * Global.TileSize);
            // Next to a wall there is only room on one side
            foreach (int left in new[] { bounds.Center.X - width / 2, bounds.Left, bounds.Right - width })
            {
                if (IsFree(map, new Rectangle(left, bottom - bounds.Height, width, bounds.Height))) return true;
            }
            return false;
        }

        /// <summary>Whether a boss has room where its jump would take it: next to its target, or as near as it gets if that is higher.</summary>
        private static bool CanJumpTowardsTarget(Mob mob, Map.Map map)
        {
            int height = (int)(mob.JumpVelocity * mob.JumpVelocity / (2f * Entity.Gravity)) / Global.TileSize * Global.TileSize;
            return HasRoom(mob, map, Math.Max(mob.Target.GetRectangle().Bottom, mob.GetRectangle().Bottom - height));
        }

        private static bool IsFree(Map.Map map, Rectangle area)
        {
            for (int y = area.Top / Global.TileSize; y <= (area.Bottom - 1) / Global.TileSize; y++)
            {
                for (int x = area.Left / Global.TileSize; x <= (area.Right - 1) / Global.TileSize; x++)
                {
                    if (map.GetTileAt(x, y)?.IsOccupied != false) return false;
                }
            }
            return true;
        }

        private static bool IsTargetAbove(Mob mob)
        {
            // A target in the air is only jumping: wait for it to land somewhere
            if (mob.Target == null || !mob.Target.IsOnSolidBlock) return false;

            return mob.GetRectangle().Bottom - mob.Target.GetRectangle().Bottom > Global.TileSize * 1.5f
                && Math.Abs(mob.Target.GetPosition().X - mob.GetPosition().X) < VerticalChaseDistance;
        }

        private void TryJump(Mob mob)
        {
            if (!CanJump || !mob.IsOnSolidBlock || _jumpCooldown > 0) return;

            mob.Jump();
            _jumpCooldown = JumpInterval;
        }

        /// <returns>True when a wall stopped the mob.</returns>
        private static bool MoveHorizontally(Mob mob, Map.Map map, float dt)
        {
            Vector2 position = mob.GetPosition();
            Rectangle bounds = mob.GetRectangle();
            float newX = position.X + mob.velocity.X * dt;
            Rectangle moved = new Rectangle((int)newX, (int)position.Y, bounds.Width, bounds.Height);

            if (!mob.IsRectCollidingWithMap(moved, map, out int tileX, out int tileY, findRightmost: mob.velocity.X < 0))
            {
                mob.SetPosition(new Vector2(newX, position.Y));
                return false;
            }

            var tile = map.GetTileAt(tileX, tileY);
            if (tile != null && tile.IsSlope && tileY == GetFeetRow(position.Y, bounds.Height))
            {
                // Slopes at feet level are walked over: up when they rise, and down only while on the ground
                float slopeY = SlopeCollisionHelper.GetSlopeRestPosition(tile, moved.Bottom, moved.Left, moved.Right) - bounds.Height;
                float newY = slopeY < position.Y || mob.IsOnSolidBlock && mob.velocity.Y >= 0 ? slopeY : position.Y;

                // The slope must not hide a wall behind it, or the mob ends up inside the wall
                moved.Y = (int)newY;
                if (mob.velocity.X != 0 && Entity.IsWallBehindSlope(moved, map, tileX, mob.velocity.X < 0, out int wallX))
                {
                    newX = mob.velocity.X > 0 ? wallX * Global.TileSize - bounds.Width : (wallX + 1) * Global.TileSize;
                    mob.SetPosition(new Vector2(newX, newY));
                    mob.velocity.X = 0f;
                    return true;
                }
                mob.SetPosition(new Vector2(newX, newY));
                return false;
            }

            if (mob.velocity.X > 0)
            {
                mob.SetPosition(new Vector2(tileX * Global.TileSize - bounds.Width, position.Y));
            }
            else if (mob.velocity.X < 0)
            {
                mob.SetPosition(new Vector2((tileX + 1) * Global.TileSize, position.Y));
            }
            bool wasMoving = mob.velocity.X != 0;
            mob.velocity.X = 0f;
            return wasMoving;
        }

        private static void MoveVertically(Mob mob, Map.Map map, float dt)
        {
            Vector2 position = mob.GetPosition();
            Rectangle bounds = mob.GetRectangle();
            float newY = position.Y + mob.velocity.Y * dt;
            Rectangle moved = new Rectangle((int)position.X, (int)newY, bounds.Width, bounds.Height);

            if (!mob.IsVerticalMoveBlocked(bounds, moved, map, out int tileX, out int tileY))
            {
                mob.SetPosition(new Vector2(position.X, newY));
                if (mob.velocity.Y > 0) mob.IsOnSolidBlock = false;
                return;
            }

            var tile = map.GetTileAt(tileX, tileY);
            bool isSlope = tile != null && tile.IsSlope;
            if (mob.velocity.Y > 0)
            {
                // Landed
                float groundY = isSlope
                    ? SlopeCollisionHelper.GetSlopeRestPosition(tile, moved.Bottom, moved.Left, moved.Right)
                    : tileY * Global.TileSize;
                mob.SetPosition(new Vector2(position.X, groundY - bounds.Height));
                mob.IsOnSolidBlock = true;
            }
            else if (mob.velocity.Y < 0)
            {
                if (isSlope && tileY == GetFeetRow(position.Y, bounds.Height))
                {
                    // Jumping off the slope the mob stands on
                    mob.SetPosition(new Vector2(position.X, newY));
                    return;
                }
                // Head bump
                mob.SetPosition(new Vector2(position.X, (tileY + 1) * Global.TileSize));
            }
            mob.velocity.Y = 0f;
        }

        /// <summary>Closes the small gap that counts as standing but shows as floating above the ground.</summary>
        private static void SnapToGround(Mob mob, Map.Map map)
        {
            Vector2 position = mob.GetPosition();
            Rectangle bounds = mob.GetRectangle();
            var feetTile = map.GetTileAt(bounds.Center.X / Global.TileSize, GetFeetRow(position.Y, bounds.Height));
            if (feetTile != null && feetTile.IsSlope) return;

            const float SnapTolerance = 3f;
            float bottom = position.Y + bounds.Height;
            float tileTop = MathF.Round(bottom / Global.TileSize) * Global.TileSize;
            if (Math.Abs(tileTop - bottom) <= SnapTolerance)
            {
                mob.SetPosition(new Vector2(position.X, tileTop - bounds.Height));
                mob.velocity.Y = 0f;
            }
        }

        private static int GetFeetRow(float top, int height) => (int)((top + height - 1) / Global.TileSize);
    }
}
