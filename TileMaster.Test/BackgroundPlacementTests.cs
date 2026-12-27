using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class BackgroundPlacementTests
    {
        private const int X = 10;
        private const int Y = 10;

        private static readonly int Id = Y * 2 * Global.ChunkSize + X; // the map is two chunks wide

        private static Map.Map CreateMap(TileType wall = TileType.Air)
        {
            var map = TestHelper.CreateTestMap();
            map.SetBackgroundTile(1, Id, (int)wall);
            map.Chunks[0].HasBeenModified = false; // as if it had just been loaded
            return map;
        }

        private static int Wall(Map.Map map) => map.GetBackgroundTileAt(X, Y).TileId;

        [Fact]
        public void Block_IsPlacedOnlyInTheBackground()
        {
            var map = CreateMap();

            Assert.True(map.PlaceBackgroundTile(Id, (int)TileType.Stone));

            Assert.Equal((int)TileType.Stone, Wall(map));
            Assert.Equal((int)TileType.Air, map.GetTileAt(X, Y).TileId);
            Assert.False(map.GetTileAt(X, Y).IsSolid);
            Assert.True(map.Chunks[0].HasBeenModified);
        }

        [Fact]
        public void Block_DoesNotReplaceAnotherOne()
        {
            var map = CreateMap(TileType.Dirt);

            Assert.False(map.PlaceBackgroundTile(Id, (int)TileType.Stone));
            Assert.Equal((int)TileType.Dirt, Wall(map));
        }

        [Fact]
        public void ThingsThatAreNotBlocks_CannotBePlaced()
        {
            Assert.False(CreateMap().PlaceBackgroundTile(Id, (int)TileType.Sapling));
        }

        [Fact]
        public void HiddenBackground_CannotBeChanged()
        {
            var map = CreateMap();
            map.SetTile(1, Id, (int)TileType.Stone);
            Assert.False(map.PlaceBackgroundTile(Id, (int)TileType.Dirt));

            map.SetBackgroundTile(1, Id, (int)TileType.Dirt);
            Assert.Empty(map.RemoveBackgroundTile(Id));
            Assert.Equal((int)TileType.Dirt, Wall(map));
        }

        [Fact]
        public void BackgroundBehindASlope_CanBeChanged()
        {
            var map = CreateMap();
            map.SetTile(1, Id, (int)TileType.Dirt);
            map.HammerTile(map.GetTileAt(X, Y));

            Assert.True(map.PlaceBackgroundTile(Id, (int)TileType.Stone));
            Assert.Single(map.RemoveBackgroundTile(Id));
        }

        [Theory]
        [InlineData(TileType.Dirt, "Dirt")]
        [InlineData(TileType.Stone, "Stone")]
        [InlineData(TileType.Granite, "Granite")]
        [InlineData(TileType.StoneBrick, "Stone Brick")]
        [InlineData(TileType.SandstoneBrick, "Sandstone Brick")]
        [InlineData(TileType.IronOre, "Iron Ore")]
        [InlineData(TileType.CopperOre, "Copper Ore")]
        [InlineData(TileType.TinOre, "Tin Ore")]
        [InlineData(TileType.Sand, "Sand")]
        [InlineData(TileType.Snow, "Snow")]
        [InlineData(TileType.Ice, "Ice")]
        [InlineData(TileType.WoodenBlock, "Wooden Block")]
        [InlineData(TileType.BorealWoodBlock, "Boreal Wood Block")]
        [InlineData(TileType.PalmWoodBlock, "Palm Wood Block")]
        [InlineData(TileType.IpeWoodBlock, "Ipe Wood Block")]
        [InlineData(TileType.RoofTiles, "Roof Tiles")]
        [InlineData(TileType.Clay, "Clay")]
        [InlineData(TileType.Mud, "Mud")]
        [InlineData(TileType.ClayBrick, "Clay Brick")]
        [InlineData(TileType.MudBrick, "Mud Brick")]
        [InlineData(TileType.Glass, "Glass")]
        public void RemovedBlock_IsGivenBackOnce(TileType type, string item)
        {
            var map = CreateMap(type);

            Assert.Equal(item, Assert.Single(map.RemoveBackgroundTile(Id)).Name);
            Assert.Equal((int)TileType.Air, Wall(map));
            Assert.True(map.Chunks[0].HasBeenModified);
            Assert.Empty(map.RemoveBackgroundTile(Id));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Torch_FallsWhenNothingElseHoldsIt(bool hasFloor)
        {
            var map = CreateMap(TileType.Dirt);
            if (hasFloor) map.SetTile(map.GetTileAt(X, Y + 1), (int)TileType.Stone);
            var torch = Global.ReferenceItems.First(i => i.Name == "Torch");
            Assert.True(map.PlaceItem(1, Id, torch));
            map.UpdateModifiedTiles();

            map.RemoveBackgroundTile(Id);
            var fallen = map.UpdateModifiedTiles();

            Assert.Equal(hasFloor ? 0 : 1, fallen.Count);
            Assert.Equal(hasFloor, map.GetTileAt(X, Y).PlacedItem != null);
        }

        [Fact]
        public void PlacedBlock_IsTheSameAfterReloading()
        {
            var map = CreateMap();
            map.PlaceBackgroundTile(Id, (int)TileType.StoneBrick);
            var before = map.GetBackgroundTileAt(X, Y);

            SaveDataManager.SaveGame(new WorldData { WorldWidth = 2, WorldHeight = 2 }, new Dictionary<int, Chunk> { { 1, map.Chunks[0] } });
            var after = SaveDataManager.LoadChunk(1, map.ChunksPerRow).BackgroundTiles[Y * Global.ChunkSize + X];

            Assert.Equal((int)TileType.StoneBrick, after.TileId);
            Assert.NotNull(before.SourceRectangle);
            Assert.Equal(before.SourceRectangle, after.SourceRectangle);
        }
    }
}
