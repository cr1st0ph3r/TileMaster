using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity;
using TileMaster.Entity.Tiles;
using TileMaster.Model;

namespace TileMaster.Manager
{
    /// <summary>
    /// Computes tile lighting (sunlight, sky holes, lava, glowing tiles, placed and carried light sources) for the area around the camera.
    /// </summary>
    /// <remarks>
    /// Lighting is only computed for the visible tiles plus <see cref="LightMarginTiles"/> on every side.
    /// Background light travels at most ~50 tiles (2 / <see cref="Global.LightDecayBackgroundAir"/>, for the brightest lights), so every source that can reach the
    /// screen lies inside that margin and the visible tiles are lit exactly; the remaining slack covers
    /// camera movement between passes.
    /// A pass runs only when something changed: tiles were modified (<see cref="MarkDirty"/>), the camera
    /// moved to a new tile, the player changed layer, the sunlight changed colour (dawn and dusk),
    /// a carried light or the player who makes ores glow moved to a new tile, or flickering lights are in range.
    /// Sunlight is spread as plain brightness, apart from the placed lights, and gets its colour at the end.
    /// That way it reaches as far at night as during the day, and torches keep their own colour.
    /// </remarks>
    public class TileShadeManager
    {
        /// <summary>Tiles computed around the visible area on every side.</summary>
        public const int LightMarginTiles = 56;

        /// <summary>A decay that leaves no light, for tiles it must not spread to.</summary>
        private const float NoPassage = 100f;

        /// <summary>Minimum time between passes that are not caused by tile modifications.</summary>
        private const double MinIntervalSeconds = 0.1;

        /// <summary>
        /// Minimum time between passes caused by moving lava or growing plants. They can go on for minutes, and would need one on every step.
        /// </summary>
        public const double SoonIntervalSeconds = 0.25;

        /// <summary>The light lava gives, from every tile that has some.</summary>
        private static readonly Vector3 LavaLight = new Vector3(1f, 0.5f, 0.15f);

        /// <summary>The light of the fires behind the caverns at the bottom of the map, see <see cref="Global.EmberRows"/>.</summary>
        private static readonly Vector3 EmberLight = new Vector3(0.72f, 0.4f, 0.22f);

        private readonly Map.Map map;

        // State used by the main thread to decide when to run a pass
        private volatile bool isUpdating;
        private volatile bool dirty = true;
        private volatile bool dirtySoon;
        private volatile bool lastPassHadFlicker;
        private bool passTaken = true;
        private Rectangle lastRegion;
        private Layer lastLayer;
        private Color lastSunlight;
        private IReadOnlyList<LightSource> lastMovingLights = Array.Empty<LightSource>();
        private OreGlow? lastOreGlow;
        private double lastRunTime = double.NegativeInfinity;
        private long passTime;

        // Buffers reused between passes, indexed [localY * regionWidth + localX]
        private Vector3[] light = Array.Empty<Vector3>();
        private Vector3[] backgroundLight = Array.Empty<Vector3>();
        private float[] sun = Array.Empty<float>();
        private float[] backgroundSun = Array.Empty<float>();
        private bool[] solid = Array.Empty<bool>();
        private bool[] skyHole = Array.Empty<bool>();
        private readonly Queue<int> lightQueue = new Queue<int>();
        private readonly Queue<int> backgroundLightQueue = new Queue<int>();
        private readonly Queue<int> sunQueue = new Queue<int>();
        private readonly Queue<int> backgroundSunQueue = new Queue<int>();
        private readonly List<LightSource> lightSources = new List<LightSource>();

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

        /// <summary>Requests a lighting pass for changes that can wait a moment: lava that moved, or plants that grew. See <see cref="SoonIntervalSeconds"/>.</summary>
        public void MarkDirtySoon()
        {
            dirtySoon = true;
        }

        /// <summary>
        /// Whether a lighting pass finished since the last time this returned true, and it lit all the given tiles.
        /// No pass is running then, so their light can be read until the next <see cref="Update"/>.
        /// </summary>
        public bool TakeFinishedPass(Rectangle tiles)
        {
            if (isUpdating || passTaken || !lastRegion.Contains(tiles)) return false;

            passTaken = true;
            return true;
        }

