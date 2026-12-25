using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Helper;
using TileMaster.Manager;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Model;

namespace TileMaster.Entity
{
    public class Entity
    {
        public Texture2D Texture;
        protected Rectangle rectangle;
        /// <summary>Where the player starts, in world pixels: above the ground in the middle of the map.</summary>
        public static Vector2 SpawnPoint => new Vector2(Global.MapWidth * Global.TileSize / 2, (Global.GroundLevel - 20) * Global.TileSize);
        protected Vector2 position = SpawnPoint;
        public Vector2 velocity;
        public int SteppingOn;
        public int OnBlock;
        public int OnChunk;
        public int GridX;
        public int GridY;
        protected bool hasJumped = false;
        public bool isMoving = false;
        public bool IsOnSolidBlock = false;
        /// <summary>Platforms higher than this, in world pixels, don't hold the entity. The default is above the map: all of them do.</summary>
        public float IgnorePlatformsAbove;
        /// <summary>
        /// Some entities can walk on ceilings and we must disable ths texture flipping check.
        /// </summary>
        public bool CanFlip = true;
        public int Height { get; protected set; }

        /// <summary>The item in its hand, or null.</summary>
        public Item HeldItem { get; set; }

        // physics constants (units: pixels, seconds)
        public const float Gravity = 1000f;       // px/s^2
        public float MaxFallSpeed = 1000f;  // px/s
        public float JumpVelocity = 350f;   // px/s (initial upward velocity)
        public float MoveSpeed = 300f;      // px/s (horizontal)
        protected const float Friction = 800f;       // px/s^2 (deceleration)
public int Health { get; protected set; }
        public int MaxHealth { get; protected set; }
        /// <summary>Taken from the damage of each hit, which still does at least 1.</summary>
        public virtual int Defense { get; protected set; }
        public int AttackPower { get; protected set; }
        protected AnimationManager _animationManager;

        // Size of the collision area. Defaults to the whole texture
        protected virtual int HitboxWidth => Texture.Width;
        protected virtual int HitboxHeight => Texture.Height;
        protected virtual bool HasHitbox => Texture != null;

        public Rectangle GetRectangle()
        {
            return rectangle;
        }

        public Vector2 GetPosition()
        {
            return position;
        }

        public void SetPosition(Vector2 newPos)
        {
            position = newPos;
            if (HasHitbox)
                rectangle = new Rectangle((int)position.X, (int)position.Y, HitboxWidth, HitboxHeight);
        }

        private Vector2 _previousPosition = SpawnPoint;

        /// <summary>From <see cref="position"/> to <see cref="DrawPosition"/>.</summary>
        protected Vector2 DrawOffset { get; private set; }

        /// <summary>Where it is drawn: between where it was before the last step of the game and where it is now.</summary>
        public Vector2 DrawPosition => position + DrawOffset;

        /// <summary>Call before each step of the game, see <see cref="FixedStepClock"/>.</summary>
        public void RememberPosition() => _previousPosition = position;

        /// <summary>Call before drawing a frame.</summary>
        /// <param name="alpha">See <see cref="FixedStepClock.Alpha"/>.</param>
        public virtual void SetDrawMoment(float alpha) => DrawOffset = (_previousPosition - position) * (1f - alpha);

        /// <summary>Puts it somewhere else at once. After <see cref="SetPosition"/> it is drawn moving there instead.</summary>
        public void Teleport(Vector2 newPosition)
        {
            SetPosition(newPosition);
            RememberPosition();
            DrawOffset = Vector2.Zero;
        }

        public virtual void Update(GameTime gameTime, Map.Map map)
        {
        }

