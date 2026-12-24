using Microsoft.Xna.Framework.Input;
using System;
using TileMaster.Entity;

namespace TileMaster.Helper
{
    public static class InputHelper
    {
        /// <summary>The action bar slot whose number key was just pressed: 1 to 9 are the first nine slots and 0 is the tenth. Null if none was.</summary>
        public static int? GetPressedActionBarSlot(KeyboardState current, KeyboardState previous)
        {
            for (int slot = 0; slot < Player.ActionBarSlots; slot++)
            {
                Keys key = Keys.D0 + (slot + 1) % 10;
                if (current.IsKeyDown(key) && previous.IsKeyUp(key)) return slot;
            }
            return null;
        }

        public static bool HandleMovingRight(Player player, Map.Map map, KeyboardState keyboardState)
        {
            if (keyboardState.IsKeyDown(Keys.D))
            {
                // tile touching the right edge of the player, at feet level
                var tileAt = map.GetTileAt(player.GetRectangle().Right / Global.TileSize, player.GridY);
                if (tileAt != null && (tileAt.IsOccupied == false || tileAt.IsSlope))
                {
                    return true;//proceed with the moving
                }
            }

            return false;
        }

        public static bool HandleMovingLeft(Player player, Map.Map map, KeyboardState keyboardState)
        {

            if (keyboardState.IsKeyDown(Keys.A))
            {
                // tile touching the left edge of the player, at feet level
                var tileAt = map.GetTileAt((player.GetRectangle().Left - 1) / Global.TileSize, player.GridY);
                if (tileAt != null && (tileAt.IsOccupied == false || tileAt.IsSlope))
                    return true;//proceed with the moving
            }
            return false;
        }

        public static bool HandleMovingDown(Entity.Entity player, Map.Map map)
        {
            // Update chunk info first (keeps existing behavior)
            UpdatePlayerChunk(player, map);

            // Use a small physics-aware test instead of only grid occupancy.
            // Sample points under the feet: the outermost pixels and the center. The edges must be exact: collisions count
            // any overlap, so a foot that is barely on a tile would sink and be pushed back every few frames.
            // Only treat a tile as "supporting" if:
            //  - it's occupied
            //  - the tile top is within a small vertical tolerance from the player's bottom
            //  - there is horizontal overlap between player and that tile
            //
            // This prevents slight horizontal clipping into wall tiles from being
            // interpreted as "standing on top" of that tile (the usual wall-sticking cause).

            var pr = player.GetRectangle();
            int footRow = player.GridY+1;

            int[] sampleXs = new int[]
            {
                pr.Left,
                pr.Left + pr.Width / 2,
                pr.Right - 1
            };

            const int supportTolerancePx = 4;    // max gap allowed between feet and tile top to count as supported
            const int maxPenetrationPx = 4;      // allow tiny penetration before rejecting (prevents jitter)

            foreach (var sampleX in sampleXs)
            {
                // clamp sampleX inside map bounds
                if (sampleX < 0) continue;
                int gx = sampleX / Global.TileSize;
                if (gx < 0 || gx >= Global.MapWidth) continue;

                int globalId = (footRow * Global.MapWidth) + gx;
                string direction = gx > player.GridX ? "right" : (gx < player.GridX ? "left" : "right");
                var tile = map.GetTileByGlobalId(globalId);

                // if tile is missing, chunk is likely not loaded yet. return false to prevent falling into the void
                if (tile == null)
                    return false;

                if (PlatformHelper.Supports(tile, player))
                    return false;

                if (!tile.IsOccupied)
                    continue;

                // Check if this is a slope tile
                if (tile.IsSlope)
                {
                    // For slope tiles, use specialized collision detection
                    if (SlopeCollisionHelper.IsRectangleSupportedBySlope(tile, pr, supportTolerancePx))
                    {
                        // Adjust player position to rest on slope
                        float slopeRestY = SlopeCollisionHelper.GetSlopeRestPosition(tile, pr.Bottom, pr.Left, pr.Right);
                        if (Math.Abs(pr.Bottom - slopeRestY) <= supportTolerancePx)
                        {
                            // Player is properly supported by slope
                            return false;
                        }
                    }
                    continue;
                }

                // Regular tile collision for non-slope tiles
                // get tile rectangle and check vertical relationship with player's bottom
                var tileTop = tile.Rectangle.Top;
                int verticalDelta = tileTop - pr.Bottom; // 0 when perfectly aligned, negative if player penetrates tile

                // require horizontal overlap to be non-zero (avoid counting side-touching tiles)
                int horizOverlap = Math.Min(pr.Right, tile.Rectangle.Right) - Math.Max(pr.Left, tile.Rectangle.Left);

                if (horizOverlap > 0 && verticalDelta <= supportTolerancePx && verticalDelta >= -maxPenetrationPx)
                {
                    // found a supporting tile under player's foot -> do not fall
                    return false;
                }
            }

            // no supporting tiles under sampled foot points -> allow falling
            return true;
        }

