using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class MapEdgeTests
    {
        private const int Tile = 16;
        private const int PlayerWidth = 18;
        private const int PlayerHeight = 42;
        private const int GroundRow = 50;

        private readonly Map.Map _map = TestHelper.CreateTestMap(2, 2);
        private static int MapRight => Global.MapWidth * Tile;
        private static int MapBottom => Global.MapHeight * Tile;

        private class TestPlayer : Player
        {
            public TestPlayer(float x, float y)
            {
                var animations = new Dictionary<string, Animation>();
                foreach (var name in new[] { "Idle", "Walk", "Jump", "Fall" })
                    animations.Add(name, new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                SetPosition(new Vector2(x, y));
            }

            protected override bool HasHitbox => true;
        }

        private void AddGround()
        {
            for (int x = 0; x < Global.MapWidth; x++) _map.SetTile(_map.GetTileAt(x, GroundRow), (int)TileType.Stone);
        }

        private void Run(Player player, int fps, float seconds, params Keys[] keys)
        {
            var frame = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / fps));
            for (int i = 0; i < seconds * fps; i++)
            {
                player.Update(frame, _map, new KeyboardState(keys));
                var bounds = player.GetRectangle();
                Assert.True(new Rectangle(0, 0, MapRight, MapBottom).Contains(bounds), $"outside the map at {bounds}");
            }
        }

        [Theory]
        [InlineData(Keys.A, 30)]
        [InlineData(Keys.A, 144)]
        [InlineData(Keys.D, 30)]
        [InlineData(Keys.D, 144)]
        public void Sides_StopThePlayer_WhoCanWalkBack(Keys towards, int fps)
        {
            AddGround();
            bool left = towards == Keys.A;
            float edge = left ? 0 : MapRight - PlayerWidth;
            var player = new TestPlayer(left ? 100 : MapRight - 100, GroundRow * Tile - PlayerHeight);

            Run(player, fps, 1f, towards);
            Run(player, fps, 1f, towards, Keys.Space);
            Assert.InRange(Math.Abs(player.GetPosition().X - edge), 0, Tile);

            player.ApplyKnockback(new Vector2(left ? -600 : 600, -200));
            Run(player, fps, 1f);
            Assert.Equal(edge, player.GetPosition().X);

            Run(player, fps, 0.5f, left ? Keys.D : Keys.A);
            Assert.True(Math.Abs(player.GetPosition().X - edge) > 50);
        }

        [Theory]
        [InlineData(30)]
        [InlineData(144)]
        public void Bottom_HoldsThePlayer_WhoCanJump(int fps)
        {
            var player = new TestPlayer(300, MapBottom - 300);

            Run(player, fps, 2f);
            Assert.Equal(MapBottom - PlayerHeight, player.GetPosition().Y);
            Assert.True(player.IsOnSolidBlock);

            Run(player, fps, 0.2f, Keys.Space);
            Assert.True(player.GetPosition().Y < MapBottom - PlayerHeight - 20);
        }

        [Fact]
        public void Top_StopsThePlayer_WhoFallsBack()
        {
            AddGround();
            var player = new TestPlayer(300, 30);
            player.ApplyKnockback(new Vector2(0, -900));

            Run(player, 60, 0.1f);
            Run(player, 60, 3f);
            Assert.Equal(GroundRow * Tile - PlayerHeight, player.GetPosition().Y);
        }

        [Theory]
        [InlineData(-500, 700)]
        [InlineData(5000, 700)]
        [InlineData(300, 90000)]
        [InlineData(300, -500)]
        public void PlayerSavedOutside_IsBroughtBack(float x, float y)
        {
            var player = new TestPlayer(x, y);
            Run(player, 60, 2f);

            float before = player.GetPosition().X;
            Run(player, 60, 0.3f, x > 300 ? Keys.A : Keys.D);
            Assert.True(Math.Abs(player.GetPosition().X - before) > 30);
        }
    }
}
