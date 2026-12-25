using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The logic of the game must do the same at any framerate.</summary>
    public class FixedStepTests : IDisposable
    {
        private const int GroundRow = 40;
        private readonly GameState _previousState = Game._state;

        public FixedStepTests()
        {
            TestHelper.Initialize();
            Game._state = GameState.Running;
        }

        public void Dispose() => Game._state = _previousState;

        private class TestPlayer : Player
        {
            public TestPlayer(Vector2 start)
            {
                // Physics only needs the texture size, so skip the constructor that requires a graphics device
                Texture = (Texture2D)RuntimeHelpers.GetUninitializedObject(typeof(Texture2D));
                GC.SuppressFinalize(Texture);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                typeof(Texture2D).GetField("width", flags)!.SetValue(Texture, 32);
                typeof(Texture2D).GetField("height", flags)!.SetValue(Texture, 42);
                var animations = new[] { "Idle", "Walk", "Jump", "Fall" }.ToDictionary(name => name, _ => new Animation(Texture, 1));
                typeof(Player).GetField("_animations", flags)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                Teleport(start);
            }
        }

        /// <summary>Flat ground with a step two tiles high.</summary>
        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap(3, 2);
            for (int x = 0; x < Global.MapWidth; x++)
            {
                for (int y = x < 30 ? GroundRow : GroundRow - 2; y < Global.MapHeight; y++)
                {
                    var tile = map.GetTileAt(x, y);
                    tile.TileId = (int)TileType.Dirt;
                    tile.IsOccupied = tile.IsSolid = true;
                }
            }
            return map;
        }

        /// <summary>Runs frames of the same length until there have been enough steps.</summary>
        /// <param name="step">Gets the number of the step, from 0.</param>
        private static void RunFrames(double fps, int steps, Action<int, GameTime> step)
        {
            var clock = new FixedStepClock();
            for (int done = 0; done < steps;)
            {
                clock.Add(TimeSpan.FromSeconds(1 / fps));
                while (done < steps && clock.TryStep(out var time)) step(done++, time);
            }
        }

        /// <summary>Where the player, a zombie that chases them and an arrow are after each step.</summary>
        private static List<Vector2> Play(double fps)
        {
            var map = CreateMap();
            var player = new TestPlayer(new Vector2(20 * Global.TileSize, GroundRow * Global.TileSize - 42));
            Global.ReferenceMobs = DataLoader.LoadMobs(DataLoader.LoadItems(null));
            var zombie = new Mob();
            zombie.Load(null, new Vector2(5 * Global.TileSize, (GroundRow - 4) * Global.TileSize), Global.ReferenceMobs.First(mob => mob.Name == "Zombie"));
            zombie.Target = player;
            var arrow = new Projectile(Global.ReferenceItems.First(item => item.IsAmmo && item.AffectedByGravity), player.GetPosition(), new Vector2(500, -400), 5000, 0, 0);

            var path = new List<Vector2>();
            RunFrames(fps, 180, (i, time) =>
            {
                player.Update(time, map, i < 120 ? new KeyboardState(Keys.D, Keys.Space) : new KeyboardState(Keys.A));
                zombie.Update(time, map);
                arrow.Update(time, map);
                path.AddRange(new[] { player.GetPosition(), zombie.GetPosition(), arrow.GetPosition() });
            });
            return path;
        }

        [Fact]
        public void EverythingMovesExactlyTheSame_AtAnyFramerate()
        {
            var expected = Play(60);
            Assert.True(expected.Where((_, i) => i % 3 == 0).Select(p => p.X).Distinct().Count() > 50, "the player did not move");
            Assert.True(expected.Where((_, i) => i % 3 == 1).Select(p => p.X).Distinct().Count() > 50, "the zombie did not move");

            foreach (double fps in new[] { 12.0, 30, 59.94, 75, 144, 240, 1000 }) Assert.Equal(expected, Play(fps));
        }

        [Theory]
        [InlineData(12)]
        [InlineData(30)]
        [InlineData(59.94)]
        [InlineData(60)]
        [InlineData(144)]
        [InlineData(240)]
        [InlineData(1000)]
        public void TenSeconds_AreSixHundredSteps(double fps)
        {
            var clock = new FixedStepClock();
            int steps = 0;
            for (int frame = 0; frame < Math.Round(10 * fps); frame++)
            {
                clock.Add(TimeSpan.FromSeconds(1 / fps));
                while (clock.TryStep(out var time))
                {
                    steps++;
                    Assert.Equal(FixedStepClock.Step, time.ElapsedGameTime);
                }
                Assert.InRange(clock.Alpha, 0f, 1f);
            }
            Assert.InRange(steps, 599, 600);
        }

        [Fact]
        public void KeyTappedBetweenTwoSteps_CountsInTheNextOne_Once()
        {
            var input = new StepInput();
            input.SetKeyboard(new KeyboardState(Keys.D, Keys.Space));
            input.SetKeyboard(new KeyboardState(Keys.D));

            var first = input.TakeKeyboard();
            Assert.True(first.IsKeyDown(Keys.Space) && first.IsKeyDown(Keys.D));
            var second = input.TakeKeyboard(); // in the same frame
            Assert.True(second.IsKeyUp(Keys.Space) && second.IsKeyDown(Keys.D));
        }

        [Fact]
        public void Click_CountsInOneStep_ButHoldingInAll()
        {
            var input = new StepInput();
            input.SetUse(isHeld: true, isClicked: true);
            Assert.True(input.TakeUse(out bool isClick) && isClick);
            Assert.True(input.TakeUse(out isClick));
            Assert.False(isClick);

            // Pressed and released without a step in between
            input.SetUse(isHeld: false, isClicked: false);
            input.SetUse(isHeld: true, isClicked: true);
            input.SetUse(isHeld: false, isClicked: false);
            Assert.True(input.TakeUse(out isClick) && isClick);
            Assert.False(input.TakeUse(out _));

            input.SetUse(isHeld: true, isClicked: true);
            input.Clear();
            Assert.False(input.TakeUse(out _));
        }

        [Fact]
        public void Entities_AreDrawnBetweenTheirLastTwoSteps_UnlessTheyTeleport()
        {
            var entity = new Entity.Entity();
            entity.Teleport(new Vector2(100, 50));
            entity.SetDrawMoment(0.5f);
            Assert.Equal(new Vector2(100, 50), entity.DrawPosition);

            entity.RememberPosition();
            entity.SetPosition(new Vector2(110, 50));
            entity.SetDrawMoment(0f);
            Assert.Equal(new Vector2(100, 50), entity.DrawPosition);
            entity.SetDrawMoment(0.25f);
            Assert.Equal(new Vector2(102.5f, 50), entity.DrawPosition);
            Assert.Equal(new Vector2(110, 50), entity.GetPosition());

            entity.Teleport(new Vector2(900, 50));
            Assert.Equal(new Vector2(900, 50), entity.DrawPosition);
            entity.SetDrawMoment(0.25f);
            Assert.Equal(new Vector2(900, 50), entity.DrawPosition);
        }
    }
}
