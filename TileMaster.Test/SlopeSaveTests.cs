using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class SlopeSaveTests
    {
        private const int X = 10;
        private const int Y = 10;

        private static Map.Map CreateHammered(TileType type, int hits)
        {
            var map = TestHelper.CreateTestMap();
            var tile = map.GetTileAt(X, Y);
            map.SetTile(tile, (int)type);
            map.UpdateModifiedTiles();
            map.Chunks[0].HasBeenModified = false; // as if it had just been loaded
            for (int i = 0; i < hits; i++) map.HammerTile(tile);
            map.UpdateModifiedTiles();
            return map;
        }

        private static CollisionTile SaveAndReload(Map.Map map)
        {
            SaveDataManager.SaveGame(new WorldData { WorldWidth = 2, WorldHeight = 2 }, new Dictionary<int, Chunk> { { 1, map.Chunks[0] } });
            map.Chunks[0] = SaveDataManager.LoadChunk(1, map.ChunksPerRow);
            map.RefreshChunkVisuals(0); // as the game does, for the textures that depend on the neighbours
            return map.GetTileAt(X, Y);
        }

        /// <summary>Only chunks marked as modified are saved when they go out of range.</summary>
        [Theory]
        [InlineData(1)]
        [InlineData(5)]
        public void Hammering_MarksTheChunkToBeSaved(int hits)
        {
            Assert.True(CreateHammered(TileType.Dirt, hits).Chunks[0].HasBeenModified);
        }

        [Theory]
        [InlineData(TileType.Dirt, 1)]
        [InlineData(TileType.Dirt, 2)]
        [InlineData(TileType.Dirt, 3)]
        [InlineData(TileType.Dirt, 4)]
        [InlineData(TileType.DirtWithGrass, 1)]
        [InlineData(TileType.DirtWithGrass, 4)]
        [InlineData(TileType.WoodenBlock, 1)]
        [InlineData(TileType.WoodenBlock, 2)]
        [InlineData(TileType.WoodenBlock, 3)]
        [InlineData(TileType.WoodenBlock, 4)]
        [InlineData(TileType.RoofTiles, 1)]
        [InlineData(TileType.RoofTiles, 2)]
        [InlineData(TileType.RoofTiles, 3)]
        [InlineData(TileType.RoofTiles, 4)]
        [InlineData(TileType.Clay, 1)]
        [InlineData(TileType.Mud, 4)]
        [InlineData(TileType.TealMoss, 1)]
        [InlineData(TileType.TealMoss, 4)]
        public void HammeredSlope_IsTheSameAfterReloading(TileType type, int hits)
        {
            var map = CreateHammered(type, hits);
            var before = map.GetTileAt(X, Y);

            var after = SaveAndReload(map);

            Assert.True(after.IsSlope);
            Assert.True(after.IsSolid);
            Assert.Equal(hits - 1, after.SlopeRotation);
            Assert.Equal(before.Rotation, after.Rotation);
            Assert.Equal(before.SourceRectangle, after.SourceRectangle);
        }

        public static IEnumerable<object[]> PlaceableBlocks()
        {
            TestHelper.Initialize();
            return Global.ReferenceItems
                .Where(i => i.IsTile && Global.ReferenceTiles[i.TileId].IsSolid)
                // Traps need their flat sides to shoot
                .Where(i => !WiringManager.IsTrap(i.TileId))
                .SelectMany(i => Enumerable.Range(1, 4).Select(hits => new object[] { (TileType)i.TileId, hits }));
        }

        /// <summary>A block that is added without the texture of its slopes fails here, see "Slopes" in docs/blocks.md.</summary>
        [Theory]
        [MemberData(nameof(PlaceableBlocks))]
        public void EveryPlaceableBlock_HasSlopes_ThatAreTheSameAfterReloading(TileType type, int hits) =>
            HammeredSlope_IsTheSameAfterReloading(type, hits);

        [Fact]
        public void HammeredBackToAFullBlock_StaysFullAfterReloading()
        {
            var after = SaveAndReload(CreateHammered(TileType.Dirt, 5));

            Assert.False(after.IsSlope);
            Assert.Equal(0f, after.Rotation);
        }

        [Fact]
        public void MiningTheGrassOffASlope_KeepsTheSlope()
        {
            var map = CreateHammered(TileType.DirtWithGrass, 2);

            map.PerformActionOnTile(1, map.GetTileAt(X, Y).GlobalId, ToolAction.MineBlock);

            foreach (var tile in new[] { map.GetTileAt(X, Y), SaveAndReload(map) })
            {
                Assert.Equal((int)TileType.Dirt, tile.TileId);
                Assert.True(tile.IsSlope);
                Assert.Equal(1, tile.SlopeRotation);
                Assert.Equal(System.MathF.PI / 2f, tile.Rotation);
                Assert.Equal(Global.AtlasMap["DirtSlope"].Rectangle, tile.SourceRectangle);
            }
        }

        [Fact]
        public void ReplacingASlopeWithAnotherBlock_MakesAFullBlock()
        {
            var map = CreateHammered(TileType.Dirt, 2);

            Assert.True(map.SetTile(1, map.GetTileAt(X, Y).GlobalId, (int)TileType.Stone));

            Assert.False(map.GetTileAt(X, Y).IsSlope);
        }
    }
}
