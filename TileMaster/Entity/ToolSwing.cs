using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using TileMaster.Entity.Enums;

namespace TileMaster.Entity
{
    /// <summary>
    /// The "up to down" swing of a held item, for tools and melee weapons. Any item with a <see cref="Item.SwingTime"/> can use it.
    /// The item texture must point to the top-left, with the handle at the bottom-right.
    /// </summary>
    public class ToolSwing
    {
        // Direction of the arm in radians when facing right: 0 is forwards, negative is up
        public const float StartAngle = -2.0f; // raised, slightly behind the head
        public const float EndAngle = 0.8f;    // down, in front of the legs

        // Direction the textures point to: the arm to the right, the items to the top-left
        private const float ItemTextureAngle = -MathHelper.Pi * 0.75f;
        // Where the item is held, as a fraction of its texture size
        private const float GripFraction = 0.85f;
        // In pixels of the arm texture
        private static readonly Vector2 ArmShoulder = new Vector2(2.5f, 3f);
        private const float HandDistance = 9f;
        // Direction of the arm while it carries a light: forwards and slightly down
        private const float CarryAngle = 0.15f;
        // Direction of the arm and the rod while the fishing line is out: forwards and up
        private const float RodAngle = -0.5f;

        // Hits are checked every few pixels along the arm and the item, and every few degrees since the last update
        private const float HitStep = 2f;
        private const float HitAngleStep = 0.08f;
        // Half the thickness of the item, in pixels
        private const int HitMargin = 2;

        private float _previousAngle;
        private readonly HashSet<Entity> _hitEntities = new HashSet<Entity>();

        private float _elapsed;
        /// <summary>Whether it is a pull, see <see cref="Pull"/>, and the angle it began at.</summary>
        private bool _isPull;
        private float _pullFrom;
        private const float PullSeconds = 0.4f;
        private float _duration;

        // A use during the swing asks for another one, but only counts while it is recent:
        // tools can be used several times per swing, and a single click must not swing twice
        private Item _nextItem;
        private Enchantment? _nextEnchantment;
        private bool _nextFacingLeft;
        private float _nextTimer;

        /// <summary>Raised at the start of each swing, with the item. Not by the uses that only ask for another swing.</summary>
        public event Action<Item> Started;

        public Item Item { get; private set; }
        /// <summary>That of the item when it was used, or null.</summary>
        public Enchantment? Enchantment { get; private set; }
        public bool FacingLeft { get; private set; }
        public bool IsActive => Item != null;

        /// <summary>From 0 (raised) to 1 (down).</summary>
        public float Progress => IsActive ? _elapsed / _duration : 0f;

        /// <summary>Direction of the arm when facing right. Speeds up and slows down smoothly.</summary>
        public float Angle => _isPull ? GetPullAngle() : MathHelper.SmoothStep(StartAngle, EndAngle, Progress);

        /// <summary>Quickly up, and slower back to where the rod is held.</summary>
        private float GetPullAngle()
        {
            float raised = MathF.Sin(MathF.PI * MathF.Pow(Progress, 0.6f));
            return MathHelper.Lerp(MathHelper.Lerp(_pullFrom, RodAngle, Progress), StartAngle, raised);
        }

        /// <summary>From the shoulder to the tip of the item, in pixels.</summary>
        public float Reach => GetReach(Item);

        private static float GetReach(Item item) => HandDistance + (item?.Texture == null ? 0f
            : new Vector2(item.Texture.Width, item.Texture.Height).Length() * GripFraction);

        /// <summary>From the shoulder to the tip of the item that is swung, in pixels.</summary>
        public Vector2 GetTip() => GetDirection(Angle, FacingLeft) * Reach;

        /// <summary>From the shoulder to the tip of an item held with <see cref="DrawHeld"/>, in pixels.</summary>
        public static Vector2 GetHeldTip(Item item, bool facingLeft) => GetDirection(RodAngle, facingLeft) * GetReach(item);

        /// <summary>
        /// Whether the item touched the entity since the last update, for the first time in this swing. Walls stop the item.
        /// </summary>
        /// <param name="shoulder">Where the arm starts, in world pixels.</param>
        public bool TryHit(Entity entity, Vector2 shoulder, Map.Map map)
        {
            if (!IsActive || _hitEntities.Contains(entity)) return false;

            Rectangle bounds = entity.GetRectangle();
            bounds.Inflate(HitMargin, HitMargin);

            // The whole arc since the last update: at low frame rates the item could jump over small mobs
            float angle = Angle;
            int steps = Math.Max(1, (int)MathF.Ceiling((angle - _previousAngle) / HitAngleStep));
            for (int i = 1; i <= steps; i++)
            {
                if (!Touches(bounds, shoulder, MathHelper.Lerp(_previousAngle, angle, (float)i / steps), map)) continue;

                _hitEntities.Add(entity);
                return true;
            }
            return false;
        }

        private bool Touches(Rectangle bounds, Vector2 shoulder, float angle, Map.Map map)
        {
            var direction = new Vector2(MathF.Cos(angle) * (FacingLeft ? -1f : 1f), MathF.Sin(angle));
            float reach = Reach;
            for (float distance = 0f; distance <= reach; distance += HitStep)
            {
                Vector2 point = shoulder + direction * distance;
                // Slopes are only half filled, so they don't stop the item
                var tile = map.GetTileAt((int)(point.X / Global.TileSize), (int)(point.Y / Global.TileSize));
                if (tile != null && tile.IsOccupied && !tile.IsSlope) return false;
                if (bounds.Contains(point)) return true;
            }
            return false;
        }

