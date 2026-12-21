using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;

namespace TileMaster.Manager
{
    /// <summary>
    /// Computes tile lighting (sunlight, sky holes and placed light sources) for the area around the camera.
    /// </summary>
    /// <remarks>
    /// Lighting is only computed for the visible tiles plus <see cref="LightMarginTiles"/> on every side.
    /// Background light travels at most ~30 tiles (1 / 0.033 decay), so every source that can reach the
    /// screen lies inside that margin and the visible tiles are lit exactly; the remaining slack covers
    /// camera movement between passes.
    /// A pass runs only when something changed: tiles were modified (<see cref="MarkDirty"/>), the camera
    /// moved to a new tile, the player changed layer, or flickering lights are in range.
    /// </remarks>
    public class TileShadeManager
    {
        /// <summary>Tiles computed around the visible area on every side.</summary>
        public const int LightMarginTiles = 48;

        /// <summary>Minimum time between passes that are not caused by tile modifications.</summary>
        private const double MinIntervalSeconds = 0.1;

        private readonly Map.Map map;

        // State used by the main thread to decide when to run a pass
        private volatile bool isUpdating;
        private volatile bool dirty = true;
        private volatile bool lastPassHadFlicker;
        private Rectangle lastRegion;
        private Layer lastLayer;
        private double lastRunTime = double.NegativeInfinity;

        // Buffers reused between passes, indexed [localY * regionWidth + localX]
        private Vector3[] light = Array.Empty<Vector3>();
        private Vector3[] backgroundLight = Array.Empty<Vector3>();
        private bool[] solid = Array.Empty<bool>();
        private bool[] skyHole = Array.Empty<bool>();
        private readonly Queue<int> lightQueue = new Queue<int>();
        private readonly Queue<int> backgroundLightQueue = new Queue<int>();
        private readonly List<CollisionTile> lightSources = new List<CollisionTile>();

        public TileShadeManager(Map.Map map)
        {
            this.map = map;
        }

        /// <summary>Whether a lighting pass is currently running on a worker thread.</summary>
        public bool IsUpdating => isUpdating;

        /// <summary>Requests a lighting pass on the next <see cref="Update"/>, because tiles changed.</summary>
        public void MarkDirty()
        {
            dirty = true;
        }

        /// <summary>
        /// Call every frame. Starts a background lighting pass when one is needed.
        /// </summary>
        /// <param name="visibleTiles">The tiles visible on screen, in tile coordinates.</param>
        public void Update(GameTime gameTime, Layer currentLayer, Rectangle visibleTiles)
        {
            if (isUpdating) return;

            double now = gameTime.TotalGameTime.TotalSeconds;
            Rectangle region = ExpandToMap(visibleTiles, LightMarginTiles);
            bool viewChanged = region != lastRegion || currentLayer != lastLayer;
            bool due = now - lastRunTime >= MinIntervalSeconds;

            if (!dirty && !(due && (viewChanged || lastPassHadFlicker)))
            {
                return;
            }

            // Clear before starting so modifications made during the pass trigger another one
            dirty = false;
            lastRegion = region;
            lastLayer = currentLayer;
            lastRunTime = now;
            isUpdating = true;

            Task.Run(() =>
            {
                try
                {
                    ComputeLighting(region, currentLayer, now);
                }
                finally
                {
                    isUpdating = false;
                }
            });
        }

