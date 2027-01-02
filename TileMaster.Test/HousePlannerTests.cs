using Microsoft.Xna.Framework;
using TileMaster.Entity.Enums;
using TileMaster.Map;
using Xunit;

namespace TileMaster.Test
{
    public class HousePlannerTests
    {
        private const int Seeds = 500;

        /// <summary>How high the player can jump, in tiles.</summary>
        private const int JumpHeight = 3;

        private static readonly List<Structure> Plans = CreatePlans();

        private static List<Structure> CreatePlans()
        {
            TestHelper.Initialize();
            return Enumerable.Range(0, Seeds).Select(seed => HousePlanner.Plan(new Random(seed), isSmall: seed % 5 == 0))
                .Concat(Enumerable.Range(0, Seeds / 5).Select(seed => HousePlanner.PlanWorkshop(new Random(seed)))).ToList();
        }

        private static char Front(Structure plan, int x, int y) =>
            x < 0 || y < 0 || x >= plan.Width || y >= plan.Height ? ' ' : plan.Rows[y][x];

        private static bool IsInside(Structure plan, int x, int y) => Front(plan, x, y) == ' ' && plan.Walls[y][x] != ' ';

        /// <summary>The floors over the ground that have furniture, which the player must be able to get to.</summary>
        private static List<int> UpperFloors(Structure plan) => plan.Furniture
            .Where(piece => !Global.ReferenceItems[(int)piece.Item].AttachesToBlocks)
            .Select(piece => piece.Tile.Y + Global.ReferenceItems[(int)piece.Item].Height).Where(y => y < plan.Height - 1).Distinct().ToList();

        [Fact]
        public void Plans_HaveTwoLayersOfTheSameSize_AndOnlyKnownBlocks()
        {
            var style = HouseStyle.For(TileType.Dirt)[0];
            Assert.All(Plans, plan =>
            {
                Assert.Equal(plan.Rows.Length, plan.Walls.Length);
                Assert.All(plan.Rows.Concat(plan.Walls), row => Assert.Equal(plan.Width, row.Length));
                foreach (char symbol in plan.Rows.Concat(plan.Walls).SelectMany(row => row).Where(symbol => symbol != ' ').Distinct()) style.GetBlock(symbol);
                Assert.Matches("^ *S+ *$", plan.Rows[^1]);
            });
        }

        [Fact]
        public void Houses_AreOfManySizes_WithUpToFourFloors()
        {
            Assert.True(Plans.Select(plan => plan.Width).Distinct().Count() > 15);
            Assert.Equal(new[] { "Cottage", "House", "Tower", "Workshop" }, Plans.Select(plan => plan.Name).Distinct().Order());
            var floors = Plans.Where(plan => plan.Name == "House").Select(plan => UpperFloors(plan).Count).ToHashSet();
            Assert.Superset(new HashSet<int> { 0, 1, 2, 3 }, floors);
        }

        [Fact]
        public void EveryFloor_CanBeReachedByJumping()
        {
            Assert.All(Plans, plan =>
            {
                foreach (int floor in UpperFloors(plan))
                {
                    bool isReached = Enumerable.Range(0, plan.Width - 2).Any(x => Enumerable.Range(x, 3).All(column =>
                        Front(plan, column, floor) == '=' && Front(plan, column, floor + JumpHeight) == '='
                        // The player fits over both, and the next floor or landing is not too far down
                        && Enumerable.Range(1, 3).All(up => Front(plan, column, floor - up) is ' ' or '=')
                        && Front(plan, column, floor + 2 * JumpHeight) is '-' or 'S' or '='));
                    Assert.True(isReached, $"{plan.Name}, row {floor}:\n{string.Join("\n", plan.Rows)}");
                }
            });
        }

        [Fact]
        public void Entrance_IsOpen_AndLevelWithTheFloor()
        {
            Assert.All(Plans, plan =>
            {
                int inwards = plan.IsEntranceOnTheRight ? -1 : 1;
                Assert.Equal('S', Front(plan, plan.Entrance, plan.Height - 1));
                // From there through the doorway, into the room
                for (int step = 0; step < 4; step++)
                    for (int up = 1; up <= 3; up++) Assert.Contains(Front(plan, plan.Entrance + step * inwards, plan.Height - 1 - up), " ="); // platforms are in nobody's way
            });
        }

        [Fact]
        public void Furniture_StandsOnAFloor_AndOverlapsNothing()
        {
            Assert.All(Plans, plan =>
            {
                var taken = new HashSet<Point>();
                foreach (var (type, tile) in plan.Furniture)
                {
                    var item = Global.ReferenceItems[(int)type];
                    for (int x = tile.X; x < tile.X + item.Width; x++)
                    {
                        for (int y = tile.Y; y < tile.Y + item.Height; y++)
                        {
                            Assert.Equal(' ', Front(plan, x, y));
                            Assert.True(taken.Add(new Point(x, y)), $"{item.Name} overlaps something");
                        }
                        if (!item.AttachesToBlocks) Assert.Contains(Front(plan, x, tile.Y + item.Height), "S-=B");
                    }
                }
            });
        }

        [Fact]
        public void Workshop_HasItsStations()
        {
            Assert.All(Plans.Where(plan => plan.IsWorkshop), plan =>
            {
                foreach (var item in new[] { Items.Furnace, Items.Anvil, Items.Chest }) Assert.Single(plan.Furniture, piece => piece.Item == item);
            });
        }

        [Fact]
        public void Chairs_StandOnTheLeftOfTheirTable_AlsoInMirroredHouses()
        {
            var chairs = Plans.SelectMany(plan => plan.Furniture.Where(piece => piece.Item == Items.WoodenChair).Select(chair => (plan, chair.Tile))).ToList();
            Assert.Contains(chairs, pair => pair.plan.IsEntranceOnTheRight);
            Assert.All(chairs, pair => Assert.Contains((Items.WoodenTable, new Point(pair.Tile.X + 1, pair.Tile.Y)), pair.plan.Furniture));
        }

        [Fact]
        public void WellKeptHouses_GetAllTheirFurniture()
        {
            foreach (int seed in Enumerable.Range(0, 100))
            {
                var plan = Plans[seed] with { Wear = 0 };
                var map = TestHelper.CreateTestMap(4, 2);
                for (int x = 0; x < map.TilesWide; x++) map.SetTile(map.GetTileAt(x, 50), (int)TileType.Dirt);
                StructureGenerator.Build(map, plan, 20, 50 - plan.Height + 1, new Random(seed));

                Assert.All(plan.Furniture, piece =>
                    Assert.Equal((int)piece.Item, map.GetTileAt(20 + piece.Tile.X, 50 - plan.Height + 1 + piece.Tile.Y).PlacedItem?.Id));
            }
        }

        [Fact]
        public void SameSeed_GivesTheSameHouse()
        {
            Assert.Equal(HousePlanner.Plan(new Random(7)).Rows, HousePlanner.Plan(new Random(7)).Rows);
        }
    }
}
