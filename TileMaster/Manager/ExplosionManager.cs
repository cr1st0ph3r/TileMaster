using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>The fire and smoke of explosions, and their flash, or a burst of what the bomb creates. Only for show: <see cref="BombManager"/> has what they do.</summary>
    public class ExplosionManager
    {
        /// <summary>The texture has these frames side by side, each a square.</summary>
        public const int Frames = 10;
        private const float FrameTime = 0.06f;
        /// <summary>Seconds that an explosion is seen.</summary>
        public const float Duration = Frames * FrameTime;
        /// <summary>The <see cref="Explosive.Power"/> whose explosion is as big as the texture. The others are scaled.</summary>
        private const float TexturePower = 150f;

        /// <summary>What lights the surroundings, weaker as the fire goes out. The smoke after them gives no light.</summary>
        private static readonly Item[] Flashes =
        {
            CreateFlash(Color.LightYellow, 1f),
            CreateFlash(Color.Orange, 1f),
            CreateFlash(Color.Orange, 0.8f),
            CreateFlash(Color.OrangeRed, 0.6f),
            CreateFlash(Color.OrangeRed, 0.35f)
        };

        private readonly record struct Explosion(Vector2 Center, TileType? Creates, float Scale, bool IsMirrored, float Age);

        private readonly Random _random;
        private readonly Texture2D _texture;
        /// <summary>For the bombs that create something, by what it is.</summary>
        private readonly Dictionary<TileType, Texture2D> _bursts = new Dictionary<TileType, Texture2D>();
        private readonly List<Explosion> _explosions = new List<Explosion>();

        /// <param name="content">Where the texture is loaded from, or null to run without it.</param>
        public ExplosionManager(ContentManager content, Random random = null)
        {
            _random = random ?? new Random();
            if (content == null) return;

            _texture = content.Load<Texture2D>("Particles/Explosion");
            foreach (var created in Global.ReferenceItems.Select(item => item.Explosive?.Creates).OfType<TileType>().Distinct())
            {
                _bursts[created] = content.Load<Texture2D>($"Particles/Explosion{created}");
            }
        }

        public int Count => _explosions.Count;

        private static Item CreateFlash(Color color, float intensity) => new Item { IsLightSource = true, LightColor = color, LightIntensity = intensity };

        /// <param name="center">In world pixels.</param>
        public void Add(Vector2 center, Explosive explosive) =>
            _explosions.Add(new Explosion(center, explosive.Creates, explosive.Power / TexturePower, _random.Next(2) == 0, 0f));

        public void Update(GameTime gameTime)
        {
            float seconds = (float)gameTime.ElapsedGameTime.TotalSeconds;
            for (int i = _explosions.Count - 1; i >= 0; i--)
            {
                _explosions[i] = _explosions[i] with { Age = _explosions[i].Age + seconds };
                if (_explosions[i].Age >= Duration) _explosions.RemoveAt(i);
            }
        }

        public IEnumerable<LightSource> GetLights()
        {
            foreach (var explosion in _explosions)
            {
                if (explosion.Creates != null) continue; // no fire
                int frame = GetFrame(explosion);
                if (frame >= Flashes.Length) continue;
                yield return new LightSource((int)(explosion.Center.X / Global.TileSize), (int)(explosion.Center.Y / Global.TileSize), Flashes[frame]);
            }
        }

        private static int GetFrame(Explosion explosion) => Math.Min((int)(explosion.Age / FrameTime), Frames - 1);

        /// <param name="getLight">The light at a place, in world pixels.</param>
        public void Draw(SpriteBatch spriteBatch, Func<Vector2, Color> getLight)
        {
            if (_texture == null) return;

            int size = _texture.Height;
            foreach (var explosion in _explosions)
            {
                var frame = new Rectangle(GetFrame(explosion) * size, 0, size, size);
                var effects = explosion.IsMirrored ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                var texture = explosion.Creates is TileType created ? _bursts[created] : _texture;
                // Fire glows on its own, so it doesn't depend on the light there
                var light = explosion.Creates == null ? Color.White : getLight(explosion.Center);
                spriteBatch.Draw(texture, explosion.Center, frame, light, 0f, new Vector2(size / 2f), explosion.Scale, effects, 0f);
            }
        }
    }
}