        // checks whether 'rect' overlaps any occupied tile in the map.
        // If a collision is found, returns true and outputs the tile coordinates (tileX, tileY) of the first colliding tile.
        internal bool IsRectCollidingWithMap(Rectangle rect, Map.Map map, out int tileX, out int tileY, bool findRightmost = false, bool findBottommost = false)
        {
            tileX = -1;
            tileY = -1;

            int leftTile = rect.Left / Global.TileSize;
            int rightTile = (rect.Right - 1) / Global.TileSize;
            int topTile = rect.Top / Global.TileSize;
            int bottomTile = (rect.Bottom - 1) / Global.TileSize;

            // clamp tile coordinates to map bounds
            leftTile = MathHelper.Clamp(leftTile, 0, Global.MapWidth - 1);
            rightTile = MathHelper.Clamp(rightTile, 0, Global.MapWidth - 1);
            topTile = MathHelper.Clamp(topTile, 0, Global.MapHeight - 1);
            bottomTile = MathHelper.Clamp(bottomTile, 0, Global.MapHeight - 1);

            bool found = false;

            // If we need to find the rightmost or bottommost, we should iterate in reverse order
            // or just keep updating tileX/tileY if a later one is found.
            // Iterating in standard order (top to bottom, left to right) means the FIRST found
            // is the topmost/leftmost. 
            // If findRightmost is true, we want the largest X.
            // If findBottommost is true, we want the largest Y.

            for (int y = topTile; y <= bottomTile; y++)
            {
                for (int x = leftTile; x <= rightTile; x++)
                {
                    // Use GetTileAt for direct access via the new array structure
                    var tile = map.GetTileAt(x, y);
                    if (tile != null && tile.IsOccupied)
                    {
                        if (!found)
                        {
                            tileX = x;
                            tileY = y;
                            found = true;
                        }
                        else
                        {
                            // if we already found one, update if these match the search criteria
                            if (findRightmost && x > tileX)
                            {
                                tileX = x;
                                tileY = y;
                            }
                            if (findBottommost && y > tileY)
                            {
                                tileY = y;
                                tileX = x;
                            }
                        }

                        // if we aren't looking for specific ones, we can exit early
                        if (!findRightmost && !findBottommost) return true;
                    }
                }
            }

            return found;
        }

        /// <summary>
        /// Like <see cref="IsRectCollidingWithMap"/>, for a vertical move with the current velocity. Platforms also count when falling onto them.
        /// </summary>
        /// <param name="from">Where the entity is.</param>
        /// <param name="to">Where it would be after the move.</param>
        internal bool IsVerticalMoveBlocked(Rectangle from, Rectangle to, Map.Map map, out int tileX, out int tileY)
        {
            bool hit = IsRectCollidingWithMap(to, map, out tileX, out tileY, findBottommost: velocity.Y < 0);
            if (velocity.Y > 0 && PlatformHelper.TryFindLanding(this, map, from, to, out int platformX, out int platformY) && (!hit || platformY <= tileY))
            {
                tileX = platformX;
                tileY = platformY;
                return true;
            }
            return hit;
        }

        /// <summary>
        /// Looks for a wall behind the slope the entity is moving over. In a long frame it can reach both at once.
        /// </summary>
        /// <param name="rect">Where the entity would be, already resting on the slope.</param>
        /// <param name="wallX">Column of the nearest wall.</param>
        internal static bool IsWallBehindSlope(Rectangle rect, Map.Map map, int slopeX, bool movingLeft, out int wallX)
        {
            int step = movingLeft ? -1 : 1;
            int lastX = (movingLeft ? rect.Left : rect.Right - 1) / Global.TileSize;
            for (wallX = slopeX + step; (lastX - wallX) * step >= 0; wallX += step)
            {
                for (int y = rect.Top / Global.TileSize; y <= (rect.Bottom - 1) / Global.TileSize; y++)
                {
                    var tile = map.GetTileAt(wallX, y);
                    if (tile != null && tile.IsOccupied && !tile.IsSlope) return true;
                }
            }
            return false;
        }

        /// <summary>The light of the held item, or null when it gives none.</summary>
        public virtual LightSource? GetLight()
        {
            // Those that only light while they work, like a furnace, or while they are worn, do nothing in a hand
            if (HeldItem == null || !HeldItem.IsLightSource || HeldItem.LightsOnlyWhenActive || HeldItem.EquipmentType != null) return null;

            return CreateLight(HeldItem);
        }