        /// <summary>
        /// Computes and applies lighting for every tile inside <paramref name="region"/> (tile coordinates).
        /// Runs synchronously.
        /// </summary>
        public void ComputeLighting(Rectangle region, Layer currentLayer, double totalSeconds)
        {
            int rx = region.X;
            int ry = region.Y;
            int w = region.Width;
            int h = region.Height;
            if (w <= 0 || h <= 0)
            {
                lastPassHadFlicker = false;
                return;
            }

            EnsureCapacity(w * h);
            var light = this.light;
            var backgroundLight = this.backgroundLight;
            var solid = this.solid;
            var skyHole = this.skyHole;
            lightQueue.Clear();
            backgroundLightQueue.Clear();
            lightSources.Clear();
            bool hasFlicker = false;

            // 0. Snapshot the region once so the passes below don't repeat tile lookups
            for (int ly = 0; ly < h; ly++)
            {
                for (int lx = 0; lx < w; lx++)
                {
                    int i = ly * w + lx;
                    var tile = map.GetTileAt(rx + lx, ry + ly);
                    solid[i] = tile != null && tile.IsSolid;

                    var bgTile = map.GetBackgroundTileAt(rx + lx, ry + ly);
                    skyHole[i] = bgTile == null || bgTile.TileId == 0;

                    light[i] = Vector3.Zero;
                    backgroundLight[i] = Vector3.Zero;

                    if (tile?.PlacedItem != null && tile.PlacedItem.IsLightSource)
                    {
                        lightSources.Add(tile);
                        hasFlicker |= tile.PlacedItem.IsFlickeringLight;
                    }
                }
            }

            // 1. Sunlight pass (vertical rays from the top of the map)
            for (int lx = 0; lx < w; lx++)
            {
                int x = rx + lx;
                float currentIntensity = 1.0f;

                // Above the region only the amount of light that survives matters
                for (int y = 0; y < ry && currentIntensity > 0f; y++)
                {
                    var tile = map.GetTileAt(x, y);
                    if (tile != null && tile.IsSolid)
                    {
                        currentIntensity -= 0.25f;
                    }
                }
                if (currentIntensity <= 0f) continue;

                for (int ly = 0; ly < h; ly++)
                {
                    int i = ly * w + lx;
                    light[i] = new Vector3(currentIntensity);
                    lightQueue.Enqueue(i);
                    backgroundLight[i] = new Vector3(currentIntensity);
                    backgroundLightQueue.Enqueue(i);

                    // Sunlight fades when passing through solid tiles
                    if (solid[i])
                    {
                        currentIntensity -= 0.25f;
                    }
                    if (currentIntensity <= 0f)
                    {
                        break;
                    }
                }
            }

            // 1.2. Background holes pass (surface and above, like mountain tops): missing background walls let sky light through
            if (currentLayer == Layer.Surface || currentLayer == Layer.Sky)
            {
                for (int lx = 0; lx < w; lx++)
                {
                    for (int ly = 0; ly < h; ly++)
                    {
                        int i = ly * w + lx;
                        if (!skyHole[i]) continue;

                        if (light[i].X < 1f)
                        {
                            light[i] = Vector3.One;
                            lightQueue.Enqueue(i);
                        }
                        if (backgroundLight[i].X < 1f)
                        {
                            backgroundLight[i] = Vector3.One;
                            backgroundLightQueue.Enqueue(i);
                        }
                    }
                }
            }

            // 1.5. Placed light sources
            foreach (var tile in lightSources)
            {
                int i = (tile.Y - ry) * w + (tile.X - rx);
                Vector3 color = tile.PlacedItem.LightColor?.ToVector3() ?? Vector3.One;
                float lightIntensity = tile.PlacedItem.LightIntensity;
                if (tile.PlacedItem.IsFlickeringLight)
                {
                    lightIntensity *= GetFlickerFactor(tile.X, tile.Y, totalSeconds);
                }
                Vector3 intensity = color * lightIntensity;

                if (RaiseTo(ref light[i], intensity))
                {
                    lightQueue.Enqueue(i);
                }
                // Also seed the background light map
                if (RaiseTo(ref backgroundLight[i], intensity))
                {
                    backgroundLightQueue.Enqueue(i);
                }
            }

            // 2. Foreground light propagation: light enters solid tiles but does not travel through them
            Propagate(lightQueue, light, solid, w, h, 0.05f, 0.1f, Global.LightDecayTiles, stopAtSolid: true);

            // 2.5. Background light propagation (extended range, travels through solid tiles)
            Propagate(backgroundLightQueue, backgroundLight, solid, w, h, 0.02f, 0.033f, Global.LightDecayOnBackground, stopAtSolid: false);

            // 3. Apply light to tiles
            for (int ly = 0; ly < h; ly++)
            {
                for (int lx = 0; lx < w; lx++)
                {
                    int i = ly * w + lx;
                    int x = rx + lx;
                    int y = ry + ly;

                    var tile = map.GetTileAt(x, y);
                    if (tile != null)
                    {
                        Vector3 l = Vector3.Clamp(light[i], Vector3.Zero, Vector3.One);
                        tile.SetColor((byte)(l.X * 255), (byte)(l.Y * 255), (byte)(l.Z * 255), 255);
                    }

                    var bgTile = map.GetBackgroundTileAt(x, y);
                    if (bgTile != null)
                    {
                        // Dimmed version for background
                        Vector3 l = Vector3.Clamp(backgroundLight[i] * 0.7f, Vector3.Zero, Vector3.One);
                        bgTile.SetColor((byte)(l.X * 255), (byte)(l.Y * 255), (byte)(l.Z * 255), 255);
                    }
                }
            }

            // Mark the chunks covered by this pass as up to date
            if (map.Chunks != null)
            {
                int cs = Global.ChunkSize;
                for (int cy = ry / cs; cy <= (ry + h - 1) / cs; cy++)
                {
                    for (int cx = rx / cs; cx <= (rx + w - 1) / cs; cx++)
                    {
                        int chunkIndex = cy * map.ChunksPerRow + cx;
                        if (chunkIndex >= 0 && chunkIndex < map.Chunks.Length && map.Chunks[chunkIndex] != null)
                        {
                            map.Chunks[chunkIndex].NeedUpdate = false;
                        }
                    }
                }
            }

            lastPassHadFlicker = hasFlicker;
        }

