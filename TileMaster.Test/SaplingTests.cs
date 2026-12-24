using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class SaplingTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private readonly Map.Map _map = TestHelper.CreateTestMap(3, 2);

        public SaplingTests()
        {
            for (int x = 0; x < Global.MapWidth; x++) Set(x, GroundY, TileType.DirtWithGrass);
        }

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private TileType Get(int x, int y) => (TileType)_map.GetTileAt(x, y).TileId;

        private bool UseSeed(int x, int y)
        {
            var seed = Global.ReferenceItems[(int)Items.TreeSeed];
            Assert.True(seed.IsTile);
            var tile = _map.GetTileAt(x, y);
            return _map.PlaceTile(tile.ChunkId, tile.GlobalId, seed.TileId);
        }

        [Theory]
        [InlineData(GroundY)]
        [InlineData(GroundY - 1)]
        public void Seed_IsPlantedOnGrass_ByClickingItOrTheTileAbove(int y)
        {
            Assert.True(UseSeed(X, y));

            Assert.Equal(TileType.Sapling, Get(X, GroundY - 1));
            Assert.Equal(TileType.DirtWithGrass, Get(X, GroundY));
            Assert.False(UseSeed(X, y));
        }

        [Fact]
        public void Seed_NeedsFlatGrassInTheOpen()
        {
            Assert.False(UseSeed(X, GroundY - 2)); // in the air

            Set(X, GroundY, TileType.Dirt);
            Assert.False(UseSeed(X, GroundY - 1));
            Set(X, GroundY, TileType.Stone);
            Assert.False(UseSeed(X, GroundY - 1));

            Set(X, GroundY, TileType.DirtWithGrass);
            _map.water.SetWater(_map.GetTileAt(X, GroundY - 1), WaterManager.Full);
            Assert.False(UseSeed(X, GroundY));
            _map.water.SetWater(_map.GetTileAt(X, GroundY - 1), 0);

            Assert.True(Map.Map.SetSlope(_map.GetTileAt(X, GroundY), 0));
            Assert.False(UseSeed(X, GroundY));

            Set(X + 1, GroundY - 1, TileType.TallGrass);
            Assert.True(UseSeed(X + 1, GroundY));
        }

        [Fact]
        public void Sapling_BecomesATree_OnlyAfterEnoughTime()
        {
            Assert.True(UseSeed(X, GroundY));

            _map.saplings.Update(SaplingManager.MinGrowTime - 1);
            Assert.Equal(TileType.Sapling, Get(X, GroundY - 1));

            _map.saplings.Update(SaplingManager.MaxGrowTime);
            Assert.Equal(TileType.TreeTrunk, Get(X, GroundY - 1));
            Assert.Empty(_map.saplings.TimeLeft);
        }

        [Theory]
        [InlineData(GroundY)]
        [InlineData(GroundY - 1)]
        public void Seed_OnSand_GrowsIntoAPalm(int y)
        {
            Set(X, GroundY + 1, TileType.Stone);
            Set(X, GroundY, TileType.Sand);
            Assert.True(UseSeed(X, y));
            Assert.Equal(TileType.Sapling, Get(X, GroundY - 1));

            _map.saplings.Update(SaplingManager.MaxGrowTime);

            // the trunk of a palm has no branches, and its tuft always has the same top
            var trunk = _map.Chunks.SelectMany(c => c.Tiles).Where(t => t.TileId == (int)TileType.TreeTrunk).ToList();
            Assert.Contains(trunk, t => t.X == X && t.Y == GroundY - 1);
            var top = trunk.MinBy(t => t.Y)!;
            foreach (int side in new[] { -1, 1 })
            {
                Assert.Equal(TileType.TreeLeaf, Get(top.X + side * 4, top.Y + 1));
                Assert.Equal(TileType.Air, Get(top.X + side, top.Y));
            }
        }

        [Fact]
        public void Sapling_DropsItsSeed_WhenTheSandUnderItFalls()
        {
            Set(X, GroundY + 1, TileType.Stone);
            Set(X, GroundY, TileType.Sand);
            Assert.True(UseSeed(X, GroundY));

            _map.SetTileAsAir(_map.GetTileAt(X, GroundY + 1));
            _map.falling.Step();

            Assert.Equal(TileType.Air, Get(X, GroundY - 1));
            Assert.Empty(_map.saplings.TimeLeft);
            Assert.Equal("Tree Seed", Assert.Single(_map.UpdateModifiedTiles()).Item.Name);
        }

        [Fact]
        public void Sapling_WithoutRoom_WaitsForIt()
        {
            Assert.True(UseSeed(X, GroundY));
            Set(X, GroundY - 4, TileType.Stone);

            _map.saplings.Update(SaplingManager.MaxGrowTime);
            Assert.Equal(TileType.Sapling, Get(X, GroundY - 1));

            Set(X, GroundY - 4, TileType.Air);
            _map.saplings.Update(SaplingManager.RetryTime);
            Assert.Equal(TileType.TreeTrunk, Get(X, GroundY - 1));
        }

        [Fact]
        public void Sapling_InAnUnloadedChunk_GrowsWhenItIsBack()
        {
            Assert.True(UseSeed(X, GroundY));
            int chunk = _map.GetTileAt(X, GroundY - 1).ChunkId - 1;
            var unloaded = _map.Chunks[chunk];

            _map.Chunks[chunk] = null;
            _map.saplings.Update(SaplingManager.MaxGrowTime);
            _map.Chunks[chunk] = unloaded;
            Assert.Equal(TileType.Sapling, Get(X, GroundY - 1));

            _map.saplings.Update(1);
            Assert.Equal(TileType.TreeTrunk, Get(X, GroundY - 1));
        }

        [Fact]
        public void MinedSapling_GivesTheSeedBack_AlsoWhenItsGroundIsMined()
        {
            Assert.True(UseSeed(X, GroundY));
            var tile = _map.GetTileAt(X, GroundY - 1);
            Assert.Equal("Tree Seed", Assert.Single(_map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock)).Name);
            Assert.Empty(_map.saplings.TimeLeft);

            Assert.True(UseSeed(X, GroundY));
            var ground = _map.GetTileAt(X, GroundY);
            for (int i = 0; i < 2; i++) _map.PerformActionOnTile(ground.ChunkId, ground.GlobalId, ToolAction.MineBlock);
            Assert.Equal(TileType.Air, Get(X, GroundY - 1));
            Assert.Equal("Tree Seed", Assert.Single(_map.UpdateModifiedTiles()).Item.Name);
        }

        /// <summary>Uses the save file, so it must not run at the same time as other tests that do.</summary>
        [Fact]
        public void SaplingAndItsTime_AreSaved()
        {
            Assert.True(UseSeed(X, GroundY));
            var tile = _map.GetTileAt(X, GroundY - 1);
            int multiplier = Global.MapWidthMultiplier;
            try
            {
                Global.MapWidthMultiplier = 3;
                var world = new WorldData { WorldWidth = 3, WorldHeight = 2, Saplings = _map.saplings.TimeLeft };
                SaveDataManager.SaveGame(world, new Dictionary<int, Chunk> { { tile.ChunkId, _map.GetChunk(tile.ChunkId) } });

                Assert.Equal(_map.saplings.TimeLeft, SaveDataManager.LoadGame().Saplings);
                CollisionTile loaded = SaveDataManager.LoadChunk(tile.ChunkId).Tiles[tile.LocalId];
                Assert.Equal((int)TileType.Sapling, loaded.TileId);
                Assert.Equal(Global.AtlasMap["Sapling1"].Rectangle, loaded.SourceRectangle);
            }
            finally { Global.MapWidthMultiplier = multiplier; }
        }
    }
}