        /// <summary>What it wears. Light sources among it light the way, whatever is in its hand.</summary>
        protected virtual IEnumerable<Item> WornItems => Enumerable.Empty<Item>();

        /// <summary>The lights of the held item and of the worn ones.</summary>
        public IEnumerable<LightSource> GetLights()
        {
            if (GetLight() is LightSource held) yield return held;
            foreach (var item in WornItems)
            {
                if (item.IsLightSource) yield return CreateLight(item);
            }
        }

        // At head height inside the hitbox, not at the hand: the hand reaches into walls, and would light their other side
        private LightSource CreateLight(Item item) =>
            new LightSource(rectangle.Center.X / Global.TileSize, (rectangle.Top + rectangle.Height / 5) / Global.TileSize, item);

        public void UpdateGridPosition()
        {
            // update grid indices to reflect new position
            GridX = (int)((position.X + (rectangle.Width / 2)) / Global.TileSize);
            // make GridY reflect the tile row containing the entity's feet (bottom-most pixel)
            GridY = (int)((position.Y + rectangle.Height - 1) / Global.TileSize);

            int newChunkX = GridX / Global.ChunkSize;
            int newChunkY = GridY / Global.ChunkSize;
            OnChunk = (1 + ((newChunkY * (Global.MapWidth / Global.ChunkSize)) + newChunkX));
            OnBlock = (GridY * Global.MapWidth) + GridX;
            SteppingOn = OnBlock + Global.MapWidth;
        }

        public float Rotation { get; set; }
        public Vector2 Origin { get; set; }

        protected virtual bool IsFacingLeft => velocity.X < 0;

        /// <param name="light">Light where the entity is, see <see cref="Map.Map.GetLightAt"/>.</param>
        public virtual void Draw(SpriteBatch spriteBatch, Color light)
        {
            //spriteBatch.Draw(texture, rectangle, Color.White);
            var flip = ((CanFlip && IsFacingLeft) ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
            if (_animationManager != null)
            {
                _animationManager.Rotation = Rotation;
                _animationManager.Origin = Origin;
                _animationManager.Tint = light;
                _animationManager.Draw(spriteBatch, flip, DrawOffset);
            }
        }

        public void CheckBoundaries()
        {
            //keep entity inside boundaries
            if (position.X < 0)
            {
                position.X = 0;
            }
            if (position.Y < 0)
            {
                position.Y = 0;
            }
            if (position.Y > ((Global.MapHeight - 2/*why 2? beats me*/) * Global.TileSize))
            {
                position.Y = (((Global.MapHeight - 2) * Global.TileSize) - 10);
            }
        }

        /// <summary>Health lost with each burn while touching lava.</summary>
        public const int LavaDamage = 20;

        /// <summary>Whether tiles that hurt when touched, like cactus, do nothing to it. Lava still burns it.</summary>
        protected virtual bool IsImmuneToContactDamage => false;

        /// <summary>What it loses for where it is: burnt by lava, or hurt by tiles like cactus. 0 if nothing hurts.</summary>
        protected int GetDamageFromTiles(Map.Map map) =>
            map.IsTouchingLava(GetRectangle()) ? LavaDamage
            : IsImmuneToContactDamage ? 0
            : map.GetContactDamage(GetRectangle());

        public virtual void TakeDamage(int damage, Vector2 knockback)
        {
            int actualDamage = System.Math.Max(0, damage - Defense);
            if (actualDamage == 0)
            {
                actualDamage = 1; // Ensure at least 1 damage is taken
            }
            Health -= actualDamage;
            if (Health < 0) Health = 0;

            if (actualDamage > 0)
            {
                var game = Game.GetInstance();
                if (game != null && game.DamageNumberManager != null)
                {
                    // Spawn number at top center of entity
                    Vector2 spawnPos = new Vector2(position.X + (rectangle.Width / 2), position.Y - 10);
                    game.DamageNumberManager.Add(spawnPos, actualDamage);
                }
            }

            if (knockback != Vector2.Zero)
            {
                ApplyKnockback(knockback);
            }
        }

        public virtual void ApplyKnockback(Vector2 knockback)
        {
            velocity += knockback;
        }
    }
}
