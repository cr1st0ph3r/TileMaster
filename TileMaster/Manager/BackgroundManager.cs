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
        /// <summary>The cave that fades into the current one, while <see cref="_caveFade"/> is below 1.</summary>
        private Layer _lastLayer;
        private float _caveFade = 1f;
        /// <summary>Seconds that one cave takes to turn into the next.</summary>
        private const float CaveFadeSeconds = 1.5f;

        /// <summary>Screen pixels per texture pixel of the art.</summary>
        private const int ArtScale = 2;

        private SkyRenderer _sky;
        private WeatherCycle _weather;

        private readonly SceneryFade _sceneryFade = new SceneryFade();
        /// <summary>The layers of the surface that belong to a biome. The clouds are the same in all of them.</summary>
        private readonly List<(Biome Biome, ScrollingBackground Background)> _landscapes = new List<(Biome, ScrollingBackground)>();

        /// <summary>The folder with the landscape of each biome, in Content/Layers. All have the same three images.</summary>
        private static readonly (Biome Biome, string Folder)[] LandscapeFolders =
        {
            (Biome.Forest, "Surface"),
            (Biome.DarkForest, "Surface"),
            (Biome.TundraForest, "Tundra"),
            (Biome.Desert, "Desert"),
            (Biome.Void, "Void"),
        };

        public void Load(ContentManager Content, GraphicsDevice graphicsDevice, Player player, DayNightCycle dayNight, WeatherCycle weather, WorldEventManager events = null)
        {
            _player = player;
            _weather = weather;
            _sky = new SkyRenderer(graphicsDevice, dayNight, weather, events);
            Backgrounds = new Dictionary<Layer, List<ScrollingBackground>>();

            // 1. Surface Layer (Detailed)
            // Low-res pixel art made by Tools/GenerateSurfaceBackgrounds.ps1, from the farthest to the closest.
            // The sky behind it is drawn by SkyRenderer.
            Backgrounds[Layer.Surface] = new List<ScrollingBackground>()
            {
                // Clouds - move on their own
                new ScrollingBackground(Content.Load<Texture2D>("Layers/Surface/Clouds_Slow"), player, 0.03f, true, 6f)
                {
                    Layer = 0.2f, Haze = 1f, Scale = ArtScale, GroundAnchor = 0.03f, VerticalParallax = 0.02f,
                },
                new ScrollingBackground(Content.Load<Texture2D>("Layers/Surface/Clouds_Fast"), player, 0.06f, true, 14f)
                {
                    Layer = 0.3f, Haze = 1f, Scale = ArtScale, GroundAnchor = 0.08f, VerticalParallax = 0.04f,
                },
            };

            // The same depth of all the landscapes goes together, so one fades into the other in place
            void AddLandscapes(string texture, float parallax, float depth, float haze, float anchor, float verticalParallax)
            {
                foreach (var (biome, folder) in LandscapeFolders)
                {
                    var background = new ScrollingBackground(Content.Load<Texture2D>($"Layers/{folder}/{texture}"), player, parallax)
                    {
                        Layer = depth, Haze = haze, Scale = ArtScale, GroundAnchor = anchor, VerticalParallax = verticalParallax, ExtendDown = true,
                    };
                    _landscapes.Add((biome, background));
                    Backgrounds[Layer.Surface].Add(background);
                }
            }
            AddLandscapes("Hills_Back", 0.1f, 0.4f, 0.8f, 0.17f, 0.05f);
            AddLandscapes("Hills_Middle", 0.25f, 0.5f, 0.4f, 0.28f, 0.09f);
            AddLandscapes("Hills_Front", 0.45f, 0.6f, 0f, 0.38f, 0.15f);

            // 2. Sky - the same layers, so the landscape stays in view (and sinks) while climbing the mountains
            Backgrounds[Layer.Sky] = Backgrounds[Layer.Surface];

            // 3. Caves - low-res pixel art made by Tools/GenerateCaveBackgrounds.ps1, which repeats in every direction
            foreach (var layer in new[] { Layer.Caverns, Layer.Underground, Layer.Underworld })
            {
                ScrollingBackground CreateCave(string texture, float parallax, float depth) =>
                    new ScrollingBackground(Content.Load<Texture2D>($"Layers/{layer}/{texture}"), player, parallax)
                    {
                        Layer = depth, Scale = ArtScale, VerticalParallax = parallax,
                    };

                Backgrounds[layer] = new List<ScrollingBackground>()
                {
                    CreateCave("Back", 0.08f, 0.1f),
                    CreateCave("Middle", 0.2f, 0.2f),
                    CreateCave("Front", 0.38f, 0.3f),
                };
            }
        }

        public void Dispose() => _sky?.Dispose();

        /// <param name="biome">The biome the player is in, which picks the landscape of the surface.</param>
        public void Update(GameTime gameTime, Biome? biome)
        {
            UpdateLayer((float)gameTime.ElapsedGameTime.TotalSeconds);

            _sceneryFade.Update(biome, (float)gameTime.ElapsedGameTime.TotalSeconds);
            foreach (var (landscape, background) in _landscapes) background.Opacity = _sceneryFade.GetOpacity(landscape);

            if (Backgrounds.ContainsKey(_currentLayer))
            {
                foreach (var bg in Backgrounds[_currentLayer])
                {
                    bg.Update(gameTime);
                    if (bg.Haze.HasValue)
                    {
                        bg.Tint = Color.Lerp(_weather.Sunlight, _weather.Haze, bg.Haze.Value);
                    }
                }
            }
        }

        private void UpdateLayer(float seconds)
        {
            if (_player.Layer != _currentLayer)
            {
                _lastLayer = _currentLayer;
                _currentLayer = _player.Layer;
                _caveFade = IsCave(_lastLayer) && IsCave(_currentLayer) ? 0f : 1f;
            }
            _caveFade = System.Math.Min(1f, _caveFade + seconds / CaveFadeSeconds);
        }

        private static bool IsCave(Layer layer) => layer is Layer.Caverns or Layer.Underground or Layer.Underworld;

        /// <summary>The height for the camera that shows the most of the landscape, for when there is no ground in front.</summary>
        public float GetScenicCameraY() =>
            _landscapes[^1].Background.GetCameraYToShowAll(Global.WindowHeight, Global.GroundLevel * Global.TileSize);

        /// <summary>
        /// Draws the backgrounds of the current layer in their own sprite batches.
        /// Leading fully opaque layers (cave walls) are drawn without blending, which is cheaper on weak GPUs;
        /// the rest are alpha blended.
        /// </summary>
        public void Draw(GameTime gameTime, SpriteBatch spriteBatch, Camera camera)
        {
            if (!Backgrounds.TryGetValue(_currentLayer, out var layers)) return;

            if (_currentLayer == Layer.Surface || _currentLayer == Layer.Sky)
            {
                _sky.Draw(gameTime, spriteBatch, camera.Position.Y);
            }

            if (_caveFade < 1f) DrawLayers(spriteBatch, camera, Backgrounds[_lastLayer], 1f);
            DrawLayers(spriteBatch, camera, layers, _caveFade);
        }

        /// <param name="caveOpacity">Only for caves: the landscapes have their own, see <see cref="SceneryFade"/>.</param>
        private static void DrawLayers(SpriteBatch spriteBatch, Camera camera, List<ScrollingBackground> layers, float caveOpacity)
        {
            foreach (var layer in layers)
            {
                if (!layer.GroundAnchor.HasValue) layer.Opacity = caveOpacity;
            }

            int i = 0;
            if (i < layers.Count && layers[i].IsOpaque)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.PointClamp, null, null, null, camera.Transform);
                while (i < layers.Count && layers[i].IsOpaque)
                {
                    layers[i].Draw(spriteBatch, camera);
                    i++;
                }
                spriteBatch.End();
            }

            if (i < layers.Count)
            {
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, camera.Transform);
                for (; i < layers.Count; i++)
                {
                    layers[i].Draw(spriteBatch, camera);
                }
                spriteBatch.End();
            }
        }
    }
}