using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace TileMaster.Entity
{
    /// <summary>A glowstick that was thrown. It shines from then on, also underwater, and disappears when its time is over.</summary>
    public class Glowstick : Throwable
    {
        /// <summary>Of the hitbox, in pixels: as thick as the stick, so it lies flat on the ground and on walls.</summary>
        public const int Size = 4;

        /// <summary>Pixels it flies while it turns by one radian.</summary>
        private const float TumbleDistance = 30f;

        /// <summary>Seconds until it disappears.</summary>
        public float TimeLeft { get; private set; }

        public override bool IsSpent => TimeLeft <= 0f;

        protected override bool Sticks => Item.Glow.Sticks;

        /// <param name="item">Its <see cref="Item.Glow"/> says how long it lasts.</param>
        /// <param name="center">In world pixels.</param>
        public Glowstick(Item item, Vector2 center, Vector2 initialVelocity) : base(item, center, initialVelocity, Size)
        {
            TimeLeft = item.Glow.Seconds;
        }

        public override void Update(GameTime gameTime, Map.Map map)
        {
            TimeLeft -= (float)gameTime.ElapsedGameTime.TotalSeconds;
            base.Update(gameTime, map);
        }

        /// <summary>It tumbles through the air and lies down on the ground, on whichever side is closer.</summary>
        protected override void Turn(bool isOnGround, float dt)
        {
            if (isOnGround) Rotation = MathF.IEEERemainder(Rotation, MathHelper.Pi) * Math.Max(0f, 1f - 10f * dt);
            else Rotation += velocity.X * dt / TumbleDistance;
        }

        public override void Draw(SpriteBatch spriteBatch, Color light)
        {
            if (Texture == null) return;

            // It glows on its own
            var middle = new Vector2(Texture.Width, Texture.Height) / 2f;
            spriteBatch.Draw(Texture, DrawPosition + new Vector2(Size / 2f), null, Color.White, Rotation, middle, 1f, SpriteEffects.None, 0f);
        }
    }
}
