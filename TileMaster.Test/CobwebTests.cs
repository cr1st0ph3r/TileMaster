using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class CobwebTests
    {
        private const int GroundY = 20;
        private const int PlayerHeight = 42;

        private class TestPlayer : Player
        {
            public TestPlayer(Vector2 start)
            {
                var animations = new Dictionary<string, Animation>();
                foreach (var name in new[] { "Idle", "Walk", "Jump", "Fall" })
                    animations.Add(name, new Animation(null, 1));
                typeof(Player).GetField("_animations", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, animations);
                _animationManager = new AnimationManager(animations["Idle"]);
                SetPosition(start);
            }

            protected override bool HasHitbox => true;
        }

        private static Item Cobweb => Global.ReferenceItems[(int)Items.Cobweb];

        private static void Fill(Map.Map map, TileType type, int left, int top, int right, int bottom)
        {
            for (int y = top; y <= bottom; y++)
                for (int x = left; x <= right; x++) map.SetTile(map.GetTileAt(x, y), (int)type);
        }

        private static Map.Map CreateGround()
        {
            var map = TestHelper.CreateTestMap();
            Fill(map, TileType.Stone, 0, GroundY, map.TilesWide - 1, GroundY);
            return map;
        }

        private static float Walk(TestPlayer player, Map.Map map, int frames, Keys key = Keys.D)
        {
            float start = player.GetPosition().X;
            var time = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1 / 60.0));
            for (int i = 0; i < frames; i++) player.Update(time, map, new KeyboardState(key));
            return player.GetPosition().X - start;
        }

        private static TestPlayer CreatePlayer() => new(new Vector2(5 * Global.TileSize, GroundY * Global.TileSize - PlayerHeight));

        [Fact]
        public void Player_WalksAtHalfSpeedInside_AndAtFullSpeedOnceOut()
        {
            float normal = Walk(CreatePlayer(), CreateGround(), 60);

            var map = CreateGround();
            Fill(map, TileType.Cobweb, 0, GroundY - 3, 30, GroundY - 1);
            var player = CreatePlayer();
            float slowed = Walk(player, map, 60);
            Assert.True(normal > 100f, $"walked only {normal}");
            Assert.InRange(slowed / normal, 0.45f, 0.55f);
            Assert.Equal(0.5f, player.SpeedFactor);

            Fill(map, TileType.Air, 0, GroundY - 3, 30, GroundY - 1);
            Walk(player, map, 1);
            Assert.Equal(1f, player.SpeedFactor);
        }

        [Fact]
        public void Cobweb_NextToThePlayer_DoesNotSlow()
        {
            var map = CreateGround();
            Fill(map, TileType.Cobweb, 0, GroundY - 4, map.TilesWide - 1, GroundY - 4); // above the head
            var player = CreatePlayer();
            Walk(player, map, 5);
            Assert.Equal(1f, player.SpeedFactor);
        }

        [Theory]
        [InlineData(Items.CopperPickaxe)]
        [InlineData(Items.IronPickaxe)]
        public void Mining_GivesTheCobweb_WithOneBlow(Items pickaxe)
        {
            var map = CreateGround();
            var tile = map.GetTileAt(10, 10);
            Assert.True(map.PlaceTile(tile.ChunkId, tile.GlobalId, Cobweb.TileId));
            Assert.Equal((int)TileType.Cobweb, tile.TileId);
            Assert.False(tile.IsSolid);

            var dropped = map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock, Global.ReferenceItems[(int)pickaxe]);

            Assert.Equal((int)Items.Cobweb, Assert.Single(dropped).Id);
            Assert.Equal((int)TileType.Air, tile.TileId);
        }

        [Fact]
        public void Furniture_IsNotPlacedOverCobwebs()
        {
            var map = CreateGround();
            var tile = map.GetTileAt(10, GroundY - 1);
            map.SetTile(tile, (int)TileType.Cobweb);
            Assert.False(map.PlaceItem(tile.ChunkId, tile.GlobalId, Global.ReferenceItems.First(i => i.Name == "Torch")));
            Assert.Equal((int)TileType.Cobweb, tile.TileId);
        }

        /// <summary>Rock with a room in it, at the same depth from the ground level in all of them.</summary>
        private static Map.Map CreateRoom(Layer layer)
        {
            var map = TestHelper.CreateTestMap(4, 2);
            Fill(map, TileType.Stone, 0, 0, map.TilesWide - 1, map.TilesHigh - 1);
            for (int left = 2; left + 10 < map.TilesWide; left += 12) Fill(map, TileType.Air, left, 20, left + 9, 30);
            while (map.GetLayer(0) != layer || map.GetLayer(map.TilesHigh - 1) != layer) map.GroundLevel--;
            return map;
        }

        private static List<CollisionTile> FindCobwebs(Map.Map map) =>
            map.Chunks.SelectMany(c => c.Tiles).Where(t => t.TileId == (int)TileType.Cobweb).ToList();

        [Fact]
        public void Cobwebs_HangInTheCornersOfTheUnderworld()
        {
            var map = CreateRoom(Layer.Underworld);
            int hung = Enumerable.Range(0, 5).Sum(seed => WorldDecorator.HangCobwebs(map, new Random(seed)));

            var webs = FindCobwebs(map);
            Assert.NotEmpty(webs);
            Assert.Equal(hung, webs.Count);
            Assert.All(webs, web => Assert.InRange(web.Y, 20, 22));
            Assert.All(webs, web => Assert.True((web.X - 2) % 12 is <= 2 or >= 7, $"{web.X} is not in a corner"));
        }

        [Fact]
        public void Cobwebs_DoNotHangInOtherLayers()
        {
            var map = CreateRoom(Layer.Underground);
            Assert.Equal(0, WorldDecorator.HangCobwebs(map, new Random(1)));
            Assert.Empty(FindCobwebs(map));
        }

        [Fact]
        public void Cobwebs_DoNotReplaceLava()
        {
            var map = CreateRoom(Layer.Underworld);
            foreach (var tile in map.Chunks.SelectMany(c => c.Tiles).Where(t => !t.IsSolid)) { tile.Water = 1; tile.IsLava = true; }
            Assert.Equal(0, WorldDecorator.HangCobwebs(map, new Random(1)));
        }
    }
}
