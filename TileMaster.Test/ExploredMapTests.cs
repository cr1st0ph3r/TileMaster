using Microsoft.Xna.Framework;
using System;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class ExploredMapTests
    {
        private static Map.Map CreateMap()
        {
            var map = TestHelper.CreateTestMap(2, 2);
            map.explored.Reset(map.TilesWide, map.TilesHigh);
            return map;
        }

        private static void Light(Map.Map map, int x, int y, byte light, byte wallLight = 0)
        {
            map.GetTileAt(x, y).SetColor(light, light, light);
            map.GetBackgroundTileAt(x, y).SetColor(wallLight, wallLight, wallLight);
        }

        [Fact]
        public void EverythingIsBlack_UntilSeen()
        {
            var map = CreateMap();
            Light(map, 5, 5, 255);
            Light(map, 20, 5, 255);
            Assert.Equal(Color.Black, map.explored.GetColor(5, 5));

            map.explored.Reveal(map, new Rectangle(0, 0, 10, 10));

            Assert.True(map.explored.IsExplored(5, 5));
            Assert.NotEqual(Color.Black, map.explored.GetColor(5, 5));
            Assert.False(map.explored.IsExplored(20, 5)); // lit, but not on screen
        }

        [Fact]
        public void DarkTiles_AndTilesWithoutLightYet_AreNotRevealed()
        {
            var map = CreateMap();
            Light(map, 5, 5, ExploredMap.MinLight - 1);

            map.explored.Reveal(map, new Rectangle(0, 0, 10, 10));

            Assert.False(map.explored.IsExplored(5, 5));
            Assert.False(map.explored.IsExplored(6, 5));
        }

        [Fact]
        public void LitWall_RevealsOpenTiles_ButNotTheBlocksInFrontOfIt()
        {
            var map = CreateMap();
            map.SetTile(map.GetTileAt(5, 5), (int)TileType.Stone);
            Light(map, 5, 5, 0, 255);
            Light(map, 6, 5, 0, 255);

            map.explored.Reveal(map, new Rectangle(0, 0, 10, 10));

            Assert.False(map.explored.IsExplored(5, 5));
            Assert.True(map.explored.IsExplored(6, 5));
        }

        [Fact]
        public void SeenAgain_ShowsWhatChanged()
        {
            var map = CreateMap();
            var area = new Rectangle(0, 0, 10, 10);
            Light(map, 5, 5, 255);
            map.explored.Reveal(map, area);
            map.explored.TakeChanges();
            var before = map.explored.GetColor(5, 5);

            map.explored.Reveal(map, area);
            Assert.True(map.explored.TakeChanges().IsEmpty);

            map.SetTile(map.GetTileAt(5, 5), (int)TileType.Stone);
            Light(map, 5, 5, 255);
            map.explored.Reveal(map, area);

            Assert.NotEqual(before, map.explored.GetColor(5, 5));
            Assert.Equal(new Rectangle(5, 5, 1, 1), map.explored.TakeChanges());
        }

        [Fact]
        public void IsSavedWithTheWorld()
        {
            var map = CreateMap();
            Light(map, 5, 5, 255);
            map.explored.Reveal(map, new Rectangle(0, 0, 10, 10));
            map.mapManager.SaveMap();
            // Chunks that go out of range are saved without it, which must not remove it
            SaveDataManager.SaveGame(new WorldData(), new Dictionary<int, Chunk>());

            var loaded = new ExploredMap();
            loaded.Reset(map.TilesWide, map.TilesHigh, SaveDataManager.LoadExplored());

            Assert.True(loaded.IsExplored(5, 5));
            Assert.False(loaded.IsExplored(6, 5));
        }

        [Fact]
        public void EveryKindOfTile_HasAColor()
        {
            foreach (var type in Enum.GetValues<TileType>())
            {
                if (type != TileType.Air) Assert.True(ExploredMap.HasColor(type), $"{type} has no color in the map");
            }
        }
    }
}