        /// <summary>Milliseconds the last lighting pass took, only once for each. 0 if none finished since the last call.</summary>
        public double TakePassTime() => Stopwatch.GetElapsedTime(0, Interlocked.Exchange(ref passTime, 0)).TotalMilliseconds;

        /// <summary>
        /// Call every frame. Starts a background lighting pass when one is needed.
        /// </summary>
        /// <param name="visibleTiles">The tiles visible on screen, in tile coordinates.</param>
        /// <param name="sunlight">Colour of the light coming from the sky.</param>
        /// <param name="movingLights">Lights that are not placed on tiles. Read by the worker thread, so it must not be modified afterwards.</param>
        /// <param name="oreGlow">What makes the ores of a place glow, or null for nothing.</param>
        public void Update(GameTime gameTime, Layer currentLayer, Rectangle visibleTiles, Color sunlight, IReadOnlyList<LightSource> movingLights = null, OreGlow? oreGlow = null)
        {
            if (isUpdating) return;

            movingLights ??= Array.Empty<LightSource>();
            double now = gameTime.TotalGameTime.TotalSeconds;
            Rectangle region = ExpandToMap(visibleTiles, LightMarginTiles);
            bool viewChanged = region != lastRegion || currentLayer != lastLayer || sunlight != lastSunlight
                || oreGlow != lastOreGlow || !movingLights.SequenceEqual(lastMovingLights);
            bool due = now - lastRunTime >= MinIntervalSeconds;

            bool soonDue = dirtySoon && now - lastRunTime >= SoonIntervalSeconds;

            if (!dirty && !soonDue && !(due && (viewChanged || lastPassHadFlicker)))
            {
                return;
            }

            // Clear before starting so modifications made during the pass trigger another one
            dirty = false;
            dirtySoon = false;
            lastRegion = region;
            lastLayer = currentLayer;
            lastSunlight = sunlight;
            lastMovingLights = movingLights;
            lastOreGlow = oreGlow;
            lastRunTime = now;
            passTaken = false;
            isUpdating = true;

            Task.Run(() =>
            {
                long start = Stopwatch.GetTimestamp();
                try
                {
                    ComputeLighting(region, currentLayer, now, sunlight, movingLights, oreGlow);
                }
                finally
                {
                    Interlocked.Exchange(ref passTime, Stopwatch.GetTimestamp() - start);
                    isUpdating = false;
                }
            });
        }

        /// <summary>
        /// Computes and applies lighting for every tile inside <paramref name="region"/> (tile coordinates).
        /// Runs synchronously.
        /// </summary>
        public void ComputeLighting(Rectangle region, Layer currentLayer, double totalSeconds, Color sunlight, IReadOnlyList<LightSource> movingLights = null, OreGlow? oreGlow = null)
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
            var sun = this.sun;
            var backgroundSun = this.backgroundSun;
            var solid = this.solid;
            var skyHole = this.skyHole;
            lightQueue.Clear();
            backgroundLightQueue.Clear();
            sunQueue.Clear();
            backgroundSunQueue.Clear();
            lightSources.Clear();
            var secretDoors = new List<Point>();
            bool hasFlicker = false;

