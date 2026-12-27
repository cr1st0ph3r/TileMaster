using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class TextureVariantTests
    {
        [Theory]
        [InlineData(TileType.Dirt, "Dirt1")]
        [InlineData(TileType.Stone, "Stone1")]
        [InlineData(TileType.Stalactite, "Stalactite1")]
        [InlineData(TileType.Stalagmite, "Stalagmite1")]
        [InlineData(TileType.Granite, "Granite1")]
        [InlineData(TileType.TallGrass, "TallGrass1")]
        public void ReloadingChunksInParallel_KeepsTheSameVariety(TileType type, string textureName)
        {
            var map = TestHelper.CreateTestMap();
            foreach (var tile in map.Chunks.SelectMany(c => c.Tiles)) map.SetTile(tile, (int)type);
            var before = map.Chunks.Select(Rectangles).ToList();
            SaveDataManager.SaveGame(new WorldData { WorldWidth = 2, WorldHeight = 2 },
                Enumerable.Range(0, map.Chunks.Length).ToDictionary(i => i + 1, i => map.Chunks[i]));

            // Several chunks load at once each time the player moves into a new area
            Parallel.For(0, 80, i => Assert.Equal(before[i % 4], Rectangles(SaveDataManager.LoadChunk(i % 4 + 1, map.ChunksPerRow))));

            var all = Global.AtlasMap[textureName].AlternativeRectangles;
            foreach (var chunk in before) Assert.Equal(all.ToHashSet(), chunk.Select(r => r.Value).ToHashSet());
        }

        [Fact]
        public void Variants_AreEvenlySpreadAlongARow()
        {
            TestHelper.Initialize();
            var grass = Global.AtlasMap["TallGrass1"];

            var counts = Enumerable.Range(0, 9000).GroupBy(x => grass.GetVariant(x, 40)).Select(g => g.Count()).ToList();

            Assert.Equal(9, counts.Count);
            Assert.All(counts, count => Assert.InRange(count, 800, 1200));
        }

        private static List<Rectangle?> Rectangles(Chunk chunk) => chunk.Tiles.Select(t => t.SourceRectangle).ToList();
    }
}
