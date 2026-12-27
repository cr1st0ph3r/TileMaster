using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;

namespace TileMaster.Manager
{
    /// <summary>
    /// The drops of rain on screen. They fall from the top of it, slanted by a wind that keeps changing, until they
    /// reach a block or water. They are only for show, and leave no water behind.
    /// </summary>
    public class RainManager
    {
        /// <summary>Drops that start each second for every pixel across, when it rains at its hardest.</summary>
        private const float DropsPerPixel = 0.25f;

        private const float MinSpeed = 750f;
        private const float MaxSpeed = 1000f;

        /// <summary>The most the wind slants the rain, in radians from straight down.</summary>
        internal const float MaxWindAngle = 0.35f;

        /// <summary>How much each drop can differ from the wind, in radians.</summary>
        internal const float AngleVariation = 0.12f;

        public const float MaxAngle = MaxWindAngle + AngleVariation;

        /// <summary>How much of the light of the sky the drops take. Not all of it, or they would be as dark as the sky behind them.</summary>
        private const float LightEffect = 0.5f;

        private const int DropWidth = 2;
        private static readonly Color DropColor = new Color(176, 204, 240);

        /// <param name="Position">The lower end, in world pixels.</param>
        /// <param name="Velocity">In pixels per second.</param>
        public readonly record struct Drop(Vector2 Position, Vector2 Velocity, int Length);

        private readonly Map.Map map;
        private readonly Random random;
        private readonly List<Drop> drops = new List<Drop>();
        /// <summary>Part of a drop left over from the last frame.</summary>
        private float pending;
        private float windTime;
        private Texture2D pixel;

        public RainManager(Map.Map map, Random random = null)
        {
            this.map = map;
            this.random = random ?? new Random();
            windTime = this.random.Next(1000);
        }

        public IReadOnlyList<Drop> Drops => drops;

        /// <param name="visibleArea">The area on screen, in world pixels.</param>
        /// <param name="amount">How hard it rains, from 0 to 1.</param>
        public void Update(GameTime gameTime, Rectangle visibleArea, float amount)
        {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;

            // Slanted drops come in from the sides too
            Rectangle area = visibleArea;
            area.Inflate((int)(visibleArea.Height * MathF.Tan(MaxAngle)), 2 * Global.TileSize);

            int kept = 0;
            for (int i = 0; i < drops.Count; i++)
            {
                var drop = drops[i];
                Vector2 position = drop.Position;
                if (TryFall(map, ref position, drop.Velocity * seconds) && area.Contains(position)) drops[kept++] = drop with { Position = position };
            }
            drops.RemoveRange(kept, drops.Count - kept);

            if (amount <= 0f) return;

            windTime += seconds;
            float wind = MaxWindAngle * MathF.Sin(windTime * 0.07f) * MathF.Cos(windTime * 0.023f);
            pending += area.Width * DropsPerPixel * amount * seconds;
            for (; pending >= 1f; pending--)
            {
                float angle = wind + (random.NextSingle() * 2f - 1f) * AngleVariation;
                float speed = MathHelper.Lerp(MinSpeed, MaxSpeed, random.NextSingle());
                // At different heights, or the drops of a frame would fall in a row
                var position = new Vector2(random.Next(area.Left, area.Right), visibleArea.Top - random.Next(Global.TileSize));
                if (!IsUnderOpenSky(map, position)) continue;
                drops.Add(new Drop(position, new Vector2(MathF.Sin(angle), MathF.Cos(angle)) * speed, random.Next(8, 17)));
            }
        }

        /// <summary>Moves something that falls from the sky.</summary>
        /// <returns>Whether nothing stopped it on the way.</returns>
        internal static bool TryFall(Map.Map map, ref Vector2 position, Vector2 movement)
        {
            // Less than a tile at a time, to not go through any
            int steps = (int)(movement.Length() / Global.TileSize) + 1;
            for (int i = 0; i < steps; i++)
            {
                position += movement / steps;
                var tile = map.GetTileAt(ToTile(position.X), ToTile(position.Y));
                if (tile != null && (tile.IsSolid || tile.Water > 0)) return false;
            }
            return true;
        }

        /// <summary>Whether there is no background wall at a place, as in caves and houses, and no block above it.</summary>
        internal static bool IsUnderOpenSky(Map.Map map, Vector2 position)
        {
            int x = ToTile(position.X);
            int y = ToTile(position.Y);
            if (map.IsBelowSky(y) || map.GetBackgroundTileAt(x, y) is { TileId: not 0 }) return false;

            // Null while the chunk is not loaded, which is only far above
            for (; y >= 0; y--)
            {
                if (map.GetTileAt(x, y)?.IsSolid == true) return false;
            }
            return true;
        }

        private static int ToTile(float position) => (int)MathF.Floor(position / Global.TileSize);

        /// <param name="sunlight">Colour of the light coming from the sky.</param>
        public void Draw(SpriteBatch spriteBatch, Color sunlight)
        {
            if (drops.Count == 0) return;
            if (pixel == null)
            {
                pixel = new Texture2D(spriteBatch.GraphicsDevice, 1, 1);
                pixel.SetData(new[] { Color.White });
            }

            Vector3 light = Vector3.Lerp(Vector3.One, sunlight.ToVector3(), LightEffect);
            Color color = new Color(DropColor.ToVector3() * light) * 0.6f;
            foreach (var drop in drops)
            {
                // Points up along the way it came from
                float rotation = MathF.Atan2(-drop.Velocity.Y, -drop.Velocity.X);
                spriteBatch.Draw(pixel, drop.Position, null, color, rotation, new Vector2(0f, 0.5f), new Vector2(drop.Length, DropWidth), SpriteEffects.None, 0f);
            }
        }
    }
}
