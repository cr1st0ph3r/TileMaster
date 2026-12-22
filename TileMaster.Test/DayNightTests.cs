using System.Linq;
using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class DayNightTests
    {
        private static readonly Color Dusk = new Color(255, 158, 86);

        [Fact]
        public void Clock_FullCycle_TakesDayPlusNight()
        {
            var cycle = new DayNightCycle { TimeOfDay = DayNightCycle.Sunrise };

            for (int i = 0; i < (int)DayNightCycle.DaySeconds - 5; i++) cycle.Advance(1f);
            Assert.True(cycle.IsSunUp);
            for (int i = 0; i < 10; i++) cycle.Advance(1f);
            Assert.False(cycle.IsSunUp);
            for (int i = 0; i < (int)DayNightCycle.NightSeconds - 10; i++) cycle.Advance(1f);
            Assert.False(cycle.IsSunUp);
            for (int i = 0; i < 10; i++) cycle.Advance(1f);
            Assert.True(cycle.IsSunUp);
        }

        [Theory]
        [InlineData(1.25f, 0.25f)]
        [InlineData(-0.25f, 0.75f)]
        [InlineData(1f, 0f)]
        [InlineData(-1e-9f, 0f)]
        [InlineData(float.NaN, DayNightCycle.StartTime)]
        public void TimeOfDay_WrapsAround(float value, float expected)
        {
            Assert.Equal(expected, new DayNightCycle { TimeOfDay = value }.TimeOfDay, 4);
        }

        [Fact]
        public void Colors_ChangeSmoothlyThroughTheWholeDay()
        {
            var cycle = new DayNightCycle { TimeOfDay = 0.9999f };
            Color previous = cycle.Sunlight;
            Color previousSky = cycle.SkyHorizon;
            for (int i = 0; i <= 5000; i++)
            {
                cycle.TimeOfDay = i / 5000f;
                Assert.True(Difference(previous, cycle.Sunlight) <= 3, $"Sunlight jumps at {cycle}");
                Assert.True(Difference(previousSky, cycle.SkyHorizon) <= 3, $"Sky jumps at {cycle}");
                previous = cycle.Sunlight;
                previousSky = cycle.SkyHorizon;
            }
        }

        private static int Difference(Color a, Color b) =>
            new[] { a.R - b.R, a.G - b.G, a.B - b.B }.Max(System.Math.Abs);

        [Fact]
        public void Sunlight_IsWhiteAtNoon_OrangeAtDusk_BlueAtNight()
        {
            Assert.Equal(Color.White, new DayNightCycle { TimeOfDay = 0.5f }.Sunlight);

            Color dusk = new DayNightCycle { TimeOfDay = 0.745f }.Sunlight;
            Assert.True(dusk.R > dusk.G && dusk.G > dusk.B);

            Color night = new DayNightCycle { TimeOfDay = 0f }.Sunlight;
            Assert.True(night.B > night.R && night.B < 128);
        }

        [Fact]
        public void Sun_RisesOnTheLeft_PeaksAtNoon_SetsOnTheRight()
        {
            Vector2 At(float time) => new DayNightCycle { TimeOfDay = time }.SunDirection;

            Assert.Equal(-1f, At(DayNightCycle.Sunrise).X, 3);
            Assert.Equal(1f, At(0.5f).Y, 3);
            Assert.Equal(1f, At(DayNightCycle.Sunset).X, 3);
            Assert.Equal(-1f, At(0f).Y, 3);
        }

        [Theory]
        [InlineData("noon", true, 0.5f)]
        [InlineData("18:00", true, 0.75f)]
        [InlineData("6", true, 0.25f)]
        [InlineData("24:00", false, 0f)]
        [InlineData("12:60", false, 0f)]
        [InlineData("-3", false, 0f)]
        [InlineData("soon", false, 0f)]
        [InlineData("", false, 0f)]
        public void TryParseTime_ReadsNamesAndHours(string text, bool valid, float expected)
        {
            Assert.Equal(valid, DayNightCycle.TryParseTime(text, out float time));
            Assert.Equal(expected, time, 4);
        }

        [Fact]
        public void TimeOfDay_IsSavedWithTheWorld()
        {
            var map = TestHelper.CreateTestMap(1, 1);
            SaveDataManager.SaveGame(new WorldData { WorldWidth = 1, WorldHeight = 1, TimeOfDay = 0.8f },
                new System.Collections.Generic.Dictionary<int, Chunk> { { 1, map.Chunks[0] } });

            Assert.Equal(0.8f, SaveDataManager.LoadGame().TimeOfDay, 4);
        }

        [Fact]
        public void WorldData_FromAnOlderSave_StartsInTheMorning()
        {
            var data = System.Text.Json.JsonSerializer.Deserialize<WorldData>("{\"WorldHeight\":24,\"WorldWidth\":48}");

            Assert.Equal(DayNightCycle.StartTime, data!.TimeOfDay);
        }

        /// <summary>Ground from row 10 down with a sealed cave in it, seen from below the surface so only real sunlight counts.</summary>
        private static Map.Map CreateGround(Color sunlight, bool torch)
        {
            var map = TestHelper.CreateTestMap(2, 2);
            for (int x = 0; x < Global.MapWidth; x++)
            {
                for (int y = 10; y < Global.MapHeight; y++)
                {
                    bool cave = x >= 20 && x < 30 && y >= 30 && y < 35;
                    map.GetTileAt(x, y).IsSolid = !cave;
                }
            }
            if (torch)
            {
                map.GetTileAt(25, 32).PlacedItem = new Item { IsLightSource = true, LightIntensity = 1f, LightColor = new Color(255, 200, 100) };
            }
            map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, Global.MapWidth, Global.MapHeight), Layer.Caverns, 0, sunlight);
            return map;
        }

        [Fact]
        public void Lighting_OpenTilesTakeTheColorOfTheSun_CavesStayDark()
        {
            var map = CreateGround(Dusk, torch: false);

            Assert.Equal(Dusk, map.GetTileAt(5, 5).GetLight());
            Assert.Equal(Color.Black, map.GetTileAt(25, 32).GetLight());
        }

        [Fact]
        public void Lighting_TorchesKeepTheirColorAtNight()
        {
            var day = CreateGround(Color.White, torch: true);
            var night = CreateGround(new Color(44, 54, 92), torch: true);

            Assert.Equal(new Color(255, 200, 100), night.GetTileAt(25, 32).GetLight());
            Assert.Equal(day.GetTileAt(22, 32).GetLight(), night.GetTileAt(22, 32).GetLight());
        }

        [Fact]
        public void Lighting_FadesAtTheSameDepthDayAndNight()
        {
            var day = CreateGround(Color.White, torch: false);
            var night = CreateGround(new Color(100, 100, 100), torch: false);

            for (int y = 9; y < 16; y++)
            {
                Assert.InRange(night.GetTileAt(5, y).GetLight().R, day.GetTileAt(5, y).GetLight().R * 100 / 255 - 1, day.GetTileAt(5, y).GetLight().R * 100 / 255 + 1);
            }
        }

        [Fact]
        public void GetLightAt_UsesOpenTiles_AndIsNeverFullyDark()
        {
            var map = CreateGround(Dusk, torch: false);

            // Right above the ground: the darker solid tiles below don't count
            Color above = map.GetLightAt(new Vector2(5 * 16 + 8, 10 * 16 - 1));
            Assert.True(Difference(Dusk, above) <= 1);

            Color cave = map.GetLightAt(new Vector2(25 * 16 + 8, 32 * 16 + 8));
            Assert.True(cave.R > 0 && cave.R == cave.G && cave.G == cave.B);
        }
    }
}