        public static bool HandleJump(Entity.Entity player, Map.Map map)
        {
            var tileAt = map.GetTileByGlobalId(player.OnBlock - (Global.MapWidth * player.Height));
            var game = Game.GetInstance();
            if (tileAt is null)
            {
             
                game?.LogMessage($"Jump found null block at block {player.OnBlock - (Global.MapWidth * player.Height)} on chunk {player.OnChunk}",Microsoft.Xna.Framework.Color.Red);
                return false;
            }
            if (tileAt.IsOccupied == false)
            {
                return true;//proceed with the moving
            } 
            game?.LogMessage("Jump found null block at ", Microsoft.Xna.Framework.Color.Red);
            return false;
        }

        public static void UpdatePlayerChunk(Entity.Entity player, Map.Map map)
        {
            // Use player's bottom-center point to decide which chunk they belong to.
            // This is robust against slight overlaps and works regardless of current
            // values on the Player object (keeps InputHelper self-contained).
            var rect = player.GetRectangle();

            // reference point: horizontal center, just above the bottom pixel
            int refX = rect.Left + rect.Width / 2;
            int refY = rect.Bottom - 1;

            // clamp to world pixel bounds
            refX = Math.Max(0, Math.Min(refX, Global.MapWidth * Global.TileSize - 1));
            refY = Math.Max(0, Math.Min(refY, Global.MapHeight * Global.TileSize - 1));

            // convert to grid coordinates (tile indices)
            int gridX = refX / Global.TileSize;
            int gridY = refY / Global.TileSize;

            // update player's grid indices (keeps state consistent)
            player.GridX = gridX;
            player.GridY = gridY;

            // compute chunk coords and 1-based chunk id
            int chunksPerRow = Global.MapWidth / Global.ChunkSize;
            int chunksPerCol = Global.MapHeight / Global.ChunkSize;
            int chunkX = gridX / Global.ChunkSize;
            int chunkY = gridY / Global.ChunkSize;

            // clamp chunk coordinates into valid ranges
            chunkX = Math.Max(0, Math.Min(chunkX, chunksPerRow - 1));
            chunkY = Math.Max(0, Math.Min(chunkY, chunksPerCol - 1));

            int newChunk = 1 + (chunkY * chunksPerRow) + chunkX;

            // prefer assigning the exact chunk when present, otherwise search nearby loaded neighbors
            if (map.GetChunk(newChunk) != null)
            {
                player.OnChunk = newChunk;
            }
            else
            {
                // fallback: find nearest loaded chunk within a 1-chunk radius
                bool found = false;
                for (int dy = -1; dy <= 1 && !found; dy++)
                {
                    for (int dx = -1; dx <= 1 && !found; dx++)
                    {
                        int cx = chunkX + dx;
                        int cy = chunkY + dy;
                        if (cx < 0 || cx >= chunksPerRow || cy < 0 || cy >= chunksPerCol) continue;
                        int cid = 1 + (cy * chunksPerRow) + cx;
                        if (map.GetChunk(cid) != null)
                        {
                            player.OnChunk = cid;
                            found = true;
                        }
                    }
                }
                // if still not found, leave player.onChunk unchanged (prevents spurious assignments)
            }

            // keep onBlock / SteppingOn consistent with the chosen grid indices
            player.OnBlock = (player.GridY * Global.MapWidth) + player.GridX;
            player.SteppingOn = player.OnBlock + Global.MapWidth;
        }
    }
}
