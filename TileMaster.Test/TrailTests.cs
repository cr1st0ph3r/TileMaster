using Microsoft.Xna.Framework;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class TrailTests
    {
        private static readonly GameTime Frame = new GameTime(TimeSpan.Zero, FixedStepClock.Step);

        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly TrailManager _trails = new TrailManager(new Random(1));

        private static Item Get(Items item) => Global.ReferenceItems.Single(i => i.Id == (int)item);

        private static Trail CreateTrail() => new Trail { Colors = new List<string> { "Black", "Indigo" }, Width = 8, Seconds = 0.5f, Spacing = 2 };

        [Fact]
        public void Particles_StayWithinTheWidthOfThePath()
        {
            _trails.Add(CreateTrail(), new Vector2(100, 200), new Vector2(1100, 200));

            Assert.InRange(_trails.Particles.Count, 500, 501);
            Assert.All(_trails.Particles, particle =>
            {
                Assert.InRange(particle.Position.X, 100f, 1100f);
                Assert.InRange(particle.Position.Y, 196f, 204f);
                Assert.Contains(particle.Color, new[] { Color.Black, Color.Indigo });
            });
        }

        [Fact]
        public void SlowProjectiles_LeaveAsManyForEachPixel()
        {
            for (int x = 0; x < 1000; x++) _trails.Add(CreateTrail(), new Vector2(x, 0), new Vector2(x + 1, 0));
            Assert.InRange(_trails.Particles.Count, 430, 570);
        }

        [Fact]
        public void WithoutMoving_NothingIsLeft()
        {
            _trails.Add(CreateTrail(), new Vector2(5, 5), new Vector2(5, 5));
            Assert.Empty(_trails.Particles);
        }

        [Fact]
        public void Particles_WaitForTheProjectile_FadeAndDisappear()
        {
            _trails.Add(CreateTrail(), Vector2.Zero, new Vector2(100, 0));
            Assert.All(_trails.Particles.Where(p => p.Position.X > 1), particle => Assert.Equal(0f, particle.Opacity));

            _trails.Update(Frame);
            Assert.All(_trails.Particles, particle => Assert.True(particle.Opacity > 0f));
            float before = _trails.Particles.Sum(p => p.Opacity);
            _trails.Update(Frame);
            Assert.True(_trails.Particles.Sum(p => p.Opacity) < before);

            for (int i = 0; i < 32; i++) _trails.Update(Frame);
            Assert.Empty(_trails.Particles);
        }

        [Fact]
        public void Projectile_TellsItsWholePath_AlsoTheStepInWhichItHits()
        {
            for (int y = 0; y < _map.TilesHigh; y++) _map.SetTile(_map.GetTileAt(24, y), (int)TileType.Stone);
            var projectiles = new ProjectileManager(_map, new Player(), new List<Mob>());
            var path = new List<(Vector2 From, Vector2 To)>();
            projectiles.Moved += (_, from, to) => path.Add((from, to));
            projectiles.Add(new Projectile(Get(Items.VoidArrow), new Vector2(325, 325), new Vector2(1200, 0), 1600, 1, 0));
            for (int i = 0; i < 30; i++) projectiles.Update(Frame);

            var arrow = Assert.Single(projectiles.Projectiles);
            Assert.True(arrow.IsStuck);
            // And nothing while it is stuck
            Assert.InRange(path.Count, 2, 5);
            for (int i = 1; i < path.Count; i++) Assert.Equal(path[i - 1].To, path[i].From);
            Assert.Equal(arrow.GetRectangle().Center.ToVector2(), path[^1].To);
        }

        [Fact]
        public void OnlyTheVoidArrow_HasATrail()
        {
            Assert.NotNull(Get(Items.VoidArrow).Trail);
            Assert.Null(Get(Items.WoodenArrow).Trail);
            Assert.Null(Get(Items.FireArrow).Trail);
        }

        [Theory]
        [InlineData("[ ]", 8, 1, 1)]
        [InlineData("[ \"Blackk\" ]", 8, 1, 1)]
        [InlineData("[ \"Black\" ]", 0, 1, 1)]
        [InlineData("[ \"Black\" ]", 8, 0, 1)]
        [InlineData("[ \"Black\" ]", 8, 1, 0)]
        public void InvalidTrails_AreReported(string colors, int width, int seconds, int spacing)
        {
            string json = $"[{{ \"Id\": 0, \"Name\": \"Test\", \"IsAmmo\": true, \"Trail\": {{ \"Colors\": {colors}, \"Width\": {width}, \"Seconds\": {seconds}, \"Spacing\": {spacing} }} }}]";
            Assert.Throws<InvalidDataException>(() => DataLoader.ParseItems(json));
        }
    }
}
