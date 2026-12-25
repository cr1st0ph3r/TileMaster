using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class TorchPlacementTests
    {
        private const int X = 10;
        private const int Y = 10;

        private static Item Find(string name) => Global.ReferenceItems.First(i => i.Name == name);

        private static int Id(Map.Map map, int x, int y) => y * map.TilesWide + x;

        private static bool PlaceTorch(Map.Map map) => map.PlaceItem(1, Id(map, X, Y), Find("Torch"));

        [Theory]
        [InlineData(0, 1)]
        [InlineData(0, -1)]
        [InlineData(1, 0)]
        [InlineData(-1, 0)]
        public void Torch_HangsFromAnySideOfABlockOrTrunk(int dx, int dy)
        {
            foreach (var type in new[] { TileType.Stone, TileType.Dirt, TileType.TreeTrunk })
            {
                var map = TestHelper.CreateTestMap();
                map.SetTile(1, Id(map, X + dx, Y + dy), (int)type);

                Assert.True(PlaceTorch(map), $"{type} at {dx},{dy}");
                Assert.NotNull(map.GetTileAt(X, Y).PlacedItem);
            }
        }

        [Theory]
        [InlineData(0, 1)]
        [InlineData(1, 0)]
        public void Torch_DoesNotHangFromSlopes(int dx, int dy)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X + dx, Y + dy), (int)TileType.Stone);
            map.GetTileAt(X + dx, Y + dy).IsSlope = true;

            Assert.False(PlaceTorch(map));
            Assert.Null(map.GetTileAt(X, Y).PlacedItem);
        }

        [Theory]
        [InlineData(TileType.TreeLeaf)]
        [InlineData(TileType.Water)]
        [InlineData(TileType.TallGrass)]
        public void Torch_DoesNotHangFromLooseTiles(TileType type)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X + 1, Y), (int)type);

            Assert.False(PlaceTorch(map));
        }

        [Fact]
        public void Torch_DoesNotHangDiagonally()
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X + 1, Y + 1), (int)TileType.Stone);

            Assert.False(PlaceTorch(map));
        }

        [Theory]
        [InlineData(TileType.Air, true)]
        [InlineData(TileType.TallGrass, true)]
        [InlineData(TileType.TreeTrunk, false)]
        [InlineData(TileType.TreeLeaf, false)]
        [InlineData(TileType.Water, false)]
        public void Torch_NeedsAnOpenTile(TileType target, bool expected)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X, Y + 1), (int)TileType.Stone);
            if (target != TileType.Air) map.SetTile(1, Id(map, X, Y), (int)target);

            Assert.Equal(expected, PlaceTorch(map));
        }

        [Fact]
        public void Torch_StillHangsFromBackgroundWalls()
        {
            var map = TestHelper.CreateTestMap();
            map.GetBackgroundTileAt(X, Y).TileId = (int)TileType.Stone;

            Assert.True(PlaceTorch(map));
        }

        [Theory]
        [InlineData(false, false, false, true, AttachedPose.Upright)]
        [InlineData(false, false, true, false, AttachedPose.Upright)]
        [InlineData(true, false, false, false, AttachedPose.OnLeftBlock)]
        [InlineData(false, true, false, false, AttachedPose.OnRightBlock)]
        [InlineData(true, true, false, true, AttachedPose.Upright)]
        [InlineData(false, true, true, false, AttachedPose.OnRightBlock)]
        public void Torch_PoseDependsOnWhatHoldsIt(bool left, bool right, bool above, bool below, AttachedPose expected)
        {
            var map = TestHelper.CreateTestMap();
            if (left) map.SetTile(1, Id(map, X - 1, Y), (int)TileType.Stone);
            if (right) map.SetTile(1, Id(map, X + 1, Y), (int)TileType.Stone);
            if (above) map.SetTile(1, Id(map, X, Y - 1), (int)TileType.Stone);
            if (below) map.SetTile(1, Id(map, X, Y + 1), (int)TileType.Stone);
            Assert.True(PlaceTorch(map));

            Assert.Equal(expected, map.GetAttachedPose(map.GetTileAt(X, Y)));
        }

        [Theory]
        [InlineData(-1, TileType.TreeTrunk, -TreeAutotile.TrunkMargin)]
        [InlineData(1, TileType.TreeTrunk, TreeAutotile.TrunkMargin)]
        [InlineData(1, TileType.Stone, 0)]
        public void Torch_MovesTowardsTrunks_WhichAreThinnerThanATile(int dx, TileType support, int expected)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X + dx, Y), (int)support);
            Assert.True(PlaceTorch(map));

            var tile = map.GetTileAt(X, Y);
            Assert.Equal(expected, map.GetAttachedOffset(tile, map.GetAttachedPose(tile)));
        }

        [Fact]
        public void Torch_StandsUprightOnABackgroundWall()
        {
            var map = TestHelper.CreateTestMap();
            map.GetBackgroundTileAt(X, Y).TileId = (int)TileType.Stone;
            Assert.True(PlaceTorch(map));

            Assert.Equal(AttachedPose.Upright, map.GetAttachedPose(map.GetTileAt(X, Y)));
        }

        [Fact]
        public void Torch_ChangesPoseWhenTheFloorIsRemoved()
        {
            var map = CreateMapWithTorch();
            map.SetTile(1, Id(map, X, Y + 1), (int)TileType.Stone);
            Assert.Equal(AttachedPose.Upright, map.GetAttachedPose(map.GetTileAt(X, Y)));

            map.SetTileAsAir(map.GetTileAt(X, Y + 1));

            Assert.Equal(AttachedPose.OnRightBlock, map.GetAttachedPose(map.GetTileAt(X, Y)));
        }

        /// <summary>Places a torch held by a block on its right.</summary>
        private static Map.Map CreateMapWithTorch(TileType support = TileType.Stone)
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X + 1, Y), (int)support);
            Assert.True(PlaceTorch(map));
            Assert.Empty(map.UpdateModifiedTiles());
            return map;
        }

        [Theory]
        [InlineData(TileType.Stone)]
        [InlineData(TileType.TreeTrunk)]
        public void Torch_FallsOnceWhenItsBlockIsRemoved(TileType support)
        {
            var map = CreateMapWithTorch(support);

            map.SetTileAsAir(map.GetTileAt(X + 1, Y));
            var fallen = Assert.Single(map.UpdateModifiedTiles());

            Assert.Equal("Torch", fallen.Item.Name);
            Assert.Equal(new Microsoft.Xna.Framework.Point(X, Y), fallen.Tile);
            Assert.Null(map.GetTileAt(X, Y).PlacedItem);
            Assert.Empty(map.UpdateModifiedTiles());
            // The space is usable again
            Assert.True(map.SetTile(1, Id(map, X, Y), (int)TileType.Stone));
        }

        [Fact]
        public void Torch_FallsWhenItsBlockBecomesASlope()
        {
            var map = CreateMapWithTorch(TileType.Dirt);

            map.HammerTile(map.GetTileAt(X + 1, Y));

            Assert.True(map.GetTileAt(X + 1, Y).IsSlope);
            Assert.Single(map.UpdateModifiedTiles());
        }

        [Fact]
        public void Torch_FallsOnlyOnceWhenSeveralBlocksAreRemovedTogether()
        {
            var map = CreateMapWithTorch();
            map.SetTile(1, Id(map, X, Y + 1), (int)TileType.Stone);
            map.UpdateModifiedTiles();

            map.SetTileAsAir(map.GetTileAt(X + 1, Y));
            map.SetTileAsAir(map.GetTileAt(X, Y + 1));

            Assert.Single(map.UpdateModifiedTiles());
        }

        [Fact]
        public void Torch_StaysWhileAnotherBlockHoldsIt()
        {
            var map = CreateMapWithTorch();
            map.SetTile(1, Id(map, X, Y + 1), (int)TileType.Stone);

            map.SetTileAsAir(map.GetTileAt(X + 1, Y));

            Assert.Empty(map.UpdateModifiedTiles());
            Assert.NotNull(map.GetTileAt(X, Y).PlacedItem);
        }

        [Fact]
        public void Torch_StaysWhenThereIsAWallBehind()
        {
            var map = CreateMapWithTorch();
            map.GetBackgroundTileAt(X, Y).TileId = (int)TileType.Stone;

            map.SetTileAsAir(map.GetTileAt(X + 1, Y));

            Assert.Empty(map.UpdateModifiedTiles());
        }

        [Fact]
        public void Torch_StaysWhenItsBlockMayBeInAnUnloadedChunk()
        {
            var map = TestHelper.CreateTestMap();
            int x = Global.ChunkSize - 1;
            map.SetTile(1, Id(map, x + 1, Y), (int)TileType.Stone);
            map.SetTile(1, Id(map, x - 1, Y), (int)TileType.Stone);
            Assert.True(map.PlaceItem(1, Id(map, x, Y), Find("Torch")));
            map.UpdateModifiedTiles();

            map.Chunks[1] = null;
            map.SetTileAsAir(map.GetTileAt(x - 1, Y));

            Assert.Empty(map.UpdateModifiedTiles());
            Assert.NotNull(map.GetTileAt(x, Y).PlacedItem);
        }

        [Fact]
        public void Anvil_StillNeedsAFloor()
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X - 1, Y), (int)TileType.Stone);

            Assert.False(map.PlaceItem(1, Id(map, X, Y), Find("Anvil")));
        }

        [Fact]
        public void Torch_KeepsItsPlacementRulesAfterReloading()
        {
            var map = TestHelper.CreateTestMap();
            map.SetTile(1, Id(map, X, Y + 1), (int)TileType.Stone);
            Assert.True(PlaceTorch(map));
            SaveDataManager.SaveGame(new WorldData { WorldWidth = 2, WorldHeight = 2 }, new Dictionary<int, Chunk> { { 1, map.Chunks[0] } });

            var loaded = SaveDataManager.LoadChunk(1, map.ChunksPerRow).Tiles[Y * Global.ChunkSize + X].PlacedItem;

            Assert.NotSame(Find("Torch"), loaded);
            Assert.True(loaded.AttachesToBlocks);
            Assert.True(loaded.PlaceableOnBackground);
        }
    }
}
