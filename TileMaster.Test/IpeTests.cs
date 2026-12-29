using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The trees of the genus Handroanthus.</summary>
    public class IpeTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private readonly Map.Map _map = CreateMap(3);

        private static Map.Map CreateMap(int width)
        {
            var map = TestHelper.CreateTestMap(width, 2);
            for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, GroundY), (int)TileType.DirtWithGrass);
            return map;
        }

        private void Set(int x, int y, TileType type) => _map.SetTile(_map.GetTileAt(x, y), (int)type);

        private TileType Get(int x, int y) => (TileType)_map.GetTileAt(x, y).TileId;

        private bool UseSeed(Items seed)
        {
            var tile = _map.GetTileAt(X, GroundY);
            return _map.PlaceTile(tile.ChunkId, tile.GlobalId, Global.ReferenceItems[(int)seed].TileId);
        }

        private List<Entity.Item> Mine(int x, int y)
        {
            var tile = _map.GetTileAt(x, y);
            return _map.PerformActionOnTile(tile.ChunkId, tile.GlobalId, ToolAction.MineBlock);
        }

        private static List<CollisionTile> TreeTiles(Map.Map map) => map.Chunks.SelectMany(c => c.Tiles)
            .Where(t => TreeSpecies.IsTrunk(t.TileId) || TreeSpecies.IsLeaf(t.TileId)).ToList();

        [Theory]
        [InlineData(Items.YellowIpeSeed, TileType.YellowIpeSapling, TileType.YellowIpeBlossom)]
        [InlineData(Items.PinkIpeSeed, TileType.PinkIpeSapling, TileType.PinkIpeBlossom)]
        [InlineData(Items.PurpleIpeSeed, TileType.PurpleIpeSapling, TileType.PurpleIpeBlossom)]
        [InlineData(Items.WhiteIpeSeed, TileType.WhiteIpeSapling, TileType.WhiteIpeBlossom)]
        public void Seed_GrowsIntoAnIpeOfItsColor_ThatGivesTheSameSeed(Items seed, TileType sapling, TileType blossom)
        {
            Assert.True(UseSeed(seed));
            Assert.Equal(sapling, Get(X, GroundY - 1));

            _map.saplings.Update(SaplingManager.MaxGrowTime);

            Assert.Equal(TileType.IpeTrunk, Get(X, GroundY - 1));
            Assert.Equal(new[] { TileType.IpeTrunk, blossom }.ToHashSet(), TreeTiles(_map).Select(t => (TileType)t.TileId).ToHashSet());
            Assert.Empty(_map.saplings.TimeLeft);
            Assert.Equal(Global.ReferenceItems[(int)seed].Name, Global.ReferenceTiles[(int)blossom].BonusDropItem);
        }

        [Fact]
        public void Seed_DoesNotGrowOnSand()
        {
            Set(X, GroundY + 1, TileType.Stone);
            Set(X, GroundY, TileType.Sand);
            Assert.False(UseSeed(Items.PinkIpeSeed));
            Assert.True(UseSeed(Items.TreeSeed));
        }

        [Fact]
        public void MinedSapling_GivesItsSeedBack_AlsoWhenItsGroundIsMined()
        {
            Assert.True(UseSeed(Items.PurpleIpeSeed));
            Assert.Equal("Purple Ipe Seed", Assert.Single(Mine(X, GroundY - 1)).Name);

            Assert.True(UseSeed(Items.PurpleIpeSeed));
            for (int i = 0; i < 2; i++) Mine(X, GroundY);
            Assert.Equal(TileType.Air, Get(X, GroundY - 1));
            Assert.Equal("Purple Ipe Seed", Assert.Single(_map.UpdateModifiedTiles()).Item.Name);
        }

        [Fact]
        public void FelledIpes_GiveTheirWood_AndEnoughSeedsToPlantMore()
        {
            const int Trees = 200;
            int seeds = 0;
            for (int i = 0; i < Trees; i++)
            {
                Assert.True(FeatureGenerator.PlantTree(_map, X, GroundY - 1, new Random(i), TreeSpecies.Ipes[0]));
                var drops = Mine(X, GroundY - 1).Select(item => (item.Name, Quantity: 1))
                    .Concat(_map.UpdateModifiedTiles().Select(f => (f.Item.Name, f.Quantity))).ToList();

                Assert.Empty(TreeTiles(_map));
                Assert.All(drops, d => Assert.Contains(d.Name, new[] { "Ipe Wood", "Yellow Ipe Seed" }));
                seeds += drops.Where(d => d.Name == "Yellow Ipe Seed").Sum(d => d.Quantity);
            }
            Assert.InRange(seeds / (double)Trees, 1.5, 5);
        }

        [Fact]
        public void FellingInAMixedWood_LeavesNothingInTheAir()
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var random = new Random(seed);
                var feet = new List<int>();
                for (int x = X - 21; x <= X + 21; x += 7)
                {
                    var species = random.Next(2) == 0 ? TreeSpecies.Common : TreeSpecies.Ipes[random.Next(4)];
                    if (FeatureGenerator.PlantTree(_map, x, GroundY - 1, random, species)) feet.Add(x);
                }

                foreach (int foot in feet)
                {
                    for (int x = foot; x <= foot + 1; x++)
                    {
                        if (TreeSpecies.IsTrunk(_map.GetTileAt(x, GroundY - 1).TileId)) Mine(x, GroundY - 1);
                    }
                    Assert.All(feet.Where(x => x > foot), x => Assert.True(TreeSpecies.IsTrunk(_map.GetTileAt(x, GroundY - 1).TileId)));
                }
                Assert.True(TreeTiles(_map).Count == 0, $"seed {seed}: {TreeTiles(_map).Count} tiles left");
            }
        }

        [Fact]
        public void NewWorlds_HaveIpesOfEveryColor_AmongMoreCommonTrees()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                var map = CreateMap(48);
                WorldDecorator.PlantTrees(map, new Random(seed));

                var tiles = TreeTiles(map);
                Assert.All(TreeSpecies.Ipes, s => Assert.Contains(tiles, t => t.TileId == (int)s.Leaf));
                int Trunks(TileType type) => tiles.Count(t => t.TileId == (int)type);
                Assert.True(Trunks(TileType.TreeTrunk) > 2 * Trunks(TileType.IpeTrunk));
            }
        }

        [Fact]
        public void Torch_HangsFromAnIpe()
        {
            for (int y = GroundY - 8; y < GroundY; y++) Set(X, y, TileType.IpeTrunk);
            var side = _map.GetTileAt(X + 1, GroundY - 5);
            Assert.True(_map.PlaceItem(side.ChunkId, side.GlobalId, Global.ReferenceItems[(int)Items.Torch]));
            Assert.NotEqual(0, _map.GetAttachedOffset(side, _map.GetAttachedPose(side)));
        }

        [Fact]
        public void Autotile_EachSpeciesHasItsOwnTiles()
        {
            var leaves = TreeSpecies.Ipes.Append(TreeSpecies.Common).Select(s => s.Leaf).ToList();
            var used = new HashSet<Rectangle>();
            foreach (var leaf in leaves)
            {
                Set(X, 11, TileType.IpeTrunk);
                Set(X, 10, leaf);
                _map.UpdateModifiedTiles();
                Assert.True(used.Add(_map.GetTileAt(X, 10).SourceRectangle!.Value));
                Assert.True(used.Add(_map.GetTileAt(X, 11).UnderlaySourceRectangle!.Value)); // the blossoms behind the branch
            }
            Assert.NotEqual(TreeAutotile.GetWoodRectangle(TileType.TreeTrunk, 5), TreeAutotile.GetWoodRectangle(TileType.IpeTrunk, 5));
        }

        [Fact]
        public void Atlas_FitsInATexture()
        {
            const int Width = 96, MaxTextureSize = 4096;
            int Height = Global.AtlasMap.Values.Max(data => data.Rectangle.Bottom);
            GrassAutotile.ComposeFullAtlas(new Color[Width * Height], Width, Height, out int width, out int height);
            Assert.InRange(width, Width, MaxTextureSize);
            Assert.InRange(height, Height, MaxTextureSize);
        }

        [Fact]
        public void Atlas_HasSizesThatArePowersOfTwo_SoBlocksDontShowTheirNeighboursInIt()
        {
            const int Width = 96;
            int Height = Global.AtlasMap.Values.Max(data => data.Rectangle.Bottom);
            var pixels = GrassAutotile.ComposeFullAtlas(new Color[Width * Height], Width, Height, out int width, out int height);
            Assert.True(System.Numerics.BitOperations.IsPow2(width), $"width {width}");
            Assert.True(System.Numerics.BitOperations.IsPow2(height), $"height {height}");
            Assert.Equal(width * height, pixels.Length);
        }
    }
}
