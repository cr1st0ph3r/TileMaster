using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>When the events of the world start and end, and what the nightmare does. The witch has her own tests.</summary>
    public class WorldEventTests : IDisposable
    {
        private const string World = "World event test";
        private const float Day = 0.5f, Night = 0.9f;
        private const int Level = 10;

        public void Dispose()
        {
            SaveDataManager.CurrentWorld = SaveDataManager.FirstWorld;
            File.Delete(Path.Combine(Global.SaveDataFolderName, World + ".tlm"));
        }

        /// <summary>A random number generator that always gives the same.</summary>
        private class FixedRandom(double value) : Random
        {
            public override double NextDouble() => value;
        }

        private static (DayNightCycle Clock, WorldEventManager Events) Create(Random random)
        {
            var clock = new DayNightCycle { TimeOfDay = Day };
            return (clock, new WorldEventManager(clock, random));
        }

        private static void GoTo(DayNightCycle clock, WorldEventManager events, float time, int level = Level)
        {
            clock.TimeOfDay = time;
            events.Update(level);
        }

        [Theory]
        [InlineData(9, 0, WorldEvent.None)]
        [InlineData(10, 0, WorldEvent.Nightmare)]
        [InlineData(10, 0.099, WorldEvent.Nightmare)]
        [InlineData(10, 0.1, WorldEvent.None)]
        [InlineData(30, 0.05, WorldEvent.Nightmare)]
        public void Nightmare_NeedsLuckAndLevel(int level, double roll, WorldEvent expected)
        {
            var (clock, events) = Create(new FixedRandom(roll));
            GoTo(clock, events, Night, level);
            Assert.Equal(expected, events.Current);
        }

        [Fact]
        public void Nightmare_ComesOnOneOfTenNights()
        {
            const int Nights = 10000;
            var (clock, events) = Create(new Random(1));
            int nightmares = 0;
            events.Started += _ => nightmares++;
            for (int i = 0; i < Nights; i++)
            {
                GoTo(clock, events, Night);
                // Only dusk counts, not every moment of the night
                GoTo(clock, events, 0.1f);
                GoTo(clock, events, Day);
            }
            Assert.InRange(nightmares, Nights * 0.09, Nights * 0.11);
        }

        [Fact]
        public void Nightmare_LastsFromDuskToDawn()
        {
            var (clock, events) = Create(new FixedRandom(0));
            var log = new List<string>();
            events.Started += worldEvent => log.Add($"{worldEvent} started");
            events.Ended += worldEvent => log.Add($"{worldEvent} ended");

            clock.TimeOfDay = DayNightCycle.Sunset - 0.001f;
            events.Update(Level);
            Assert.Empty(log);
            bool wasOver = false;
            for (int second = 0; second < DayNightCycle.NightSeconds + 10; second++)
            {
                clock.Advance(1f);
                events.Update(Level);
                Assert.Equal(clock.IsSunUp ? WorldEvent.None : WorldEvent.Nightmare, events.Current);
                wasOver |= log.Count == 2;
            }
            Assert.True(wasOver);
            Assert.Equal(new[] { "Nightmare started", "Nightmare ended" }, log);
        }

        /// <summary>Who reaches the level in the middle of a night waits for the next dusk.</summary>
        [Fact]
        public void LevelTen_AtNight_StartsNothing()
        {
            var (clock, events) = Create(new FixedRandom(0));
            GoTo(clock, events, Night, 9);
            GoTo(clock, events, 0.95f, 10);
            Assert.Equal(WorldEvent.None, events.Current);
        }

        [Fact]
        public void Start_OnlyWorksAtNight()
        {
            var (clock, events) = Create(new FixedRandom(1));
            Assert.False(events.Start(WorldEvent.Nightmare));
            clock.TimeOfDay = Night;
            Assert.True(events.Start(WorldEvent.Nightmare));
            events.Update(1);
            Assert.Equal(WorldEvent.Nightmare, events.Current);
            GoTo(clock, events, Day);
            Assert.Equal(WorldEvent.None, events.Current);
        }

        /// <summary>Neither luck nor level, and only once.</summary>
        [Theory]
        [InlineData(Day)]
        [InlineData(Night)]
        public void Planned_StartsAtTheNextDusk(float drunkAt)
        {
            var (clock, events) = Create(new FixedRandom(1));
            GoTo(clock, events, drunkAt, 1);
            events.Plan(WorldEvent.Nightmare);
            events.Update(1);
            Assert.Equal(WorldEvent.None, events.Current);
            GoTo(clock, events, Day, 1);
            GoTo(clock, events, Night, 1);
            Assert.Equal(WorldEvent.Nightmare, events.Current);
            Assert.Equal(WorldEvent.None, events.Planned);
            GoTo(clock, events, Day, 1);
            GoTo(clock, events, Night, 1);
            Assert.Equal(WorldEvent.None, events.Current);
        }

        [Theory]
        [InlineData(Night, WorldEvent.Nightmare, WorldEvent.Nightmare)]
        [InlineData(Night, WorldEvent.None, WorldEvent.None)]
        [InlineData(Night, (WorldEvent)99, WorldEvent.None)]
        [InlineData(Day, WorldEvent.Nightmare, WorldEvent.None)]
        public void Restore_IsNoNewDusk(float time, WorldEvent saved, WorldEvent expected)
        {
            var (clock, events) = Create(new FixedRandom(0));
            clock.TimeOfDay = time;
            events.Restore(saved);
            events.Update(Level);
            Assert.Equal(expected, events.Current);
        }

        [Fact]
        public void Event_IsSavedWithTheWorld()
        {
            SaveDataManager.CurrentWorld = World;
            Directory.CreateDirectory(Global.SaveDataFolderName);
            var map = TestHelper.CreateTestMap();
            map.explored.Reset(map.TilesWide, map.TilesHigh);
            map.dayNight.TimeOfDay = Night;
            map.events.Start(WorldEvent.Nightmare);
            map.events.Plan(WorldEvent.Nightmare);
            map.mapManager.SaveMap();

            var loaded = new Map.Map();
            loaded.mapManager.LoadMap();
            Assert.Equal(WorldEvent.Nightmare, loaded.events.Current);
            Assert.Equal(WorldEvent.Nightmare, loaded.events.Planned);
        }

        [Fact]
        public void Nightmare_DoublesTheSpawnRate_OfEnemiesOnly()
        {
            const int Tile = 16, GroundRow = 60, Tries = 1500;
            var map = TestHelper.CreateTestMap(6, 4, 80);
            for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, GroundRow), (int)TileType.DirtWithGrass);
            foreach (var chunk in map.Chunks) foreach (var tile in chunk.Tiles) tile.SetColor(98, 98, 98);
            map.dayNight.TimeOfDay = Night;
            var screen = new Rectangle(80 * Tile, 45 * Tile, 32 * Tile, 20 * Tile);
            var persistence = new Rectangle(50 * Tile, 25 * Tile, 92 * Tile, 60 * Tile);

            int Count(Mobs id)
            {
                Global.ReferenceMobs = new List<ReferenceMob> { DataLoader.LoadMobs(Global.ReferenceItems)[(int)id] };
                var mobs = new MobManager(map, null, null, new Random(1));
                int count = 0;
                for (int i = 0; i < Tries; i++)
                {
                    mobs.Update(new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(10)), screen, persistence);
                    count += mobs.Mobs.Count;
                    mobs.Clear();
                }
                return count;
            }

            var before = Global.ReferenceMobs;
            try
            {
                int zombies = Count(Mobs.Zombie), snails = Count(Mobs.Snail);
                map.events.Start(WorldEvent.Nightmare);
                Assert.InRange(Count(Mobs.Zombie) / (double)zombies, 1.7, 2.3);
                Assert.Equal(snails, Count(Mobs.Snail));
            }
            finally
            {
                Global.ReferenceMobs = before;
            }
        }

        [Fact]
        public void Command_StartsAndEndsIt_OnlyAtNight()
        {
            var map = TestHelper.CreateTestMap();
            var player = new Player();
            var commands = new CommandManager(map, player, new MobManager(map, player, null, new Random(1)));
            var messages = new List<string>();
            map.Notified += (message, _, _) => messages.Add(message);

            commands.Run("set event nightmare", Point.Zero);
            Assert.Equal(WorldEvent.None, map.events.Current);
            Assert.Contains("at night", Assert.Single(messages));

            map.dayNight.TimeOfDay = Night;
            commands.Run("set event nightmare", Point.Zero);
            Assert.Equal(WorldEvent.Nightmare, map.events.Current);
            commands.Run("set event none", Point.Zero);
            Assert.Equal(WorldEvent.None, map.events.Current);
            commands.Run("set event party", Point.Zero);
            Assert.Equal("Usage: set event <none|nightmare>", messages[^1]);
        }
    }
}