        /// <summary>Called on every use of the item. A swing in progress is finished first.</summary>
        public void Use(Item item, bool facingLeft, Enchantment? enchantment = null)
        {
            if (item == null || item.SwingTime <= 0) return;

            if (IsActive && !_isPull && _elapsed < _duration)
            {
                _nextItem = item;
                _nextEnchantment = enchantment;
                _nextFacingLeft = facingLeft;
                _nextTimer = item.UseTime / 1000f;
                return;
            }

            Start(item, facingLeft, enchantment);
        }

        /// <summary>Pulls a fishing rod up, from where it is, and lets it down again. Doesn't wait for the end of a swing.</summary>
        public void Pull(Item item, bool facingLeft)
        {
            float from = IsActive ? Angle : RodAngle;
            Start(item, facingLeft, null);
            _isPull = true;
            _pullFrom = _previousAngle = from;
            _duration = PullSeconds;
        }

        public void Cancel()
        {
            Item = null;
            _nextItem = null;
        }

        public void Update(float dt)
        {
            if (!IsActive) return;

            // The last pose is kept until the next update, so there is no gap between swings while the button is held
            if (_elapsed >= _duration)
            {
                if (_nextItem != null)
                    Start(_nextItem, _nextFacingLeft, _nextEnchantment);
                else
                    Cancel();
                return;
            }

            _previousAngle = Angle;
            _elapsed = Math.Min(_duration, _elapsed + dt);
            _nextTimer -= dt;
            if (_nextTimer <= 0f) _nextItem = null;
        }

        private void Start(Item item, bool facingLeft, Enchantment? enchantment)
        {
            Item = item;
            Enchantment = enchantment;
            FacingLeft = facingLeft;
            _elapsed = 0f;
            _isPull = false;
            _previousAngle = StartAngle;
            _hitEntities.Clear();
            _duration = item.SwingTime / 1000f;
            _nextItem = null;
            Started?.Invoke(item);
        }

        /// <param name="shoulder">Where the arm starts, in world pixels.</param>
        /// <param name="alpha">How far between the last two updates it is drawn, see <see cref="Helper.FixedStepClock.Alpha"/>.</param>
        public void Draw(SpriteBatch spriteBatch, Texture2D arm, Vector2 shoulder, Color light, float alpha)
        {
            if (!IsActive) return;

            float angle = MathHelper.Lerp(_previousAngle, Angle, alpha);
            DrawAt(spriteBatch, arm, Item, angle, shoulder, FacingLeft, light);
        }

        /// <summary>Draws an item held still in front of the body and up, like a fishing rod whose line is out.</summary>
        /// <param name="shoulder">Where the arm starts, in world pixels.</param>
        public static void DrawHeld(SpriteBatch spriteBatch, Texture2D arm, Item item, Vector2 shoulder, bool facingLeft, Color light) =>
            DrawAt(spriteBatch, arm, item, RodAngle, shoulder, facingLeft, light);

        private static void DrawAt(SpriteBatch spriteBatch, Texture2D arm, Item item, float angle, Vector2 shoulder, bool facingLeft, Color light)
        {
            // The hand covers the handle
            if (item.Texture != null)
            {
                var grip = new Vector2(item.Texture.Width, item.Texture.Height) * GripFraction;
                DrawPart(spriteBatch, item.Texture, shoulder + GetHand(angle, facingLeft), angle - ItemTextureAngle, grip, facingLeft, light);
            }
            if (arm != null)
                DrawPart(spriteBatch, arm, shoulder, angle, ArmShoulder, facingLeft, light);
        }

        /// <summary>Draws a light held upright in front of the body, without swinging it.</summary>
        /// <param name="shoulder">Where the arm starts, in world pixels.</param>
        public static void DrawCarried(SpriteBatch spriteBatch, Texture2D arm, Item item, bool isOut, Vector2 shoulder, bool facingLeft, Color light, Color itemColor)
        {
            // The hand covers the handle
            if (item.GetTexture(isOut) is Texture2D texture)
                DrawPart(spriteBatch, texture, shoulder + GetHand(CarryAngle, facingLeft), 0f, new Vector2(item.GripX, item.GripY), facingLeft, itemColor);
            if (arm != null)
                DrawPart(spriteBatch, arm, shoulder, CarryAngle, ArmShoulder, facingLeft, light);
        }

        /// <summary>From the shoulder to the hand, in pixels.</summary>
        private static Vector2 GetHand(float angle, bool facingLeft) => GetDirection(angle, facingLeft) * HandDistance;

        private static Vector2 GetDirection(float angle, bool facingLeft) => new Vector2(MathF.Cos(angle) * (facingLeft ? -1f : 1f), MathF.Sin(angle));

        private static void DrawPart(SpriteBatch spriteBatch, Texture2D texture, Vector2 position, float rotation, Vector2 origin, bool facingLeft, Color light)
        {
            var effects = SpriteEffects.None;
            if (facingLeft)
            {
                // Mirrored: the texture is flipped around its origin and turns the other way
                effects = SpriteEffects.FlipHorizontally;
                rotation = -rotation;
                origin.X = texture.Width - origin.X;
            }
            spriteBatch.Draw(texture, position, null, light, rotation, origin, 1f, effects, 0f);
        }
    }
}
