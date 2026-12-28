using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;

namespace TileMaster.Entity
{
    /// <summary>A bomb that was thrown. Its wick burns down from the first time it touches something.</summary>
    public class Bomb : Throwable
    {
        /// <summary>Of the hitbox, in pixels: the ball without the wick.</summary>
        public const int Size = 10;

        /// <summary>The texture has these frames side by side: a long, a medium and a short wick, each with two of sparks. The sparks are in a second row.</summary>
        private const int WickLengths = 3;
        private const int SparkFrames = 2;
        private const float SparkFrameTime = 0.07f;
        /// <summary>The middle of the ball in each frame.</summary>
        private static readonly Vector2 BallCenter = new Vector2(8f, 10f);

        /// <summary>Seconds until it goes off, or null while it has not touched anything.</summary>
        public float? FuseLeft { get; private set; }

        public bool HasGoneOff => FuseLeft <= 0f;

        public override bool IsSpent => HasGoneOff;

        protected override bool Sticks => Item.Explosive.Sticks;

        private float _age;

        /// <param name="item">Its <see cref="Item.Explosive"/> says what it does.</param>
        /// <param name="center">In world pixels.</param>
        public Bomb(Item item, Vector2 center, Vector2 initialVelocity) : base(item, center, initialVelocity, Size) { }

        public override void Update(GameTime gameTime, Map.Map map)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            _age += dt;
            if (FuseLeft != null) FuseLeft -= dt;
            base.Update(gameTime, map);
        }

        /// <summary>Lights the end of the wick.</summary>
        protected override void OnTouched() => FuseLeft ??= Item.Explosive.Fuse;

        /// <summary>It rolls, and ends with the wick up.</summary>
        protected override void Turn(bool isOnGround, float dt)
        {
            if (velocity.X != 0f) Rotation += velocity.X * dt / (Size / 2f);
            else if (isOnGround) Rotation = MathHelper.WrapAngle(Rotation) * Math.Max(0f, 1f - 10f * dt);
        }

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
