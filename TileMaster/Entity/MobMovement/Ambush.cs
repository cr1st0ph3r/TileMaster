using System;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Tiles;
using TileMaster.Map;

namespace TileMaster.Entity.MobMovement
{
    /// <summary>
    /// Hangs still on a thread from a block, a branch or leaves, and lets go when its target walks underneath. From then on it chases like
    /// those that <see cref="Walk"/>, and never goes back up. Without <see cref="Hang"/> it only walks.
    /// </summary>
    public class Ambush : Walk
    {
        /// <summary>The longest thread, in tiles. Each one has its own length, so that they don't hang side by side at the same height.</summary>
        public const int MaxThreadTiles = 10;
        private const int MinThreadTiles = 2;

        /// <summary>Tiles it leaves free between itself and the ground, so that the player fits underneath.</summary>
        private const int TilesAboveGround = 5;

        /// <summary>How fast it comes down on its thread when it has just appeared, in pixels per second.</summary>
        private const float ThreadSpeed = 30f;

        /// <summary>How far to each side (pixels) of the way straight down it notices its target: 2 tiles and a half.</summary>
        public static float NoticeWidth => 2.5f * Global.TileSize;

        /// <summary>How far below it (tiles) it still notices its target.</summary>
        public const int NoticeDepth = 24;

        private readonly float _threadLength = Global.TileSize * MathHelper.Lerp(MinThreadTiles, MaxThreadTiles, Random.Shared.NextSingle());

        /// <summary>Whether it hangs on its thread. Once it lets go it never goes back to it.</summary>
        public bool IsHanging { get; private set; }

        /// <summary>Where its thread is tied, in world pixels: the lower edge of what it hangs from.</summary>
        public Vector2 Anchor { get; private set; }

        /// <summary>Ties its thread to what is right above it.</summary>
        public void Hang(Mob mob)
        {
            IsHanging = true;
            Rectangle bounds = mob.GetRectangle();
            Anchor = new Vector2(bounds.Center.X, bounds.Top);
        }

        /// <summary>Whether a thread can be tied to a tile: a block, wood or leaves.</summary>
        public static bool CanHold(Tile tile) => tile.IsOccupied || TreeSpecies.IsTrunk(tile.TileId) || TreeSpecies.IsLeaf(tile.TileId);

        public override void Move(GameTime gameTime, Mob mob, Map.Map map)
        {
            if (IsHanging && ShouldLetGo(mob, map))
            {
                IsHanging = false;
                mob.IsOnSolidBlock = false;
            }
            if (!IsHanging)
            {
                base.Move(gameTime, mob, map);
                return;
            }

            mob.velocity = Vector2.Zero;
            mob.IsOnSolidBlock = false;
            LowerItself(mob, map, (float)gameTime.ElapsedGameTime.TotalSeconds);
            mob.UpdateGridPosition(map);
        }

        private void LowerItself(Mob mob, Map.Map map, float dt)
        {
            Vector2 position = mob.GetPosition();
            if (position.Y - Anchor.Y >= _threadLength) return;

            Rectangle bounds = mob.GetRectangle();
            int bottom = bounds.Bottom / Global.TileSize;
            for (int y = bottom; y <= bottom + TilesAboveGround; y++)
            {
                for (int x = bounds.Left / Global.TileSize; x <= (bounds.Right - 1) / Global.TileSize; x++)
                {
                    if (map.GetTileAt(x, y) is not { IsOccupied: false } tile || tile.Water > 0) return;
                }
            }
            mob.SetPosition(new Vector2(position.X, position.Y + ThreadSpeed * dt));
        }

        private bool ShouldLetGo(Mob mob, Map.Map map)
        {
            if (mob.Health < mob.MaxHealth) return true;
            // Null while the chunk is not loaded
            if (map.GetTileAt((int)Anchor.X / Global.TileSize, (int)Anchor.Y / Global.TileSize - 1) is Tile holder && !CanHold(holder)) return true;
            return mob.Target != null && IsUnderneath(mob.GetRectangle(), mob.Target.GetRectangle(), map);
        }

        /// <summary>Whether the target is below, near enough, and with no block in between.</summary>
        private static bool IsUnderneath(Rectangle bounds, Rectangle target, Map.Map map)
        {
            if (Math.Abs(target.Center.X - bounds.Center.X) > NoticeWidth) return false;
            if (target.Bottom <= bounds.Top || target.Top - bounds.Bottom > NoticeDepth * Global.TileSize) return false;

            int x = bounds.Center.X / Global.TileSize;
            for (int y = bounds.Bottom / Global.TileSize; y < target.Top / Global.TileSize; y++)
            {
                if (map.GetTileAt(x, y)?.IsOccupied != false) return false;
            }
            return true;
        }
    }
}
