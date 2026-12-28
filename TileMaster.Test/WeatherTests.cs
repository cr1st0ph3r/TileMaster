using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class WeatherTests : IDisposable
    {
        private const int GroundRow = 60;
        private const int Tile = 16;

        // In the middle of a 6x4 chunk map (192x128 tiles)
        private static readonly Rectangle Screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
        private static readonly Rectangle Persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);

        private readonly List<ReferenceMob> _previousMobs = Global.ReferenceMobs;

        public WeatherTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(DataLoader.LoadItems(null));
            foreach (var mob in Global.ReferenceMobs) if (mob != Zombie) mob.Spawn = null;
        }

        public void Dispose()
        {
            Global.ReferenceMobs = _previousMobs;
        }

        private static ReferenceMob Zombie => Global.ReferenceMobs[(int)Mobs.Zombie];

        private static GameTime Frame(float seconds) => new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(seconds));

        private static WeatherCycle Create(Weather weather, float time = 0.5f)
        {
            var cycle = new WeatherCycle(new DayNightCycle { TimeOfDay = time }, new Random(1));
            cycle.Restore(weather, 1000f);
            return cycle;
        }

        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap(6, 4);
            for (int y = GroundRow; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++) SetGround(map, x, y);
            return map;
        }

        private static void SetGround(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            tile.TileId = (int)TileType.Dirt;
            tile.IsOccupied = tile.IsSolid = true;
        }

        [Theory]
        [InlineData(Weather.Sunny, 255)]
        [InlineData(Weather.Overcast, 191)]
        [InlineData(Weather.Rainy, 127)]
        [InlineData(Weather.FoggyRain, 127)]
        public void Clouds_DimTheDay_ButNotTheNight(Weather weather, int noon)
        {
            Assert.Equal(new Color(noon, noon, noon), Create(weather).Sunlight);
            Assert.Equal(new DayNightCycle { TimeOfDay = 0f }.Sunlight, Create(weather, 0f).Sunlight);
        }

        [Fact]
        public void Weather_ChangesOnItsOwn_WithCloudsBeforeTheRain()
        {
            var cycle = Create(Weather.Sunny);
            var seen = new HashSet<Weather>();
            for (int i = 0; i < 4 * 3600; i++)
            {
                var previous = cycle.Current;
                cycle.Update(Frame(1f), Biome.Forest);
                seen.Add(cycle.Current);
                Assert.False(previous == Weather.Sunny && cycle.Current is Weather.Rainy or Weather.FoggyRain);
            }
            Assert.Equal(4, seen.Count);
        }

        [Fact]
        public void Changes_FadeIn()
        {
            var cycle = Create(Weather.Sunny);
            cycle.Update(Frame(1f), Biome.Forest);
            cycle.Set(Weather.Rainy);

            cycle.Update(Frame(WeatherCycle.FadeSeconds * 0.4f), Biome.Forest);
            Assert.InRange(cycle.RainAmount, 0.39f, 0.41f);
            Assert.False(cycle.IsRaining);

            cycle.Update(Frame(WeatherCycle.FadeSeconds * 0.7f), Biome.Forest);
            Assert.Equal(1f, cycle.RainAmount);
            Assert.Equal(WeatherCycle.RainBrightness, cycle.Brightness);
        }

        [Theory]
        [InlineData(Biome.Forest, Weather.Rainy, 1f, 0f)]
        [InlineData(Biome.Desert, Weather.Overcast, 0f, 0f)]
        [InlineData(Biome.TundraForest, Weather.Rainy, 0f, 1f)]
        public void ItRainsInTheForest_AndSnowsInTheTundra(Biome biome, Weather expected, float rain, float snow)
        {
            var cycle = Create(Weather.Rainy);
            cycle.Update(Frame(1f), biome);
            Assert.Equal(expected, cycle.Local);
            Assert.Equal((rain, snow), (cycle.RainAmount, cycle.SnowAmount)); // at once after loading, without a fade

            cycle.Update(Frame(1f), null); // in a cave, or up a mountain
            Assert.Equal(expected, cycle.Local);
            Assert.Equal((rain, snow), (cycle.RainAmount, cycle.SnowAmount));
        }

        [Fact]
        public void Rain_FadesIntoSnow_WhenEnteringTheTundra()
        {
            var cycle = Create(Weather.Rainy);
            cycle.Update(Frame(1f), Biome.Forest);

            cycle.Update(Frame(WeatherCycle.FadeSeconds * 0.4f), Biome.TundraForest);
            Assert.InRange(cycle.RainAmount, 0.59f, 0.61f);
            Assert.InRange(cycle.SnowAmount, 0.39f, 0.41f);
            Assert.Equal(WeatherCycle.RainBrightness, cycle.Brightness);
        }

        [Theory]
        [InlineData(Biome.Forest, Weather.FoggyRain, 1f, 0f, 1f)]
        [InlineData(Biome.TundraForest, Weather.FoggyRain, 0f, 1f, 1f)]
        [InlineData(Biome.Desert, Weather.Overcast, 0f, 0f, 0f)]
        [InlineData(Biome.Void, Weather.Overcast, 0f, 0f, 0f)]
        public void FoggyRain_IsRainOrSnowWithFog(Biome biome, Weather expected, float rain, float snow, float fog)
        {
            var cycle = Create(Weather.FoggyRain);
            cycle.Update(Frame(1f), biome);
            Assert.Equal(expected, cycle.Local);
            Assert.Equal((rain, snow, fog), (cycle.RainAmount, cycle.SnowAmount, cycle.FogAmount));
        }

        [Fact]
        public void Fog_FadesOut_WhileItKeepsRaining()
        {
            var cycle = Create(Weather.FoggyRain);
            cycle.Update(Frame(1f), Biome.Forest);
            cycle.Set(Weather.Rainy);

            cycle.Update(Frame(WeatherCycle.FadeSeconds * 0.4f), Biome.Forest);
            Assert.InRange(cycle.FogAmount, 0.59f, 0.61f);
            Assert.Equal(1f, cycle.RainAmount);

            cycle.Update(Frame(WeatherCycle.FadeSeconds * 0.7f), Biome.Forest);
            Assert.Equal(0f, cycle.FogAmount);
        }

        [Fact]
        public void Fog_EndsAtTheGroundWaterAndRoofs_AndStaysOutOfHousesAndCaves()
        {
            var map = CreateMap();
            SetGround(map, 91, 55); // a roof on screen
            SetGround(map, 92, 20); // another far above it
            map.GetTileAt(93, 57).Water = 100;
            for (int y = 50; y < GroundRow; y++) map.GetBackgroundTileAt(94, y).TileId = (int)TileType.Dirt; // a wall without a roof

            var veil = FogManager.GetVeil(map, new Rectangle(90, 45, 5, 20)).Where(part => part.Amount == 1f)
                .ToDictionary(part => part.Area.X / Tile, part => (part.Area.Top / Tile, part.Area.Bottom / Tile));

            Assert.Equal((45, GroundRow + 1), veil[90]); // the block it ends at is covered too
            Assert.Equal((45, 56), veil[91]);
            Assert.False(veil.ContainsKey(92));
            Assert.Equal((45, 58), veil[93]);
            Assert.Equal((45, 50), veil[94]);
            Assert.Empty(FogManager.GetVeil(map, new Rectangle(90, GroundRow + 2, 5, 20)));
        }

        [Fact]
        public void Fog_ThinsOutBelowARoof_ButDoesntPassWalls()
        {
            var map = CreateMap();
            for (int x = 90; x < 115; x++) SetGround(map, x, 50);
            for (int y = 51; y < GroundRow; y++) map.GetBackgroundTileAt(112, y).TileId = (int)TileType.Dirt;

            float GetAmount(int x, int y, Rectangle visible) =>
                FogManager.GetVeil(map, visible).Where(part => part.Area.Contains(x * Tile, y * Tile)).Sum(part => part.Amount);
            var screen = new Rectangle(80, 45, 40, 20);
            float step = 1f / FogManager.Reach;

            Assert.Equal(1f, GetAmount(89, 55, screen));
            Assert.Equal(1f - step, GetAmount(90, 55, screen), 0.001f);
            Assert.Equal(1f - 3 * step, GetAmount(92, 55, screen), 0.001f);
            Assert.Equal(1f - 3 * step, GetAmount(92, GroundRow, screen), 0.001f); // the ground, like the air above it
            Assert.Equal(0f, GetAmount(92, GroundRow + 1, screen));
            Assert.Equal(0f, GetAmount(100, 55, screen));
            Assert.Equal(0f, GetAmount(112, 55, screen));
            Assert.Equal(0f, GetAmount(111, 55, screen)); // the wall keeps out what comes from the right
            Assert.Equal(1f - 3 * step, GetAmount(92, 55, new Rectangle(91, 45, 20, 20)), 0.001f); // the same when the open sky is off the screen
        }

        [Fact]
        public void Fog_HasBanks_AndRepeatsWithoutSeams()
        {
            const int size = FogManager.TextureSize;
            var density = FogManager.CreateDensity(new Random(1));

            Assert.All(density, value => Assert.InRange(value, FogManager.MinDensity, 1f));
            Assert.True(density.Max() - density.Min() > 0.5f);
            for (int i = 0; i < size; i++)
            {
                Assert.InRange(density[i * size] - density[i * size + size - 1], -0.1f, 0.1f);
                Assert.InRange(density[i] - density[(size - 1) * size + i], -0.1f, 0.1f);
            }
        }

        [Fact]
        public void Weather_IsSavedWithTheWorld()
        {
            var map = TestHelper.CreateTestMap(1, 1);
            SaveDataManager.SaveGame(new WorldData { WorldWidth = 1, WorldHeight = 1, Weather = Weather.Rainy, WeatherTimeLeft = 42f },
                new Dictionary<int, Chunk> { { 1, map.Chunks[0] } });

            var data = SaveDataManager.LoadGame();
            Assert.Equal(Weather.Rainy, data.Weather);
            Assert.Equal(42f, data.WeatherTimeLeft);
        }

        [Fact]
        public void WeatherFromAnOlderOrBrokenSave_IsSunny()
        {
            var data = System.Text.Json.JsonSerializer.Deserialize<WorldData>("{\"WorldHeight\":24,\"WorldWidth\":48}")!;
            foreach (var weather in new[] { data.Weather, (Weather)99 })
            {
                var cycle = Create(Weather.Rainy);
                cycle.Restore(weather, data.WeatherTimeLeft);
                Assert.Equal(Weather.Sunny, cycle.Current);
                Assert.Equal(1f, cycle.Brightness);
                Assert.True(cycle.TimeLeft > 60f);
            }
        }

        /// <summary>With the light the game really puts on the tiles, at each moment the sun is up.</summary>
        [Theory]
        [InlineData(Weather.Sunny, false)]
        [InlineData(Weather.Overcast, false)]
        [InlineData(Weather.Rainy, true)]
        [InlineData(Weather.FoggyRain, true)]
        public void Zombies_AppearOnTheSurfaceDuringTheDay_OnlyWhileItRains(Weather weather, bool expected)
        {
            var map = CreateMap();
            map.weather.Restore(weather, 1000f);
            foreach (float time in new[] { DayNightCycle.Sunrise, 0.3f, 0.5f, 0.745f })
            {
                map.dayNight.TimeOfDay = time;
                map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Surface, 0, map.weather.Sunlight);
                var mobs = new MobManager(map, null, null, new Random(1));
                Assert.Equal(expected, mobs.TryFindSpawnPosition(Zombie, Screen, Persistence, out _));
            }
        }

        [Theory]
        [InlineData(Weather.Rainy, Biome.Forest, 0.5f, TileType.Dirt, true)]
        [InlineData(Weather.FoggyRain, Biome.Forest, 0.5f, TileType.Dirt, true)]
        [InlineData(Weather.Rainy, Biome.Forest, 0f, TileType.Dirt, true)]
        [InlineData(Weather.Overcast, Biome.Forest, 0f, TileType.Dirt, false)]
        [InlineData(Weather.Sunny, Biome.Forest, 0f, TileType.Dirt, false)]
        [InlineData(Weather.Rainy, Biome.TundraForest, 0f, TileType.Snow, false)]
        [InlineData(Weather.Rainy, Biome.Forest, 0f, TileType.Snow, false)] // the tundra next to a rainy forest
        public void RaincoatZombie_OnlyAppearsInTheForestWhileItRains(Weather weather, Biome playerBiome, float time, TileType ground, bool expected)
        {
            var raincoatZombie = DataLoader.LoadMobs(Global.ReferenceItems)[(int)Mobs.RaincoatZombie];
            Assert.Equal((int)Mobs.RaincoatZombie, raincoatZombie.Id);
            var map = TestHelper.CreateTestMap(6, 4, GroundRow);
            for (int y = GroundRow; y < map.TilesHigh; y++)
                for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, y), (int)ground);
            map.dayNight.TimeOfDay = time;
            map.weather.Restore(weather, 1000f);
            map.weather.Update(Frame(1 / 60f), playerBiome);
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, map.TilesWide, map.TilesHigh), Layer.Surface, 0, map.weather.Sunlight);

            var mobs = new MobManager(map, null, null, new Random(1));
            Assert.Equal(expected, Enumerable.Range(0, 20).Any(_ => mobs.TryFindSpawnPosition(raincoatZombie, Screen, Persistence, out Vector2 _)));
        }

        /// <summary>A zombie on the surface, just before sunrise.</summary>
        private static (Map.Map Map, Func<bool> IsRetreating) StartBeforeSunrise(Weather weather)
        {
            var map = CreateMap();
            map.GroundLevel = GroundRow;
            var player = new Player();
            player.SetPosition(new Vector2(110 * Tile, (GroundRow - 3) * Tile));
            map.weather.Restore(weather, 1000f);
            map.dayNight.TimeOfDay = DayNightCycle.Sunrise - 0.01f;
            var mobs = new MobManager(map, player, null);
            var zombie = mobs.Spawn(Zombie, new Vector2(90 * Tile, GroundRow * Tile - Zombie.HitboxHeight));
            return (map, () =>
            {
                mobs.Update(Frame(1 / 60f), Screen, Persistence);
                return zombie.IsRetreating;
            });
        }

        [Theory]
        [InlineData(Weather.Sunny, true)]
        [InlineData(Weather.Overcast, false)]
        [InlineData(Weather.Rainy, false)]
        public void AtSunrise_ZombiesOnlyLeaveUnderAClearSky(Weather weather, bool expected)
        {
            var (map, isRetreating) = StartBeforeSunrise(weather);
            Assert.False(isRetreating());

            map.dayNight.TimeOfDay = DayNightCycle.Sunrise;
            Assert.Equal(expected, isRetreating());
        }

        [Fact]
        public void DuringTheDay_ZombiesLeaveWhenTheSkyClears_NotWhenTheRainStops()
        {
            var (map, isRetreating) = StartBeforeSunrise(Weather.Rainy);
            map.dayNight.TimeOfDay = 0.5f;
            Assert.False(isRetreating());
            map.weather.Restore(Weather.Overcast, 1000f);
            Assert.False(isRetreating());
            map.weather.Restore(Weather.Sunny, 1000f);
            Assert.True(isRetreating());
            map.weather.Restore(Weather.Overcast, 1000f);
            Assert.False(isRetreating());
        }

        [Fact]
        public void Rain_FallsAtDifferentAngles_UntilItReachesABlock()
        {
            var map = CreateMap();
            for (int x = 90; x < 100; x++) SetGround(map, x, 55); // a roof
            var rain = new RainManager(map, new Random(1));

            for (int i = 0; i < 180; i++)
            {
                rain.Update(Frame(1 / 25f), Screen, 1f); // the longest frames there are
                Assert.All(rain.Drops, drop => Assert.False(map.GetTileAt((int)(drop.Position.X / Tile), (int)(drop.Position.Y / Tile)).IsSolid));
            }

            Assert.True(rain.Drops.Count > 50);
            Assert.True(rain.Drops.Max(drop => drop.Position.Y) > (GroundRow - 2) * Tile, "should reach the ground");
            var slants = rain.Drops.Select(drop => MathF.Atan2(drop.Velocity.X, drop.Velocity.Y)).ToList();
            Assert.All(slants, slant => Assert.InRange(slant, -RainManager.MaxAngle, RainManager.MaxAngle));
            Assert.True(slants.Max() - slants.Min() > 0.1f);

            for (int i = 0; i < 50; i++) rain.Update(Frame(1 / 25f), Screen, 0f);
            Assert.Empty(rain.Drops);
        }

        [Fact]
        public void Rain_StopsAtWater_WithoutAddingAny()
        {
            var map = CreateMap();
            for (int x = 0; x < map.TilesWide; x++) map.GetTileAt(x, GroundRow - 5).Water = 100;
            var rain = new RainManager(map, new Random(1));

            for (int i = 0; i < 100; i++) rain.Update(Frame(1 / 60f), Screen, 1f);

            Assert.All(rain.Drops, drop => Assert.True(drop.Position.Y < (GroundRow - 5) * Tile));
            Assert.All(Enumerable.Range(0, map.TilesWide), x => Assert.Equal(100, map.GetTileAt(x, GroundRow - 5).Water));
        }

        [Fact]
        public void Snow_FillsTheScreen_AlsoWhenTheCameraMoves_AndStopsAtBlocksAndWater()
        {
            var map = CreateMap();
            for (int x = 0; x < map.TilesWide; x++) map.GetTileAt(x, GroundRow - 1).Water = 100;
            var snow = new SnowManager(map, new Random(1));

            var screen = Screen;
            for (int i = 0; i < 300; i++)
            {
                snow.Update(Frame(1 / 25f), screen, 1f);
                // Each quarter of what is seen of the sky, at its left and right, top and bottom
                int halfWidth = screen.Width / 2, halfHeight = 7 * Tile;
                foreach (int x in new[] { screen.Left, screen.Left + halfWidth })
                    foreach (int y in new[] { screen.Top, screen.Top + halfHeight })
                        Assert.InRange(snow.Flakes.Count(flake => new Rectangle(x, y, halfWidth, halfHeight).Contains(flake.Position)), 1, 40);
                screen.X += i < 150 ? 10 : -10;
            }
            Assert.All(snow.Flakes, flake => Assert.True(flake.Position.Y < (GroundRow - 1) * Tile));

            for (int i = 0; i < 300; i++) snow.Update(Frame(1 / 25f), screen, 0f);
            Assert.Empty(snow.Flakes);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ItDoesntRainInCaves(bool hasWall)
        {
            var map = CreateMap();
            for (int x = 0; x < map.TilesWide; x++)
            {
                if (!hasWall) SetGround(map, x, 20); // only a ceiling, far above the screen
                else for (int y = 0; y < GroundRow; y++) map.GetBackgroundTileAt(x, y).TileId = (int)TileType.Dirt;
            }
            var rain = new RainManager(map, new Random(1));

            var snow = new SnowManager(map, new Random(1));

            for (int i = 0; i < 60; i++)
            {
                rain.Update(Frame(1 / 60f), Screen, 1f);
                snow.Update(Frame(1 / 60f), Screen, 1f);
            }

            Assert.Empty(rain.Drops);
            Assert.Empty(snow.Flakes);
        }
    }
}