            // 0. Snapshot the region once so the passes below don't repeat tile lookups
            for (int ly = 0; ly < h; ly++)
            {
                bool isNearEmbers = ry + ly >= map.TilesHigh - Global.EmberRows && map.GetLayer(ry + ly) == Layer.Underworld;
                for (int lx = 0; lx < w; lx++)
                {
                    int i = ly * w + lx;
                    var tile = map.GetTileAt(rx + lx, ry + ly);
                    bool isSecretDoor = map.IsClosedSecretDoor(tile);
                    if (isSecretDoor) secretDoors.Add(new Point(rx + lx, ry + ly));
                    solid[i] = Map.Map.BlocksLight(tile) || isSecretDoor;

                    var bgTile = map.GetBackgroundTileAt(rx + lx, ry + ly);
                    skyHole[i] = !map.IsBelowSky(ry + ly) && (bgTile == null || bgTile.TileId == 0 || Map.Map.IsTransparent(bgTile));

                    light[i] = Vector3.Zero;
                    backgroundLight[i] = Vector3.Zero;
                    sun[i] = 0f;
                    backgroundSun[i] = 0f;

                    if (tile != null && tile.IsLava)
                    {
                        light[i] = LavaLight;
                        lightQueue.Enqueue(i);
                        backgroundLight[i] = LavaLight;
                        backgroundLightQueue.Enqueue(i);
                    }
                    if (tile != null)
                    {
                        var reference = Global.ReferenceTiles[tile.TileId];
                        Vector3 glow = reference.Light;
                        if (reference.IsOre && oreGlow is OreGlow ores) glow = Vector3.Max(glow, ores.GetLight(tile.X, tile.Y));
                        if (glow != Vector3.Zero)
                        {
                            if (RaiseTo(ref light[i], glow)) lightQueue.Enqueue(i);
                            if (RaiseTo(ref backgroundLight[i], glow)) backgroundLightQueue.Enqueue(i);
                        }
                    }
                    if (isNearEmbers && !solid[i] && bgTile is { TileId: (int)TileType.Air })
                    {
                        if (RaiseTo(ref light[i], EmberLight)) lightQueue.Enqueue(i);
                        if (RaiseTo(ref backgroundLight[i], EmberLight)) backgroundLightQueue.Enqueue(i);
                    }
                    if (tile?.PlacedItem != null && tile.PlacedItem.IsLightSource)
                    {
                        AddPlacedLight(tile, region);
                    }
                }
            }

            foreach (var source in movingLights ?? Array.Empty<LightSource>())
            {
                if (region.Contains(source.X, source.Y)) lightSources.Add(source);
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
                    if (Map.Map.BlocksLight(tile) || map.IsClosedSecretDoor(tile))
                    {
                        currentIntensity -= 0.25f;
                    }
                }
                if (currentIntensity <= 0f) continue;

