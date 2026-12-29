using Microsoft.Xna.Framework;

namespace TileMaster.Misc
{
    public class DamageNumber
    {
        public Vector2 Position { get; set; }
        public string Text { get; set; }
        public Color Color { get; set; }
        public float Alpha { get; set; } = 1.0f;
        public Vector2 Velocity { get; set; }
        public float LifeTime { get; set; } // in seconds
        public float MaxLifeTime { get; private set; }
        /// <summary>Whether it moves up to make room for newer labels, instead of being drawn under them.</summary>
        public bool IsLabel { get; set; }
        /// <summary>The item that the label is about, or null if it is about something else.</summary>
        public string ItemName { get; set; }
        /// <summary>How many of the item the label counts.</summary>
        public int Quantity { get; set; }

        public DamageNumber(Vector2 position, string text, Color color, float lifeTime)
        {
            Position = position;
            Text = text;
            Color = color;
            LifeTime = lifeTime;
            MaxLifeTime = lifeTime;
            Velocity = new Vector2(0, -40f); // Float upwards slowly
        }

        public void Update(GameTime gameTime)
        {
            float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Position += Velocity * dt;
            LifeTime -= dt;
            
            // Fade out as lifetime decreases
            Alpha = MathHelper.Clamp(LifeTime / MaxLifeTime, 0, 1);
        }
    }
}
