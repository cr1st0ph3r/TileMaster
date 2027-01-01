using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using TileMaster.Model;

namespace TileMaster.Entity
{
    /// <summary>The boulder of a trap. It falls, rolls away from where it lands and crumbles when it gets slow.</summary>
    public class Boulder : Throwable
    {
        /// <summary>Of the hitbox, in pixels. It needs a way two blocks wide.</summary>
        public const int Size = 26;
        /// <summary>How fast it starts to roll, in pixels per second.</summary>
        private const float RollSpeed = 260f;
        /// <summary>It crumbles when it rolls slower than this.</summary>
        private const float MinRollSpeed = 40f;
        /// <summary>It crumbles after this many seconds in any case.</summary>
        private const float MaxAge = 10f;
        /// <summary>Where it can hang under its trap, sideways from the middle, in pixels. Those at the sides use the way at the left or the right.</summary>
        private static readonly int[] Offsets = { 0, -(Size - Global.TileSize) / 2, (Size - Global.TileSize) / 2 };

        private readonly int _direction;
        private readonly HashSet<Entity> _hit = new HashSet<Entity>();
        private float _age;
        private bool _hasLanded;

        /// <param name="center">In world pixels, see <see cref="FindStart"/>.</param>
        /// <param name="direction">Where it rolls: -1 to the left, 1 to the right.</param>
        public Boulder(Item item, Vector2 center, int direction) : base(item, center, Vector2.Zero, Size)
        {
            _direction = direction;
        }

        protected override bool Sticks => false;

        protected override float RollingFriction => 120f;

        public override bool IsSpent => _age >= MaxAge || (_hasLanded && Math.Abs(velocity.X) < MinRollSpeed);

        public override LightSource? GetLight() => null;

        /// <summary>The middle of a boulder right under a trap, in world pixels, or null if there is no room for it.</summary>
        public static Vector2? FindStart(Map.Map map, Point trap)
        {
            foreach (int offset in Offsets)
            {
                var center = new Vector2((trap.X + 0.5f) * Global.TileSize + offset, (trap.Y + 1) * Global.TileSize + Size / 2f);
                var body = new Rectangle((int)center.X - Size / 2, (int)center.Y - Size / 2, Size, Size);
                if (!Projectile.IsHittingBlock(body, map, unloaded: true)) return center;
            }
            return null;
        }

        /// <summary>Whether it touches someone now that it didn't touch before. It hurts everyone only once.</summary>
        public bool TryHit(Entity entity) => entity.Health > 0 && rectangle.Intersects(entity.GetRectangle()) && _hit.Add(entity);

        public override void Update(GameTime gameTime, Map.Map map)
        {
            _age += (float)gameTime.ElapsedGameTime.TotalSeconds;
            base.Update(gameTime, map);
            // What falls has speed after each step, unless the ground took it
            if (_hasLanded || velocity.Y > 0f) return;
            _hasLanded = true;
            velocity.X = _direction * RollSpeed;
        }

        protected override void Turn(bool isOnGround, float dt) => Rotation += velocity.X * dt / (Size / 2f);

        public override void Draw(SpriteBatch spriteBatch, Color light)
        {
            if (Texture == null) return;
            var middle = new Vector2(Texture.Width, Texture.Height) / 2f;
            spriteBatch.Draw(Texture, DrawPosition + new Vector2(Size / 2f), null, light, Rotation, middle, 1f, SpriteEffects.None, 0f);
        }
    }
}