                for (int ly = 0; ly < h; ly++)
                {
                    int i = ly * w + lx;
                    sun[i] = currentIntensity;
                    sunQueue.Enqueue(i);
                    backgroundSun[i] = currentIntensity;
                    backgroundSunQueue.Enqueue(i);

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

                        if (sun[i] < 1f)
                        {
                            sun[i] = 1f;
                            sunQueue.Enqueue(i);
                        }
                        if (backgroundSun[i] < 1f)
                        {
                            backgroundSun[i] = 1f;
                            backgroundSunQueue.Enqueue(i);
                        }
                    }
                }
            }

            // 1.5. Placed and carried light sources
            foreach (var source in lightSources)
            {
                int i = (source.Y - ry) * w + (source.X - rx);
                Vector3 color = source.Item.LightColor?.ToVector3() ?? Vector3.One;
                float lightIntensity = source.Item.LightIntensity;
                if (source.Item.IsFlickeringLight)
                {
                    hasFlicker = true;
                    lightIntensity *= GetFlickerFactor(source.X, source.Y, totalSeconds);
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

            // 2. Foreground light propagation: through the air, up to the first solid tile. Solid tiles that already have light
            // (the sunlit ground, glowing blocks) give only their own to the air, or what they get from others would go through them
            EmitFromSolids(sunQueue, solid, i => SpreadSunAround(sunQueue, sun, solid, sun[i], i, w, h, Global.LightDecayAir, NoPassage, stopAtSolid: true));
            EmitFromSolids(lightQueue, solid, i => SpreadAround(lightQueue, light, solid, light[i], i, w, h, Global.LightDecayAir, NoPassage, stopAtSolid: true));
            PropagateSun(sunQueue, sun, solid, w, h, 0.05f, Global.LightDecayAir, Global.LightDecayTiles, stopAtSolid: true);
            Propagate(lightQueue, light, solid, w, h, 0.05f, Global.LightDecayAir, Global.LightDecayTiles, stopAtSolid: true);

            // 2.2. From there deeper into the walls. It never comes out on the other side, so closed caves stay dark
            for (int i = 0; i < w * h; i++)
            {
                if (!solid[i]) continue;
                if (sun[i] > 0.05f) sunQueue.Enqueue(i);
                if (light[i] != Vector3.Zero) lightQueue.Enqueue(i);
            }
            PropagateSun(sunQueue, sun, solid, w, h, 0.05f, NoPassage, Global.LightDecayTiles, stopAtSolid: false);
            Propagate(lightQueue, light, solid, w, h, 0.05f, NoPassage, Global.LightDecayTiles, stopAtSolid: false);

            // 2.5. Background light propagation (extended range, travels through solid tiles)
            PropagateSun(backgroundSunQueue, backgroundSun, solid, w, h, 0.02f, Global.LightDecayBackgroundAir, Global.LightDecayOnBackground, stopAtSolid: false);
            Propagate(backgroundLightQueue, backgroundLight, solid, w, h, 0.02f, Global.LightDecayBackgroundAir, Global.LightDecayOnBackground, stopAtSolid: false);

            // 2.6. Except into the rooms behind secret doors, which it would give away. They only have the light inside them
            var secretRooms = FindSecretRooms(secretDoors).Where(region.Contains).Select(place => (place.Y - ry) * w + (place.X - rx)).ToList();
            foreach (int i in secretRooms)
            {
                backgroundSun[i] = sun[i];
                backgroundLight[i] = light[i];
            }
            // Behind the walls around them too, because the light of neighbouring tiles is blended
            var edges = secretRooms.SelectMany(i => GetAround(i, w, h).Where(around => solid[around]).Select(wall => (Wall: wall, Inside: i))).ToList();
            foreach (var (wall, _) in edges)
            {
                backgroundSun[wall] = 0f;
                backgroundLight[wall] = Vector3.Zero;
            }
            foreach (var (wall, inside) in edges)
            {
                backgroundSun[wall] = Math.Max(backgroundSun[wall], sun[inside]);
                RaiseTo(ref backgroundLight[wall], light[inside]);
            }

            // 3. Apply light to tiles: the brightest of the coloured sunlight and the placed lights
            Vector3 sunColor = sunlight.ToVector3();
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
                        Vector3 l = Vector3.Clamp(Vector3.Max(sunColor * sun[i], CapAtFull(light[i])), Vector3.Zero, Vector3.One);
                        tile.SetColor((byte)(l.X * 255), (byte)(l.Y * 255), (byte)(l.Z * 255), 255);
                    }

                    var bgTile = map.GetBackgroundTileAt(x, y);
                    if (bgTile != null)
                    {
                        // Dimmed version for background
                        Vector3 l = Vector3.Clamp(Vector3.Max(sunColor * backgroundSun[i], CapAtFull(backgroundLight[i])) * Global.BackgroundBrightness, Vector3.Zero, Vector3.One);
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

        /// <summary>The indexes of the tiles around one, also diagonally, that are inside the region.</summary>
        private static IEnumerable<int> GetAround(int index, int width, int height)
        {
            int left = index % width, top = index / width;
            for (int y = Math.Max(0, top - 1); y <= Math.Min(height - 1, top + 1); y++)
            {
                for (int x = Math.Max(0, left - 1); x <= Math.Min(width - 1, left + 1); x++)
                {
                    if (x != left || y != top) yield return y * width + x;
                }
            }
        }

        /// <summary>The most open tiles that a room behind a secret door can have to be kept dark. What is bigger is the way to the door.</summary>
        private const int MaxSecretRoom = 150;

        /// <summary>The open tiles of the rooms that are closed by secret doors, without any other way out.</summary>
        /// <param name="doors">The tiles of closed secret doors.</param>
        private HashSet<Point> FindSecretRooms(List<Point> doors)
        {
            var hidden = new HashSet<Point>();
            foreach (var start in doors.SelectMany(door => new[] { new Point(door.X - 1, door.Y), new Point(door.X + 1, door.Y) }))
            {
                if (hidden.Contains(start) || IsWall(start) != false) continue;

                var room = new HashSet<Point> { start };
                var next = new Queue<Point>(room);
                bool isClosed = true;
                while (isClosed && next.TryDequeue(out var place))
                {
                    foreach (var side in new[] { new Point(place.X - 1, place.Y), new Point(place.X + 1, place.Y), new Point(place.X, place.Y - 1), new Point(place.X, place.Y + 1) })
                    {
                        bool? isWall = IsWall(side);
                        if (isWall == null) isClosed = false;
                        else if (isWall == false && room.Add(side)) next.Enqueue(side);
                    }
                    if (room.Count > MaxSecretRoom) isClosed = false;
                }
                if (isClosed) hidden.UnionWith(room);
            }
            return hidden;
        }

        /// <returns>Null where the map isn't loaded.</returns>
        private bool? IsWall(Point place)
        {
            var tile = map.GetTileAt(place.X, place.Y);
            return tile == null ? null : Map.Map.BlocksLight(tile) || map.IsClosedSecretDoor(tile);
        }

        private void AddPlacedLight(CollisionTile tile, Rectangle region)
        {
            if (tile.IsPlacedLightOut) return;

            var item = tile.PlacedItem;
            if (!item.LightsOnlyWhenActive)
            {
                // The lamps of the large ones, like the light post, are around the middle of their top row
                int middle = tile.X + item.Width / 2;
                if (region.Contains(middle, tile.Y)) lightSources.Add(new LightSource(middle, tile.Y, item));
                return;
            }
            if (!map.IsPlacedItemActive(tile)) return;

            // From every tile of its bottom row, or one side would be brighter
            int y = tile.Y + item.Height - 1;
            for (int x = tile.X; x < tile.X + item.Width; x++)
            {
                if (region.Contains(x, y)) lightSources.Add(new LightSource(x, y, item));
            }
        }

        /// <summary>Takes the solid tiles out of the queue, and calls <paramref name="emit"/> for each. The open ones stay.</summary>
        private static void EmitFromSolids(Queue<int> queue, bool[] solid, Action<int> emit)
        {
            for (int count = queue.Count; count > 0; count--)
            {
                int i = queue.Dequeue();
                if (solid[i]) emit(i);
                else queue.Enqueue(i);
            }
        }

        /// <summary>
        /// Flood fill with decay. Light loses <paramref name="decayAir"/> entering an open tile and
        /// <paramref name="decaySolid"/> entering a solid one. That is for its brightest channel: the others fade in
        /// proportion, so it keeps its color, and orange doesn't turn red where it ends.
        /// </summary>
        private static void Propagate(Queue<int> queue, Vector3[] lightMap, bool[] solid, int w, int h,
            float threshold, float decayAir, float decaySolid, bool stopAtSolid)
        {
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                Vector3 current = lightMap[i];
                if (current.X <= threshold && current.Y <= threshold && current.Z <= threshold) continue;

                SpreadAround(queue, lightMap, solid, current, i, w, h, decayAir, decaySolid, stopAtSolid);
            }
        }

        private static void SpreadAround(Queue<int> queue, Vector3[] lightMap, bool[] solid, Vector3 current, int i, int w, int h,
            float decayAir, float decaySolid, bool stopAtSolid)
        {
            Vector3 inAir = Fade(current, decayAir);
            Vector3 inSolid = Fade(current, decaySolid);
            int lx = i % w;
            int ly = i / w;
            if (lx + 1 < w) Spread(queue, lightMap, solid, i + 1, inAir, inSolid, stopAtSolid);
            if (lx > 0) Spread(queue, lightMap, solid, i - 1, inAir, inSolid, stopAtSolid);
            if (ly + 1 < h) Spread(queue, lightMap, solid, i + w, inAir, inSolid, stopAtSolid);
            if (ly > 0) Spread(queue, lightMap, solid, i - w, inAir, inSolid, stopAtSolid);
        }

        /// <summary>Close to the brightest lights there is more than full brightness. This takes it down to that, without changing its color.</summary>
        private static Vector3 CapAtFull(Vector3 light)
        {
            float brightest = Math.Max(light.X, Math.Max(light.Y, light.Z));
            return brightest <= 1f ? light : light / brightest;
        }

        /// <summary>Takes <paramref name="decay"/> from the brightest channel, and the same share from the others.</summary>
        private static Vector3 Fade(Vector3 light, float decay)
        {
            float brightest = Math.Max(light.X, Math.Max(light.Y, light.Z));
            return brightest <= decay ? Vector3.Zero : light * ((brightest - decay) / brightest);
        }

        private static void Spread(Queue<int> queue, Vector3[] lightMap, bool[] solid, int n, Vector3 inAir, Vector3 inSolid, bool stopAtSolid)
        {
            bool isSolid = solid[n];
            if (RaiseTo(ref lightMap[n], isSolid ? inSolid : inAir) && !(stopAtSolid && isSolid))
            {
                queue.Enqueue(n);
            }
        }

        /// <summary>The same as <see cref="Propagate"/>, for the brightness of the sunlight.</summary>
        private static void PropagateSun(Queue<int> queue, float[] lightMap, bool[] solid, int w, int h,
            float threshold, float decayAir, float decaySolid, bool stopAtSolid)
        {
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                float current = lightMap[i];
                if (current <= threshold) continue;

                SpreadSunAround(queue, lightMap, solid, current, i, w, h, decayAir, decaySolid, stopAtSolid);
            }
        }

        private static void SpreadSunAround(Queue<int> queue, float[] lightMap, bool[] solid, float current, int i, int w, int h,
            float decayAir, float decaySolid, bool stopAtSolid)
        {
            int lx = i % w;
            int ly = i / w;
            if (lx + 1 < w) SpreadSun(queue, lightMap, solid, current, i + 1, decayAir, decaySolid, stopAtSolid);
            if (lx > 0) SpreadSun(queue, lightMap, solid, current, i - 1, decayAir, decaySolid, stopAtSolid);
            if (ly + 1 < h) SpreadSun(queue, lightMap, solid, current, i + w, decayAir, decaySolid, stopAtSolid);
            if (ly > 0) SpreadSun(queue, lightMap, solid, current, i - w, decayAir, decaySolid, stopAtSolid);
        }

        private static void SpreadSun(Queue<int> queue, float[] lightMap, bool[] solid, float current, int n,
            float decayAir, float decaySolid, bool stopAtSolid)
        {
            float potential = current - (solid[n] ? decaySolid : decayAir);
            if (potential <= lightMap[n]) return;

            lightMap[n] = potential;
            if (!(stopAtSolid && solid[n]))
            {
                queue.Enqueue(n);
            }
        }

        /// <summary>The least a channel is raised by. Less is a rounding error, and would send the light over the same tiles again.</summary>
        private const float MinRaise = 0.0001f;

        /// <summary>Raises each channel of <paramref name="target"/> to <paramref name="value"/>; returns true if any changed.</summary>
        private static bool RaiseTo(ref Vector3 target, Vector3 value)
        {
            bool updated = false;
            if (value.X > target.X + MinRaise) { target.X = value.X; updated = true; }
            if (value.Y > target.Y + MinRaise) { target.Y = value.Y; updated = true; }
            if (value.Z > target.Z + MinRaise) { target.Z = value.Z; updated = true; }
            return updated;
        }

        private void EnsureCapacity(int size)
        {
            if (light.Length >= size) return;
            light = new Vector3[size];
            backgroundLight = new Vector3[size];
            sun = new float[size];
            backgroundSun = new float[size];
            solid = new bool[size];
            skyHole = new bool[size];
        }

        private Rectangle ExpandToMap(Rectangle tiles, int margin)
        {
            int startX = Math.Max(0, tiles.Left - margin);
            int startY = Math.Max(0, tiles.Top - margin);
            int endX = Math.Min(map.TilesWide, tiles.Right + margin);
            int endY = Math.Min(map.TilesHigh, tiles.Bottom + margin);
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
