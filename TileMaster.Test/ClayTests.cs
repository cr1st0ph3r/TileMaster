using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.WorldGeneration;
using TileMaster.WorldGeneration.Passes;
using Xunit;

namespace TileMaster.Test
{
    public class ClayTests
    {
        private static WorldGenContext CreateContext(int seed) =>
            new(seed, 48 * Global.ChunkSize, 24 * Global.ChunkSize, (int)(24 * Global.ChunkSize * 0.3), (int)(24 * Global.ChunkSize * 0.4));

        private static bool IsSoil(int tile) => (TileType)tile is TileType.Clay or TileType.Mud;

        [Fact]
        public void Mud_IsDriedIntoClay()
        {
            TestHelper.Initialize();
            var station = new ProcessingStation("Furnace");
            station.Inputs[0] = new InventoryItem(Global.ReferenceItems[(int)Items.Mud], 5);

            station.Update(5, new CraftingManager().Recipes);

            Assert.Equal(((int)Items.Clay, 2), (station.Outputs[0].ItemId, station.Outputs[0].Quantity));
            Assert.Equal(1, station.Inputs[0].Quantity);
        }

        [Theory]
        [InlineData(Items.Clay, Items.ClayBrick, "ClayBrick1")]
        [InlineData(Items.Mud, Items.MudBrick, "MudBrick1")]
        public void Bricks_AreMadeAtTheCraftingTable_AndCanBePlacedAndMined(Items material, Items brick, string texture)
        {
            var map = TestHelper.CreateTestMap();
            var item = Global.ReferenceItems[(int)brick];
            var player = new Player();
            player.AddItem(Global.ReferenceItems[(int)material], 1);
            var crafting = new CraftingManager();
            Assert.DoesNotContain(crafting.GetAvailableRecipes(player), r => r.OutputItemId == item.Id);
            var recipe = Assert.Single(crafting.GetAvailableRecipes(player, "Crafting Table"), r => r.OutputItemId == item.Id);
            Assert.Equal(1, recipe.OutputQuantity);

            var tile = map.GetTileAt(5, 5);
            map.SetTile(map.GetTileAt(5, 6), (int)TileType.Stone);
            Assert.True(map.PlaceTile(1, tile.GlobalId, item.TileId));
            Assert.True(tile.IsSolid && tile.IsOccupied);
            Assert.Equal(Global.AtlasMap[texture].Rectangle, tile.SourceRectangle);
            var pickaxe = Global.ReferenceItems[(int)Items.Pickaxe];
            Assert.Same(item, Assert.Single(TestHelper.Mine(map, tile, pickaxe)));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)]
        [InlineData(73210455)]
        public void Patches_AreInTheGround_AlsoWithoutTheLakeBeds(int seed)
        {
            var passes = WorldGenerator.CreateDefaultPasses().Where(pass => pass is not LakeBedPass);
            var world = WorldGenerator.Generate(CreateContext(seed), passes);

            foreach (var type in new[] { TileType.Clay, TileType.Mud })
            {
                int total = 0, shallow = 0;
                for (int x = 0; x < world.Width; x++)
                    for (int y = 0; y < world.Height; y++)
                    {
                        if (world.Tiles[x, y] != (int)type) continue;
                        if (world.DarkForest?.Contains(x, y) == true) continue; // all of it is mud
                        total++;
                        if (y < world.Surface[x] + WorldGenContext.SurfaceThickness) shallow++;
                    }
                Assert.InRange(total, 500, world.Width * world.Height / 50);
                Assert.True(shallow > 50, $"{shallow} {type} close to the surface");
            }
        }

        [Theory]
        [InlineData(1)]
        [InlineData(4321)] // a cave lake of this one rises out of the ground, in the desert
        [InlineData(73210455)]
        public void WaterUnderTheSky_HasABedOfClayAndMud_AndCaveLakesDoNot(int seed)
        {
            var world = WorldGenerator.Generate(CreateContext(seed), WorldGenerator.CreateDefaultPasses());

            var found = new HashSet<TileType>();
            int bed = 0, rockBeds = 0;
            for (int x = 0; x < world.Width; x++)
                for (int y = 0; y < world.Height - 1; y++)
                {
                    int below = world.Tiles[x, y + 1];
                    if (world.Water[x, y] == 0 || world.Lava[x, y] || below == (int)TileType.Air) continue;
                    if (y >= world.Surface[x])
                    {
                        if (!IsSoil(below)) rockBeds++;
                        continue;
                    }
                    if ((TileType)below is TileType.VoidDirt or TileType.VoidStone or TileType.VoidGranite) continue; // the void keeps its own ground
                    Assert.True(IsSoil(below), $"{(TileType)below} at ({x}, {y + 1})");
                    found.Add((TileType)below);
                    bed++;
                }
            Assert.True(bed > 50, $"{bed} columns of lake bed");
            Assert.True(rockBeds > 500, $"{rockBeds} columns of cave lakes without it");
            Assert.Equal(2, found.Count);
        }
    }
}
