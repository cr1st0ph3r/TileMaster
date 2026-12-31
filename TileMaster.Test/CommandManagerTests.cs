using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>What the typed commands do. How they are read is in <see cref="CommandTests"/>.</summary>
    public class CommandManagerTests
    {
        private static readonly Point Cursor = new Point(10, 12);

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new Player();
        private readonly MobManager _mobs;
        private readonly CommandManager _commands;
        private readonly List<string> _messages = new();

        public CommandManagerTests()
        {
            Global.ReferenceMobs = DataLoader.LoadMobs(Global.ReferenceItems);
            _mobs = new MobManager(_map, _player, null, new Random(1));
            _commands = new CommandManager(_map, _player, _mobs);
            _map.Notified += (message, _, _) => _messages.Add(message);
        }

        [Fact]
        public void AddItem_WithAnAmount_GoesToThePlayer()
        {
            _commands.Run("add item Stone 5", Cursor);

            Assert.Equal(5, new CraftingManager().GetTotalItemQuantity(_player, (int)Items.Stone));
            Assert.Equal("Added 5 Stone to the inventory", Assert.Single(_messages));
        }

        [Fact]
        public void AddItem_AtTheCursor_IsPlaced()
        {
            _commands.Run("add item stone cur", Cursor);

            Assert.Equal((int)TileType.Stone, _map.GetTileAt(Cursor.X, Cursor.Y).TileId);
            Assert.Equal(0, new CraftingManager().GetTotalItemQuantity(_player, (int)Items.Stone));
        }

        [Theory]
        [InlineData("set defeated 2 50", 50, 0)]
        [InlineData("set defeated all 7", 7, 7)]
        [InlineData("set defeated 999 50", 0, 0)]
        [InlineData("set defeated 2", 0, 0)]
        [InlineData("set defeated 2 -1", 0, 0)]
        public void SetDefeated_ChangesHowManyWereDefeated(string command, int zombies, int slimes)
        {
            _commands.Run(command, Cursor);

            Assert.Equal(zombies, _player.Records.Defeated.GetValueOrDefault((int)Mobs.Zombie));
            Assert.Equal(slimes, _player.Records.Defeated.GetValueOrDefault((int)Mobs.Slime));
            Assert.Single(_messages);
        }

        [Fact]
        public void AddTile_ChangesTheTile()
        {
            _commands.Run($"add tile {(int)TileType.Dirt} (3,4)", Cursor);

            Assert.Equal((int)TileType.Dirt, _map.GetTileAt(3, 4).TileId);
        }

        [Theory]
        [InlineData("add mob 0 3 cur", 3)]
        [InlineData("add mob 0 cur", 1)]
        [InlineData("add mob 14 2 cur roost", 2)]
        [InlineData("add mob 0 51 cur", 0)] // too many
        [InlineData("add mob 999 cur", 0)]
        [InlineData("add mob 0", 0)] // where?
        public void AddMob_AddsThem_OrTellsHow(string command, int expected)
        {
            _commands.Run(command, Cursor);

            Assert.Equal(expected, _mobs.Mobs.Count);
            Assert.Equal(expected == 0, _messages.Any(m => m.StartsWith("Usage: add mob")));
        }

        [Fact]
        public void Set_ChangesTheTimeAndTheWeather()
        {
            _commands.Run("set time 18:30", Cursor);
            _commands.Run("set weather rainy", Cursor);

            Assert.True(DayNightCycle.TryParseTime("18:30", out float expected));
            Assert.Equal(expected, _map.dayNight.TimeOfDay);
            Assert.Contains(_messages, m => m.StartsWith("Weather set to Rainy"));
        }

        [Fact]
        public void Set_CanMakeTheRainFoggy()
        {
            _commands.Run("set weather foggyrain", Cursor);

            Assert.Equal(Weather.FoggyRain, _map.weather.Current);
        }

        [Theory]
        [InlineData("add item lantren 2")]
        [InlineData("add item")]
        [InlineData("set time later")]
        [InlineData("set weather snowy")]
        [InlineData("add tile x (1,1)")]
        public void WrongCommands_AreAnswered(string command)
        {
            _commands.Run(command, Cursor);

            Assert.Single(_messages);
        }
    }
}
