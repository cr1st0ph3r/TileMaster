using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Helper;
using TileMaster.Manager;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.Entity
{
    public class Entity
    {
        public Texture2D Texture;
        protected Rectangle rectangle;
        /// <summary>Where the player starts, in world pixels: above the ground in the middle of the map.</summary>
        protected Vector2 position;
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
        public virtual int MaxHealth { get; protected set; }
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

        private Vector2 _previousPosition;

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
        public virtual void Teleport(Vector2 newPosition)
        {
            SetPosition(newPosition);
            RememberPosition();
            DrawOffset = Vector2.Zero;
            _fallTop = null;
            _wasHighUp = false;
        }

        public virtual void Update(GameTime gameTime, Map.Map map)
        {
        }

        /// <summary>
        /// The highest it has been since it last stood somewhere, or null until it stands for the first time after being put
        /// somewhere: the player appears high above the ground, and that must not count as a fall.
        /// </summary>
        private float? _fallTop;

        /// <summary>
        /// Whether the ground has been further below than a jump reaches since it last stood somewhere. When running down a
        /// slope it isn't, although the feet barely touch it all the way down.
        /// </summary>
        private bool _wasHighUp;

        /// <summary>Coming down at least this much, in world pixels, is a fall and not a jump: twice the height of its full jump.</summary>
        public virtual float MinFallHeight => 2f * FullJumpHeight;

        protected float FullJumpHeight => JumpVelocity * JumpVelocity / (2f * Gravity);

        /// <summary>Call after each move, to notice when it lands from a fall. Water breaks falls.</summary>
        /// <param name="isHeld">Whether something holds it in the air, like a rope, which also breaks falls.</param>
        protected void TrackFall(Map.Map map, bool isHeld = false)
        {
            if (isHeld || map.IsUnderwater(rectangle.Center.ToVector2()))
            {
                _fallTop = position.Y;
                _wasHighUp = false;
            }
            else if (!IsOnSolidBlock)
            {
                if (_fallTop is not float top) return;
                _fallTop = System.Math.Min(top, position.Y);
                _wasHighUp = _wasHighUp || IsHighUp(map);
                // The way down along a slope doesn't add to the drop at its end
                if (!_wasHighUp) _fallTop = System.Math.Max(_fallTop.Value, position.Y - FullJumpHeight);
            }
            else if (IsGroundMissing(map))
            {
                // Held in the air until the chunk is loaded. The drop that follows is not a fall
                _fallTop = null;
            }
            else
            {
                float height = position.Y - (_fallTop ?? position.Y);
                bool isFall = _wasHighUp && height >= MinFallHeight;
                _fallTop = position.Y;
                _wasHighUp = false;
                if (isFall) OnFell(height);
            }
        }

        /// <summary>Forgets how far it came down so far, like when it jumps again in the air.</summary>
        protected void BreakFall()
        {
            if (_fallTop != null) _fallTop = position.Y;
            _wasHighUp = false;
        }

        /// <summary>Whether there is nothing to stand on as far below its feet as it can jump.</summary>
        private bool IsHighUp(Map.Map map)
        {
            int lastRow = (int)(rectangle.Bottom + FullJumpHeight) / Global.TileSize;
            for (int y = rectangle.Bottom / Global.TileSize; y <= lastRow; y++)
            {
                for (int x = rectangle.Left / Global.TileSize; x <= (rectangle.Right - 1) / Global.TileSize; x++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile == null || tile.IsOccupied || PlatformHelper.IsPlatform(tile)) return false;
                }
            }
            return true;
        }

        /// <summary>Whether any of the tiles under its feet is in a chunk that is not loaded.</summary>
        private bool IsGroundMissing(Map.Map map)
        {
            int row = rectangle.Bottom / Global.TileSize;
            if (row >= map.TilesHigh) return false;
            int left = System.Math.Max(0, rectangle.Left / Global.TileSize);
            int right = System.Math.Min(map.TilesWide - 1, (rectangle.Right - 1) / Global.TileSize);
            return map.GetTileAt(left, row) == null || map.GetTileAt(right, row) == null;
        }

        /// <summary>Called when it lands from a fall.</summary>
        /// <param name="height">How far it came down from the highest point, in world pixels. At least <see cref="MinFallHeight"/>.</param>
        protected virtual void OnFell(float height)
        {
        }

        // checks whether 'rect' overlaps any occupied tile in the map.
        // If a collision is found, returns true and outputs the tile coordinates (tileX, tileY) of the first colliding tile.
        internal bool IsRectCollidingWithMap(Rectangle rect, Map.Map map, out int tileX, out int tileY, bool findRightmost = false, bool findBottommost = false,
            System.Func<int, int, bool> ignoresTile = null)
        {
            tileX = -1;
            tileY = -1;

            int leftTile = rect.Left / Global.TileSize;
            int rightTile = (rect.Right - 1) / Global.TileSize;
            int topTile = rect.Top / Global.TileSize;
            int bottomTile = (rect.Bottom - 1) / Global.TileSize;

            // clamp tile coordinates to map bounds
            leftTile = MathHelper.Clamp(leftTile, 0, map.TilesWide - 1);
            rightTile = MathHelper.Clamp(rightTile, 0, map.TilesWide - 1);
            topTile = MathHelper.Clamp(topTile, 0, map.TilesHigh - 1);
            bottomTile = MathHelper.Clamp(bottomTile, 0, map.TilesHigh - 1);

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
                    if (tile != null && tile.IsOccupied && (ignoresTile == null || !ignoresTile(x, y)))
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

        /// <summary>Whether the held item is one that lights the way, also while water has put it out.</summary>
        // Those that only light while they work, like a furnace, or while they are worn, or are too large to carry, like a light post, do nothing in a hand
        protected bool IsCarryingLight => HeldItem is { IsLightSource: true, LightsOnlyWhenActive: false, EquipmentType: null, Width: 1, Height: 1 };

        /// <summary>Whether a light in its hand would be under water. See <see cref="UpdateHeldLight"/>.</summary>
        private bool _isHandUnderwater;

        /// <summary>Whether water has put out the light in its hand.</summary>
        public bool IsHeldLightOut => _isHandUnderwater && IsCarryingLight && HeldItem.GoesOutUnderwater;

        /// <summary>Call in each step, to notice when the light in its hand goes into the water or comes out.</summary>
        protected void UpdateHeldLight(Map.Map map) => _isHandUnderwater = map.PutsOutFire(LightPosition);

        /// <summary>The light of the held item, or null when it gives none.</summary>
        public virtual LightSource? GetLight() => IsCarryingLight && !IsHeldLightOut ? CreateLight(HeldItem) : null;

        /// <summary>What it wears. Light sources among it light the way, whatever is in its hand.</summary>
        protected virtual IEnumerable<Item> WornItems => Enumerable.Empty<Item>();

        /// <summary>The lights of the held item, of the worn ones and of the status effects.</summary>
        public virtual IEnumerable<LightSource> GetLights()
        {
            if (GetLight() is LightSource held) yield return held;
            foreach (var item in WornItems)
            {
                if (item.IsLightSource) yield return CreateLight(item);
            }
            foreach (var effect in EffectRules)
            {
                if (effect.Light != null) yield return CreateLight(effect.Light);
            }
        }

        // At head height inside the hitbox, not at the hand: the hand reaches into walls, and would light their other side
        private Point LightPosition => new Point(rectangle.Center.X, rectangle.Top + rectangle.Height / 5);

        protected LightSource CreateLight(Item item) =>
            new LightSource(LightPosition.X / Global.TileSize, LightPosition.Y / Global.TileSize, item);

        public void UpdateGridPosition(Map.Map map)
        {
            // update grid indices to reflect new position
            GridX = (int)((position.X + (rectangle.Width / 2)) / Global.TileSize);
            // make GridY reflect the tile row containing the entity's feet (bottom-most pixel)
            GridY = (int)((position.Y + rectangle.Height - 1) / Global.TileSize);

            int newChunkX = GridX / Global.ChunkSize;
            int newChunkY = GridY / Global.ChunkSize;
            OnChunk = (1 + ((newChunkY * map.ChunksPerRow) + newChunkX));
            OnBlock = (GridY * map.TilesWide) + GridX;
            SteppingOn = OnBlock + map.TilesWide;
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

        public void CheckBoundaries(Map.Map map)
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
            if (position.Y > ((map.TilesHigh - 2/*why 2? beats me*/) * Global.TileSize))
            {
                position.Y = (((map.TilesHigh - 2) * Global.TileSize) - 10);
            }
        }

        /// <summary>Health lost with each burn while touching lava.</summary>
        public const int LavaDamage = 20;

        /// <summary>Whether tiles that hurt when touched, like cactus, do nothing to it. Lava still burns it.</summary>
        protected virtual bool IsImmuneToContactDamage => false;

        /// <summary>Whether lava does nothing to it.</summary>
        protected virtual bool IsImmuneToLava => false;

        /// <summary>What it loses for where it is: burnt by lava, or hurt by tiles like cactus. 0 if nothing hurts.</summary>
        protected int GetDamageFromTiles(Map.Map map) =>
            IsBurntByLava(map) ? LavaDamage
            : IsImmuneToContactDamage ? 0
            : map.GetContactDamage(GetRectangle());

        private bool IsBurntByLava(Map.Map map) => !IsImmuneToLava && map.IsTouchingLava(GetRectangle());

        /// <summary>Seconds that it goes on burning after it leaves the lava.</summary>
        public const float LavaBurnSeconds = 3f;

        /// <summary>Seconds between the losses of health from status effects.</summary>
        private const float EffectDamageInterval = 1f;

        // The first loss comes after half the interval, so the last one is never cut off by the end of the effect
        private float _effectDamageTimer = EffectDamageInterval / 2f;

        private readonly Dictionary<StatusEffect, float> _effects = new Dictionary<StatusEffect, float>();

        /// <summary>Its status effects, with the seconds left of each. They are not saved.</summary>
        public IReadOnlyDictionary<StatusEffect, float> Effects => _effects;

        protected IEnumerable<StatusEffectRules> EffectRules => _effects.Keys.Select(StatusEffectRules.For);

        /// <summary>Light with the colors that its status effects give it, like the blue of the cold.</summary>
        protected Color ApplyTint(Color light) => EffectRules.Aggregate(light, (color, effect) => new Color(color.ToVector4() * effect.Tint.ToVector4()));

        /// <summary>Whether water or rain puts out its flames, and keeps it from catching fire.</summary>
        public bool IsTooWetToBurn(Map.Map map) =>
            map.PutsOutFire(rectangle.Center) || map.IsRainedOn(new Point(rectangle.Center.X, rectangle.Top));

        /// <summary>Those of its status effects that are fires.</summary>
        public IEnumerable<StatusEffect> Fires => _effects.Keys.Where(effect => StatusEffectRules.For(effect).IsFire);

        /// <summary>Whether it has any kind of fire on it.</summary>
        public bool IsBurning => Fires.Any();

        /// <summary>Gives it a status effect. One it already has starts over, but never gets shorter.</summary>
        public virtual void AddEffect(StatusEffect effect, float seconds)
        {
            _effects[effect] = System.Math.Max(seconds, _effects.GetValueOrDefault(effect));
        }

        protected void ClearEffects() => _effects.Clear();

        protected void RemoveEffect(StatusEffect effect) => _effects.Remove(effect);

        /// <summary>Call in each step: ends the effects whose time is over, sets it on fire in lava, and hurts it for those that do.</summary>
        protected void UpdateEffects(float dt, Map.Map map)
        {
            foreach (var effect in _effects.Keys.ToList())
            {
                _effects[effect] -= dt;
                if (_effects[effect] <= 0) _effects.Remove(effect);
            }

            bool isInLava = IsBurntByLava(map);
            if ((IsBurning || isInLava) && IsTooWetToBurn(map))
            {
                foreach (var fire in Fires.ToList()) _effects.Remove(fire);
            }
            // Starts over all the time, so it only runs out once it is out of the lava
            else if (isInLava) AddEffect(StatusEffect.Burning, LavaBurnSeconds);

            // The lava itself already hurts, and much more
            int damage = isInLava ? 0 : EffectRules.Sum(effect => effect.DamagePerSecond);
            // Of what can kill, and of what stops before
            int deadly = isInLava ? 0 : EffectRules.Sum(effect => effect.LeavesAlive ? 0 : effect.DamagePerSecond);
            if (damage == 0)
            {
                _effectDamageTimer = EffectDamageInterval / 2f;
                return;
            }
            _effectDamageTimer -= dt;
            if (_effectDamageTimer > 0) return;
            _effectDamageTimer += EffectDamageInterval;
            damage = System.Math.Max(deadly, System.Math.Min(damage, Health - 1));
            // Armor doesn't help
            if (Health > 0 && damage > 0) HurtByEffects(damage + Defense);
        }

        /// <summary>Takes the damage of its status effects.</summary>
        protected virtual void HurtByEffects(int damage)
        {
        }

        /// <summary>Raised each time it loses health, with how much.</summary>
        public event System.Action<Entity, int> Damaged;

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
                Damaged?.Invoke(this, actualDamage);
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
