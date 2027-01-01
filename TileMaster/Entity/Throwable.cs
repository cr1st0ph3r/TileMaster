using Microsoft.Xna.Framework;
using System;
using TileMaster.Helper;
using TileMaster.Model;

namespace TileMaster.Entity
{
    /// <summary>
    /// Something that was thrown, and is gone after a while. It bounces, rolls and falls when there is nothing under it.
    /// The sticky ones stay where they touched something first, until that is gone.
    /// </summary>
    public abstract class Throwable : Entity
    {
        /// <summary>How much of its speed it keeps when it bounces.</summary>
        private const float Bounce = 0.35f;
        /// <summary>It stays on the ground when it falls slower than this, in pixels per second.</summary>
        private const float MinBounceSpeed = 120f;
        /// <summary>What rolling takes from its speed each second.</summary>
        protected virtual float RollingFriction => 350f;

        /// <summary>The item that was thrown.</summary>
        public Item Item { get; }

        /// <summary>Whether its time is over, and it has to be removed.</summary>
        public abstract bool IsSpent { get; }

        /// <summary>Whether it stays on the first surface it touches.</summary>
        protected abstract bool Sticks { get; }

        /// <summary>Whether it hangs from a surface.</summary>
        public bool IsStuck { get; private set; }

        /// <summary>Where the hitbox would be one step further, inside what holds it.</summary>
        private Rectangle _stuckIn;
        private readonly int _size;

        protected override int HitboxWidth => _size;
        protected override int HitboxHeight => _size;
        protected override bool HasHitbox => true;

        /// <param name="center">In world pixels.</param>
        /// <param name="size">Of the hitbox, in pixels.</param>
        protected Throwable(Item item, Vector2 center, Vector2 initialVelocity, int size)
        {
            Item = item;
            Texture = item.Texture;
            _size = size;
            Teleport(center - new Vector2(size / 2f));
            velocity = initialVelocity;
        }

        public Vector2 Center => position + new Vector2(_size / 2f);

        /// <summary>It shines on its own, also underwater.</summary>
        public override LightSource? GetLight() =>
            new LightSource(rectangle.Center.X / Global.TileSize, rectangle.Center.Y / Global.TileSize, Item);

        /// <summary>Called each time something is in its way.</summary>
        protected virtual void OnTouched() { }

        /// <summary>Changes the rotation after a move.</summary>
        protected abstract void Turn(bool isOnGround, float dt);

        public override void Update(GameTime gameTime, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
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
            Turn(isOnGround, dt);
        }

        /// <returns>False if something is in the way.</returns>
        private bool TryMove(Vector2 movement, Map.Map map)
        {
            var next = GetHitboxAt(position + movement);
            if (!IsBlocked(rectangle, next, map))
            {
                position += movement;
                rectangle = next;
                return true;
            }

            OnTouched();
            if (Sticks)
            {
                IsStuck = true;
                _stuckIn = next;
                velocity = Vector2.Zero;
                // Its top points away from the surface
                Rotation = movement.X != 0f ? -Math.Sign(movement.X) * MathHelper.PiOver2 : movement.Y < 0f ? MathHelper.Pi : 0f;
            }
            return false;
        }

        /// <summary>Blocks and closed doors stop it, and platforms when it comes from above. Where the map is not loaded it waits.</summary>
        private bool IsBlocked(Rectangle from, Rectangle to, Map.Map map) =>
            Projectile.IsHittingBlock(to, map, unloaded: true)
            || (to.Bottom > from.Bottom && PlatformHelper.TryFindLanding(this, map, from, to, out _, out _));

        private Rectangle GetHitboxAt(Vector2 position) => new Rectangle((int)position.X, (int)position.Y, _size, _size);
    }
}
