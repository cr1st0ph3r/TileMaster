using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Manager;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class StructureTests
    {
        private const int Ground = 40;

        /// <summary>A map wide enough for several structures, with ground at the given row of each column.</summary>
        private static Map.Map CreateMap(Func<int, int> ground, TileType soil = TileType.Dirt)
        {
            var map = TestHelper.CreateTestMap(48, 2);
            for (int x = 0; x < Global.MapWidth; x++)
            {
                for (int y = ground(x); y < Global.MapHeight; y++) map.GetTileAt(x, y).TileId = (int)soil;
                for (int y = ground(x); y < Global.MapHeight; y++) map.GetTileAt(x, y).IsSolid = true;
            }
            return map;
        }

        private static List<string> FindItems(Map.Map map, Rectangle area)
        {
            var names = new List<string>();
            for (int x = area.Left; x < area.Right; x++)
                for (int y = area.Top; y < area.Bottom; y++)
                    if (map.GetTileAt(x, y).PlacedItem is { } item) names.Add(item.Name);
            return names.Order().ToList();
        }

        [Fact]
        public void Plans_AreRectangular_AndStandOnAFullFloor()
        {
            foreach (var structure in Structure.Common.Append(Structure.Workshop))
            {
                Assert.All(structure.Rows, row => Assert.Equal(structure.Width, row.Length));
                Assert.All(structure.Rows[^1].Trim(), symbol => Assert.Equal('#', symbol));
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        public void Worlds_HaveFewStructures_AndOneWorkshopWithEverything(int seed)
        {
            var map = CreateMap(x => Ground + x / 30 % 2);
            var built = StructureGenerator.Generate(map, new Random(seed));

            Assert.Equal(4, built.Count);
            var workshop = Assert.Single(built, b => b.Structure == Structure.Workshop).Area;
            Assert.Equal(new[] { "Anvil", "Chest", "Furnace" }, FindItems(map, workshop));
            Assert.All(built.Where(b => b.Area != workshop), b => Assert.Empty(FindItems(map, b.Area)));

            int spawn = Global.MapWidth / 2;
            Assert.All(built, b => Assert.True(b.Area.Right <= spawn - 40 || b.Area.Left >= spawn + 40));
            var ordered = built.OrderBy(b => b.Area.Left).ToList();
            for (int i = 1; i < ordered.Count; i++) Assert.True(ordered[i].Area.Left - ordered[i - 1].Area.Right >= 80);
        }

        [Fact]
        public void Chest_HasItems_AndTheStationsWork()
        {
            var map = CreateMap(_ => Ground);
            var area = StructureGenerator.Generate(map, new Random(5)).Single(b => b.Structure == Structure.Workshop).Area;
            var tiles = Enumerable.Range(area.Left, area.Width)
                .SelectMany(x => Enumerable.Range(area.Top, area.Height).Select(y => map.GetTileAt(x, y))).ToList();

            var chest = ContainerManager.GetContainer(tiles.Single(t => t.PlacedItem?.Name == "Chest").ContainerId.Value);
            var names = chest.Items.Values.Where(slot => slot != null).Select(slot => slot.Item.Name).ToList();
            Assert.Contains("Hammer", names);
            Assert.Contains("Torch", names);
            Assert.All(chest.Items.Values.Where(slot => slot != null), slot => Assert.InRange(slot.Quantity, 1, slot.Item.StackSize));
            Assert.NotNull(StationManager.Get(tiles.Single(t => t.PlacedItem?.Name == "Furnace").ContainerId));
        }

        [Fact]
        public void Structures_AreWornDown_ButKeepTheirFloor()
        {
            var map = CreateMap(_ => Ground);
            var plan = Structure.Workshop;
            int top = Ground - plan.Height + 1;
            StructureGenerator.Build(map, plan, 100, top, new Random(1));

            int planned = plan.Rows.Sum(row => row.Count(symbol => symbol is '#' or 'R'));
            int standing = 0;
            for (int x = 100; x < 100 + plan.Width; x++)
                for (int y = top; y <= Ground; y++)
                    if ((TileType)map.GetTileAt(x, y).TileId is TileType.WoodenBlock or TileType.RoofTiles) standing++;
            Assert.InRange(standing, planned / 2, planned - 1);
            for (int x = 102; x <= 114; x++) Assert.Equal((int)TileType.WoodenBlock, map.GetTileAt(x, Ground).TileId);
        }

        [Fact]
        public void LowerGround_IsFilledUpToTheFloor()
        {
            var map = CreateMap(x => x < 108 ? Ground : Ground + 2);
            StructureGenerator.Build(map, Structure.Workshop, 100, Ground - Structure.Workshop.Height + 1, new Random(1));

            for (int x = 108; x <= 114; x++)
                for (int y = Ground; y < Ground + 2; y++) Assert.True(map.GetTileAt(x, y).IsSolid, $"({x}, {y}) is open");
        }

        [Fact]
        public void RoughWorlds_StillHaveAWorkshop()
        {
            var map = CreateMap(x => Ground + x % 10 / 2);
            Assert.Equal(Structure.Workshop, Assert.Single(StructureGenerator.Generate(map, new Random(1))).Structure);
        }

        [Fact]
        public void OnSand_TheyAreMadeOfSandstone()
        {
            var map = CreateMap(_ => Ground, TileType.Sand);
            StructureGenerator.Build(map, Structure.Workshop, 100, Ground - Structure.Workshop.Height + 1, new Random(1));
            Assert.Equal((int)TileType.SandstoneBrick, map.GetTileAt(105, Ground).TileId);
        }

        [Fact]
        public void TreesAndSlopes_KeepAwayFromThem()
        {
            var map = CreateMap(x => Ground + x / 30 % 2);
            for (int x = 0; x < Global.MapWidth; x++) map.GetTileAt(x, Ground + x / 30 % 2).TileId = (int)TileType.DirtWithGrass;
            var built = StructureGenerator.Generate(map, new Random(1));
            var reserved = StructureGenerator.GetReservedColumns(built);

            Assert.True(WorldDecorator.PlantTrees(map, new Random(1), reserved) > 0);
            WorldDecorator.AddSlopes(map, new Random(1), reserved);
            foreach (var (_, area) in built)
                for (int x = area.Left; x < area.Right; x++)
                    for (int y = 0; y <= area.Bottom; y++)
                    {
                        var tile = map.GetTileAt(x, y);
                        Assert.False(tile.IsSlope || TreeSpecies.IsTrunk(tile.TileId) || TreeSpecies.IsLeaf(tile.TileId), $"({x}, {y})");
                    }
        }
    }
}
