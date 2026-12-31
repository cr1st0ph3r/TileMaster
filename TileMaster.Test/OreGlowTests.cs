using Microsoft.Xna.Framework;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class OreGlowTests
    {
        private const int X = 30, Y = 30;
        private readonly Map.Map _map = TestHelper.CreateTestMap();
        private readonly Player _player = new LavaTests.TestPlayer();

        public OreGlowTests()
        {
            foreach (var chunk in _map.Chunks)
                foreach (var tile in chunk.Tiles) _map.SetTile(tile, (int)TileType.Stone);
            _player.SetPosition(new Vector2(X, Y) * Global.TileSize);
        }

        private void Light() => _map.tileShadeMgr.ComputeLighting(new Rectangle(0, 0, _map.TilesWide, _map.TilesHigh), Layer.Caverns, 0, Color.Black, null, _player.GetOreGlow());

        private int LightAt(int x, int y) => _map.GetTileAt(x, y).GetLight().R;

        [Theory]
        [InlineData(TileType.CopperOre)]
        [InlineData(TileType.TinOre)]
        [InlineData(TileType.IronOre)]
        [InlineData(TileType.VoidOre)]
        [InlineData(TileType.RubyOre)]
        public void BuriedOres_GlowFaintly_OnlyWithTheEffect(TileType ore)
        {
            _map.SetTile(_map.GetTileAt(X + 8, Y), (int)ore);
            Light();
            Assert.Null(_player.GetOreGlow());
            Assert.Equal(0, LightAt(X + 8, Y));

            _player.AddEffect(StatusEffect.Spelunker, 1f);
            Light();
            Assert.InRange(LightAt(X + 8, Y), 80, 130);
            Assert.InRange(LightAt(X + 9, Y), 1, LightAt(X + 8, Y) - 1); // a little on what is beside it
            Assert.Equal(0, LightAt(X + 11, Y));
            Assert.Equal(0, LightAt(X, Y));                               // and no light from the player
        }

        [Fact]
        public void Glow_FadesAtTheEdge_AndEndsThere()
        {
            _player.AddEffect(StatusEffect.Spelunker, 1f);
            var glow = _player.GetOreGlow()!.Value;
            foreach (int distance in new[] { 5, 17, 21 }) _map.SetTile(_map.GetTileAt(glow.X + distance, glow.Y), (int)TileType.IronOre);
            Light();
            Assert.InRange(LightAt(glow.X + 17, glow.Y), 1, LightAt(glow.X + 5, glow.Y) - 1);
            Assert.Equal(0, LightAt(glow.X + 21, glow.Y));
        }

        [Fact]
        public void Glow_FollowsThePlayer()
        {
            _map.SetTile(_map.GetTileAt(X + 25, Y), (int)TileType.CopperOre);
            _player.AddEffect(StatusEffect.Spelunker, 1f);
            Light();
            Assert.Equal(0, LightAt(X + 25, Y));
            _player.SetPosition(new Vector2(X + 15, Y) * Global.TileSize);
            Light();
            Assert.True(LightAt(X + 25, Y) > 0);
        }

        [Fact]
        public void LightIsComputedAgain_WhenTheEffectStartsMovesAndEnds()
        {
            int passes = 0;
            double time = 0;
            void Update(OreGlow? glow)
            {
                time += 1;
                var view = new Rectangle(20, 20, 10, 10);
                _map.tileShadeMgr.Update(new GameTime(System.TimeSpan.FromSeconds(time), System.TimeSpan.Zero), Layer.Caverns, view, Color.Black, null, glow);
                Assert.True(System.Threading.SpinWait.SpinUntil(() => !_map.tileShadeMgr.IsUpdating, 5000));
                if (_map.tileShadeMgr.TakeFinishedPass(view)) passes++;
            }

            Update(null);
            Update(null);
            Assert.Equal(1, passes);
            foreach (var glow in new OreGlow?[] { new OreGlow(X, Y, 20), new OreGlow(X, Y, 20), new OreGlow(X + 1, Y, 20), null, null }) Update(glow);
            Assert.Equal(4, passes);
        }
    }
}