        /// <summary>
        /// Flood fill with decay. Light loses <paramref name="decayAir"/> entering an open tile and
        /// <paramref name="decaySolid"/> entering a solid one.
        /// </summary>
        private static void Propagate(Queue<int> queue, Vector3[] lightMap, bool[] solid, int w, int h,
            float threshold, float decayAir, float decaySolid, bool stopAtSolid)
        {
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                Vector3 current = lightMap[i];
                if (current.X <= threshold && current.Y <= threshold && current.Z <= threshold) continue;

                int lx = i % w;
                int ly = i / w;
                if (lx + 1 < w) Spread(queue, lightMap, solid, current, i + 1, decayAir, decaySolid, stopAtSolid);
                if (lx > 0) Spread(queue, lightMap, solid, current, i - 1, decayAir, decaySolid, stopAtSolid);
                if (ly + 1 < h) Spread(queue, lightMap, solid, current, i + w, decayAir, decaySolid, stopAtSolid);
                if (ly > 0) Spread(queue, lightMap, solid, current, i - w, decayAir, decaySolid, stopAtSolid);
            }
        }

        private static void Spread(Queue<int> queue, Vector3[] lightMap, bool[] solid, Vector3 current, int n,
            float decayAir, float decaySolid, bool stopAtSolid)
        {
            bool isSolid = solid[n];
            Vector3 potential = current - new Vector3(isSolid ? decaySolid : decayAir);
            if (RaiseTo(ref lightMap[n], potential) && !(stopAtSolid && isSolid))
            {
                queue.Enqueue(n);
            }
        }

        /// <summary>Raises each channel of <paramref name="target"/> to <paramref name="value"/>; returns true if any changed.</summary>
        private static bool RaiseTo(ref Vector3 target, Vector3 value)
        {
            bool updated = false;
            if (value.X > target.X) { target.X = value.X; updated = true; }
            if (value.Y > target.Y) { target.Y = value.Y; updated = true; }
            if (value.Z > target.Z) { target.Z = value.Z; updated = true; }
            return updated;
        }

        private void EnsureCapacity(int size)
        {
            if (light.Length >= size) return;
            light = new Vector3[size];
            backgroundLight = new Vector3[size];
            solid = new bool[size];
            skyHole = new bool[size];
        }

        private static Rectangle ExpandToMap(Rectangle tiles, int margin)
        {
            int startX = Math.Max(0, tiles.Left - margin);
            int startY = Math.Max(0, tiles.Top - margin);
            int endX = Math.Min(Global.MapWidth, tiles.Right + margin);
            int endY = Math.Min(Global.MapHeight, tiles.Bottom + margin);
            return new Rectangle(startX, startY, Math.Max(0, endX - startX), Math.Max(0, endY - startY));
        }

        /// <summary>
        /// Calculates a pseudo-random flicker factor based on position and time.
        /// </summary>
        private static float GetFlickerFactor(int x, int y, double time)
        {
            // Use sin waves with different frequencies and offsets based on position
            // to create a desynchronized natural flicker.
            float baseFlicker = (float)(Math.Sin(time * 7.5 + (x * 0.25) + (y * 0.15)) * 0.05);
            float noise = (float)(Math.Sin(time * 17.5 + (x * 6.15) + (y * 3.55)) * 0.02);

            // Result is roughly between 0.93 and 1.07
            return 1.0f + baseFlicker + noise;
        }
    }
}
