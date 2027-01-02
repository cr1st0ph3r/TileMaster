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
            for (int x = 0; x < map.TilesWide; x++)
            {
                for (int y = ground(x); y < map.TilesHigh; y++) map.GetTileAt(x, y).TileId = (int)soil;
                for (int y = ground(x); y < map.TilesHigh; y++) map.GetTileAt(x, y).IsSolid = true;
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
            foreach (var structure in Structure.Ruins)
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
            var workshop = Assert.Single(built, b => b.Structure.IsWorkshop).Area;
            var stations = new[] { "Anvil", "Chest", "Furnace" };
            Assert.Equal(stations, FindItems(map, workshop).Intersect(stations));
            Assert.All(built.Where(b => b.Area != workshop), b => Assert.Empty(FindItems(map, b.Area).Intersect(stations)));

            int spawn = map.TilesWide / 2;
            Assert.All(built, b => Assert.True(b.Area.Right <= spawn - 40 || b.Area.Left >= spawn + 40));
            var ordered = built.OrderBy(b => b.Area.Left).ToList();
            for (int i = 1; i < ordered.Count; i++) Assert.True(ordered[i].Area.Left - ordered[i - 1].Area.Right >= 80);
        }

        [Fact]
        public void Chest_HasItems_AndTheStationsWork()
        {
            var map = CreateMap(_ => Ground);
            var area = StructureGenerator.Generate(map, new Random(5)).Single(b => b.Structure.IsWorkshop).Area;
            var tiles = Enumerable.Range(area.Left, area.Width)
                .SelectMany(x => Enumerable.Range(area.Top, area.Height).Select(y => map.GetTileAt(x, y))).ToList();

            var chest = map.containers.GetContainer(tiles.Single(t => t.PlacedItem?.Name == "Chest").ContainerId.Value);
            var names = chest.Items.Values.Where(slot => slot != null).Select(slot => slot.Item.Name).ToList();
            Assert.Contains("Hammer", names);
            Assert.Contains("Torch", names);
            Assert.All(chest.Items.Values.Where(slot => slot != null), slot => Assert.InRange(slot.Quantity, 1, slot.Item.StackSize));
            Assert.NotNull(map.stations.Get(tiles.Single(t => t.PlacedItem?.Name == "Furnace").ContainerId));
        }

        [Fact]
        public void Houses_AreWornDown_ButKeepTheirFloor()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var map = CreateMap(_ => Ground);
                var plan = HousePlanner.PlanWorkshop(new Random(seed));
                int top = Ground - plan.Height + 1;
                StructureGenerator.Build(map, plan, 100, top, new Random(1));

                int planned = 0, standing = 0;
                for (int x = 0; x < plan.Width; x++)
                {
                    for (int y = 0; y < plan.Height - 1; y++)
                    {
                        if (plan.Rows[y][x] == ' ') continue;
                        planned++;
                        if (map.GetTileAt(100 + x, top + y).TileId != (int)TileType.Air) standing++;
                    }
                    if (plan.Rows[^1][x] != ' ') Assert.Equal((int)TileType.StoneBrick, map.GetTileAt(100 + x, Ground).TileId);
                }
                Assert.InRange(standing, planned * 3 / 4, planned - 1);
            }
        }

        [Fact]
        public void LowerGround_IsFilledUpToTheFloor_WithStepsToTheEntrance()
        {
            var map = CreateMap(_ => Ground + 3);
            for (int seed = 0; seed < 10; seed++)
            {
                var plan = HousePlanner.Plan(new Random(seed));
                int left = 100 + seed * 60;
                StructureGenerator.Build(map, plan, left, Ground - plan.Height + 1, new Random(1));

                for (int x = 0; x < plan.Width; x++)
                    for (int y = Ground; plan.Rows[^1][x] != ' ' && y < Ground + 3; y++) Assert.True(map.GetTileAt(left + x, y).IsSolid, $"({x}, {y}) is open");

                int side = plan.IsEntranceOnTheRight ? 1 : -1;
                for (int step = 0; step < 3; step++)
                {
                    var tile = map.GetTileAt(left + plan.Entrance + side * (step + 1), Ground + step);
                    Assert.True(tile.IsSlope && tile.SlopeRotation == (side > 0 ? 1 : 0), $"seed {seed}, step {step}");
                }
            }
        }

        [Fact]
        public void RoughWorlds_StillHaveAWorkshop()
        {
            var map = CreateMap(x => Ground + x % 10);
            Assert.True(Assert.Single(StructureGenerator.Generate(map, new Random(1))).Structure.IsWorkshop);
        }

        [Theory]
        [InlineData(TileType.Sand, TileType.SandstoneBrick)]
        [InlineData(TileType.Snow, TileType.StoneBrick)]
        [InlineData(TileType.DirtWithGrass, TileType.StoneBrick)]
        public void Houses_AreMadeOfWhatSuitsTheGround(TileType ground, TileType foundation)
        {
            var map = CreateMap(_ => Ground, ground);
            var plan = HousePlanner.PlanWorkshop(new Random(1));
            StructureGenerator.Build(map, plan, 100, Ground - plan.Height + 1, new Random(1));
            Assert.Equal((int)foundation, map.GetTileAt(100 + plan.Entrance, Ground).TileId);
        }

        [Fact]
        public void OnSand_RuinsAreMadeOfSandstone()
        {
            var map = CreateMap(_ => Ground, TileType.Sand);
            var ruin = Structure.Ruins[0];
            StructureGenerator.Build(map, ruin, 100, Ground - ruin.Height + 1, new Random(1));
            Assert.Equal((int)TileType.SandstoneBrick, map.GetTileAt(105, Ground).TileId);
        }

        [Fact]
        public void TreesAndSlopes_KeepAwayFromThem()
        {
            var map = CreateMap(x => Ground + x / 30 % 2);
            for (int x = 0; x < map.TilesWide; x++) map.GetTileAt(x, Ground + x / 30 % 2).TileId = (int)TileType.DirtWithGrass;
            var built = StructureGenerator.Generate(map, new Random(1));
            var reserved = StructureGenerator.GetReservedColumns(built, map.TilesWide);

            Assert.True(WorldDecorator.PlantTrees(map, new Random(1), reserved) > 0);
            WorldDecorator.AddSlopes(map, new Random(1), reserved);
            foreach (var (_, area) in built)
                for (int x = area.Left; x < area.Right; x++)
                    for (int y = 0; y <= area.Bottom; y++)
                    {
                        var tile = map.GetTileAt(x, y);
                        // Houses have slopes of their own, but not of soil
                        bool isSlopeOfTheGround = tile.IsSlope && ((TileType)tile.TileId is TileType.Dirt or TileType.DirtWithGrass);
                        Assert.False(isSlopeOfTheGround || TreeSpecies.IsTrunk(tile.TileId) || TreeSpecies.IsLeaf(tile.TileId), $"({x}, {y})");
                    }
        }
    }
}
