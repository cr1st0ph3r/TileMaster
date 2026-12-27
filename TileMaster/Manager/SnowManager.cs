using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace TileMaster.Manager
{
    /// <summary>
    /// The flakes of snow on screen, which fall in the tundra forest when it rains elsewhere. Like the rain
    /// (<see cref="RainManager"/>), they stop at blocks and water and are only for show.
    /// </summary>
    public class SnowManager
    {
        /// <summary>Flakes for every square pixel, when it snows at its hardest.</summary>
        private const float Density = 1f / 3000f;

        // Downwards. The bigger flakes are faster, as if they were closer
        private const float MinSpeed = 60f;
        private const float MaxSpeed = 130f;
        private const int MinSize = 2;
        private const int MaxSize = 4;

        /// <summary>How far each flake sways to the sides of its way down, in pixels.</summary>
        private const float Sway = 4f;

        /// <summary>How much of the light of the sky the flakes take. See the one of the rain.</summary>
        private const float LightEffect = 0.5f;

        /// <param name="Position">In world pixels.</param>
        /// <param name="Velocity">In pixels per second.</param>
        /// <param name="Phase">Where in its sway it is, in radians, so that they don't all move together.</param>
        public readonly record struct Flake(Vector2 Position, Vector2 Velocity, int Size, float Phase);

        private readonly Map.Map map;
        private readonly Random random;
        private readonly List<Flake> flakes = new List<Flake>();
        /// <summary>The area that already has flakes, or empty when it wasn't snowing.</summary>
        private Rectangle filledArea;
        /// <summary>Part of a flake left over from the last frame.</summary>
        private float pending;
        private float windTime;
        private Texture2D pixel;

        public SnowManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
            windTime = this.random.Next(1000);
        }

        public IReadOnlyList<Flake> Flakes => flakes;

        /// <param name="visibleArea">The area on screen, in world pixels.</param>
        /// <param name="amount">How hard it snows, from 0 to 1.</param>
        public void Update(GameTime gameTime, Rectangle visibleArea, float amount)
        {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Slanted flakes come in from the sides too
            Rectangle area = visibleArea;
            area.Inflate((int)(visibleArea.Height * MathF.Tan(RainManager.MaxAngle)), 2 * Global.TileSize);

            int kept = 0;
            for (int i = 0; i < flakes.Count; i++)
            {
                var flake = flakes[i];
                Vector2 position = flake.Position;
                if (RainManager.TryFall(map, ref position, flake.Velocity * seconds) && area.Contains(position)) flakes[kept++] = flake with { Position = position };
            }
            flakes.RemoveRange(kept, flakes.Count - kept);

            if (amount <= 0f)
            {
                filledArea = Rectangle.Empty;
                return;
            }

            windTime += seconds;

            // Flakes take many seconds to cross the screen, so what the camera has just reached can't wait for those from the top
            if (area != filledArea)
            {
                int count = (int)((float)area.Width * area.Height * Density * amount + random.NextSingle());
                for (int i = 0; i < count; i++)
                {
                    var position = new Vector2(random.Next(area.Left, area.Right), random.Next(area.Top, area.Bottom));
                    if (!filledArea.Contains(position)) TryAdd(position);
                }
                filledArea = area;
            }

            pending += area.Width * Density * (MinSpeed + MaxSpeed) / 2f * amount * seconds;
            for (; pending >= 1f; pending--) TryAdd(new Vector2(random.Next(area.Left, area.Right), area.Top));
        }

        private void TryAdd(Vector2 position)
        {
            // Without moving, it only tells whether the place is free
            if (!RainManager.TryFall(map, ref position, Vector2.Zero) || !RainManager.IsUnderOpenSky(map, position)) return;

            float wind = RainManager.MaxWindAngle * MathF.Sin(windTime * 0.07f) * MathF.Cos(windTime * 0.023f);
            float angle = wind + (random.NextSingle() * 2f - 1f) * RainManager.AngleVariation;
            float closeness = random.NextSingle();
            float speed = MathHelper.Lerp(MinSpeed, MaxSpeed, closeness);
            int size = (int)MathF.Round(MathHelper.Lerp(MinSize, MaxSize, closeness));
            flakes.Add(new Flake(position, new Vector2(MathF.Tan(angle), 1f) * speed, size, random.NextSingle() * MathHelper.TwoPi));
        }

        /// <param name="sunlight">Colour of the light coming from the sky.</param>
        public void Draw(SpriteBatch spriteBatch, Color sunlight)
        {
            if (flakes.Count == 0) return;
            if (pixel == null)
            {
                pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                pixel.SetData(new[] { Color.White });
            }

            Color color = new Color(Vector3.Lerp(Vector3.One, sunlight.ToVector3(), LightEffect)) * 0.9f;
            foreach (var flake in flakes)
            {
                var sway = new Vector2(MathF.Sin(flake.Position.Y * 0.03f + flake.Phase) * Sway, 0f);
                spriteBatch.Draw(pixel, flake.Position + sway, null, color, 0f, new Vector2(0.5f, 1f), flake.Size, SpriteEffects.None, 0f);
            }
        }
    }
}
