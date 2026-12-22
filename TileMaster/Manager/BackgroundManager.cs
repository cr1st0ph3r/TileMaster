using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using TileMaster.Misc;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Manager
{
    internal class BackgroundManager
    {
        public Dictionary<Layer, List<ScrollingBackground>> Backgrounds;
        private Player _player;
        private Layer _currentLayer;

        /// <summary>Screen pixels per texture pixel of the surface art.</summary>
        private const int SurfaceScale = 2;

        private SkyRenderer _sky;
        private DayNightCycle _dayNight;

        public void Load(ContentManager Content, GraphicsDevice graphicsDevice, Player player, DayNightCycle dayNight)
        {
            _player = player;
            _dayNight = dayNight;
            _sky = new SkyRenderer(graphicsDevice, dayNight);
            Backgrounds = new Dictionary<Layer, List<ScrollingBackground>>();

            // 1. Surface Layer (Detailed)
            // Low-res pixel art made by Tools/GenerateSurfaceBackgrounds.ps1, from the farthest to the closest.
            // The sky behind it is drawn by SkyRenderer.
            Backgrounds[Layer.Surface] = new List<ScrollingBackground>()
            {

                // Clouds - move on their own
                new ScrollingBackground(Content.Load<Texture2D>("Layers/Surface/Clouds_Slow"), player, 0.03f, true, 6f)
                {
                    Layer = 0.2f, Haze = 1f, Scale = SurfaceScale, GroundAnchor = 0.03f, VerticalParallax = 0.02f,
                },
                new ScrollingBackground(Content.Load<Texture2D>("Layers/Surface/Clouds_Fast"), player, 0.06f, true, 14f)
                {
                    Layer = 0.3f, Haze = 1f, Scale = SurfaceScale, GroundAnchor = 0.08f, VerticalParallax = 0.04f,
                },
                // Mountains
                new ScrollingBackground(Content.Load<Texture2D>("Layers/Surface/Hills_Back"), player, 0.1f)
                {
                    Layer = 0.4f, Haze = 0.8f, Scale = SurfaceScale, GroundAnchor = 0.17f, VerticalParallax = 0.05f, ExtendDown = true,
                },
                // Green hills
                new ScrollingBackground(Content.Load<Texture2D>("Layers/Surface/Hills_Middle"), player, 0.25f)
                {
                    Layer = 0.5f, Haze = 0.4f, Scale = SurfaceScale, GroundAnchor = 0.28f, VerticalParallax = 0.09f, ExtendDown = true,
                },
                // Forest edge
                new ScrollingBackground(Content.Load<Texture2D>("Layers/Surface/Hills_Front"), player, 0.45f)
                {
                    Layer = 0.6f, Haze = 0f, Scale = SurfaceScale, GroundAnchor = 0.38f, VerticalParallax = 0.15f, ExtendDown = true,
                },
            };

            // 2. Sky - the same layers, so the landscape stays in view (and sinks) while climbing the mountains
            Backgrounds[Layer.Sky] = Backgrounds[Layer.Surface];

            // 3. Caverns
            Backgrounds[Layer.Caverns] = new List<ScrollingBackground>()
            {
                 new ScrollingBackground(Content.Load<Texture2D>("Layers/Caverns/Background"), player, 0.1f) { Layer = 0.1f }
            };

            // 4. Underground
            Backgrounds[Layer.Underground] = new List<ScrollingBackground>()
            {
                 new ScrollingBackground(Content.Load<Texture2D>("Layers/Underground/Background"), player, 0.1f) { Layer = 0.1f }
            };

            // 5. Underworld
            Backgrounds[Layer.Underworld] = new List<ScrollingBackground>()
            {
                 new ScrollingBackground(Content.Load<Texture2D>("Layers/Underworld/Background"), player, 0.1f) { Layer = 0.1f }
            };
        }

        public void Update(GameTime gameTime)
        {
            _currentLayer = _player.Layer;

            if (Backgrounds.ContainsKey(_currentLayer))
            {
                foreach (var bg in Backgrounds[_currentLayer])
                {
                    bg.Update(gameTime, Game.camera.Position);
                    if (bg.Haze.HasValue)
                    {
                        bg.Tint = Color.Lerp(_dayNight.Sunlight, _dayNight.Haze, bg.Haze.Value);
                    }
                }
            }
        }

        /// <summary>
        /// Draws the backgrounds of the current layer in their own sprite batches.
        /// Leading fully opaque layers (cave walls) are drawn without blending, which is cheaper on weak GPUs;
        /// the rest are alpha blended.
        /// </summary>
        public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Matrix transform)
        {
            if (!Backgrounds.TryGetValue(_currentLayer, out var layers)) return;

            if (_currentLayer == Layer.Surface || _currentLayer == Layer.Sky)
            {
                _sky.Draw(gameTime, spriteBatch, Game.camera.Position.Y);
            }

            int i = 0;
            if (i < layers.Count && layers[i].IsOpaque)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, null, null, transform);
                while (i < layers.Count && layers[i].IsOpaque)
                {
                    layers[i].Draw(gameTime, spriteBatch);
                    i++;
                }
                spriteBatch.End();
            }

            if (i < layers.Count)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, transform);
                for (; i < layers.Count; i++)
                {
                    layers[i].Draw(gameTime, spriteBatch);
                }
                spriteBatch.End();
            }
        }
    }
}