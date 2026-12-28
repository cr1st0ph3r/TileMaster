using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using TileMaster.Helper;
using TileMaster.Model;

namespace TileMaster.Entity
{
    /// <summary>
    /// A bomb that was thrown. Its wick burns down from the first time it touches something. The common one bounces, rolls
    /// and falls when there is nothing under it; the sticky one stays where it touched, until that is gone.
    /// </summary>
    public class Bomb : Entity
    {
        /// <summary>Of the hitbox, in pixels: the ball without the wick.</summary>
        public const int Size = 10;

        /// <summary>How much of its speed it keeps when it bounces.</summary>
        private const float Bounce = 0.35f;
        /// <summary>It stays on the ground when it falls slower than this, in pixels per second.</summary>
        private const float MinBounceSpeed = 120f;
        /// <summary>What rolling takes from its speed each second.</summary>
        private const float RollingFriction = 350f;

        /// <summary>The texture has these frames side by side: a long, a medium and a short wick, each with two of sparks. The sparks are in a second row.</summary>
        private const int WickLengths = 3;
        private const int SparkFrames = 2;
        private const float SparkFrameTime = 0.07f;
        /// <summary>The middle of the ball in each frame.</summary>
        private static readonly Vector2 BallCenter = new Vector2(8f, 10f);

        /// <summary>The bomb. Its <see cref="Item.Explosive"/> says what it does.</summary>
        public Item Item { get; }

        /// <summary>Seconds until it goes off, or null while it has not touched anything.</summary>
        public float? FuseLeft { get; private set; }

        public bool HasGoneOff => FuseLeft <= 0f;

        /// <summary>Whether it hangs from a surface.</summary>
        public bool IsStuck { get; private set; }

        private float _age;
        /// <summary>Where the hitbox would be one step further, inside what holds it.</summary>
        private Rectangle _stuckIn;

        protected override int HitboxWidth => Size;
        protected override int HitboxHeight => Size;
        protected override bool HasHitbox => true;

        /// <param name="center">In world pixels.</param>
        public Bomb(Item item, Vector2 center, Vector2 initialVelocity)
        {
            Item = item;
            Texture = item.Texture;
            Teleport(center - new Vector2(Size / 2f));
            velocity = initialVelocity;
        }

        public Vector2 Center => position + new Vector2(Size / 2f);

        /// <summary>The light of the wick.</summary>
        public override LightSource? GetLight() =>
            new LightSource(rectangle.Center.X / Global.TileSize, rectangle.Center.Y / Global.TileSize, Item);

        public override void Update(GameTime gameTime, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _age += dt;
            if (FuseLeft != null) FuseLeft -= dt;

            if (IsStuck)
            {
                if (IsBlocked(rectangle, _stuckIn, map)) return;
                IsStuck = false; // what held it is gone
            }

            velocity.Y = Math.Min(velocity.Y + Gravity * dt, MaxFallSpeed);
            Move(velocity * dt, dt, map);
            CheckBoundaries(map);
            rectangle = GetHitboxAt(position);
        }

        /// <summary>One pixel at a time, to stop right at what it touches first.</summary>
        private void Move(Vector2 movement, float dt, Map.Map map)
        {
            int steps = Math.Max(1, (int)MathF.Ceiling(movement.Length()));
            Vector2 step = movement / steps;
            bool isOnGround = false;
            for (int i = 0; i < steps; i++)
            {
                if (step.X != 0f && !TryMove(new Vector2(step.X, 0f), map))
                {
                    if (IsStuck) return;
                    velocity.X *= -Bounce;
                    step.X = 0f;
                }
                if (step.Y != 0f && !TryMove(new Vector2(0f, step.Y), map))
                {
                    if (IsStuck) return;
                    isOnGround = step.Y > 0f;
                    velocity.Y = Math.Abs(velocity.Y) > MinBounceSpeed ? -velocity.Y * Bounce : 0f;
                    step.Y = 0f;
                }
            }

            if (isOnGround) velocity.X -= Math.Sign(velocity.X) * Math.Min(Math.Abs(velocity.X), RollingFriction * dt);
            // It rolls, and ends with the wick up
            if (velocity.X != 0f) Rotation += velocity.X * dt / (Size / 2f);
            else if (isOnGround) Rotation = MathHelper.WrapAngle(Rotation) * Math.Max(0f, 1f - 10f * dt);
        }

        /// <returns>False if something is in the way, which lights the end of the wick.</returns>
        private bool TryMove(Vector2 movement, Map.Map map)
        {
            var next = GetHitboxAt(position + movement);
            if (!IsBlocked(rectangle, next, map))
            {
                position += movement;
                rectangle = next;
                return true;
            }

            FuseLeft ??= Item.Explosive.Fuse;
            if (Item.Explosive.Sticks)
            {
                IsStuck = true;
                _stuckIn = next;
                velocity = Vector2.Zero;
                // The wick points away from the surface
                Rotation = movement.X != 0f ? -Math.Sign(movement.X) * MathHelper.PiOver2 : movement.Y < 0f ? MathHelper.Pi : 0f;
            }
            return false;
        }

        /// <summary>Blocks and closed doors stop it, and platforms when it comes from above. Where the map is not loaded it waits.</summary>
        private bool IsBlocked(Rectangle from, Rectangle to, Map.Map map) =>
            Projectile.IsHittingBlock(to, map, unloaded: true)
            || (to.Bottom > from.Bottom && PlatformHelper.TryFindLanding(this, map, from, to, out _, out _));

        private static Rectangle GetHitboxAt(Vector2 position) => new Rectangle((int)position.X, (int)position.Y, Size, Size);

        /// <summary>Which frame of the texture shows the wick: shorter as the time runs out, with sparks that flicker.</summary>
        public int GetFrame()
        {
            float burnt = FuseLeft is float left ? 1f - left / Item.Explosive.Fuse : 0f;
            int length = MathHelper.Clamp((int)(burnt * WickLengths), 0, WickLengths - 1);
            return length * SparkFrames + (int)(_age / SparkFrameTime) % SparkFrames;
        }

        public override void Draw(SpriteBatch spriteBatch, Color light)
        {
            if (Texture == null) return;

            int width = Texture.Width / (WickLengths * SparkFrames);
            int height = Texture.Height / 2;
            var frame = new Rectangle(GetFrame() * width, 0, width, height);
            var place = DrawPosition + new Vector2(Size / 2f);
            spriteBatch.Draw(Texture, place, frame, light, Rotation, BallCenter, 1f, SpriteEffects.None, 0f);
            // The sparks glow on their own
            frame.Y = height;
            spriteBatch.Draw(Texture, place, frame, Color.White, Rotation, BallCenter, 1f, SpriteEffects.None, 0f);
        }
    }
}
