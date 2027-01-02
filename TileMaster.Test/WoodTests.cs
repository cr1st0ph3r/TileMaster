using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using TileMaster.UI;
using TileMaster.WorldGeneration;
using Xunit;

namespace TileMaster.Test
{
    /// <summary>The kinds of wood: which tree gives each, and what they are good for.</summary>
    public class WoodTests
    {
        private const int GroundY = 45;
        private const int X = 48;

        private static readonly Items[] Woods = { Items.Wood, Items.BorealWood, Items.PalmWood, Items.IpeWood, Items.VoidWood, Items.QuartzWood, Items.AshWood };

        private readonly Map.Map _map = TestHelper.CreateTestMap(3, 2);
        private readonly CraftingManager _crafting = new CraftingManager();
        private readonly Player _player = new Player();

        private static Item Get(Items item) => Global.ReferenceItems[(int)item];

        private Recipe RecipeOf(Items item) => Assert.Single(_crafting.Recipes, r => r.OutputItemId == (int)item);

        private int Count(Items item) => _crafting.GetTotalItemQuantity(_player, (int)item);

        public static IEnumerable<object[]> EveryWood() => Woods.Select(w => new object[] { w });

        [Theory]
        [InlineData(TileType.DirtWithGrass, false, Items.Wood)]
        [InlineData(TileType.Snow, false, Items.BorealWood)]
        [InlineData(TileType.Sand, false, Items.PalmWood)]
        [InlineData(TileType.DirtWithGrass, true, Items.IpeWood)]
        [InlineData(TileType.VoidGrass, false, Items.VoidWood)]
        [InlineData(TileType.Amethyst, false, Items.QuartzWood)]
        [InlineData(TileType.AshGrass, false, Items.AshWood)]
        public void EachTree_OnlyGivesItsOwnWood(TileType soil, bool isIpe, Items wood)
        {
            for (int x = 0; x < _map.TilesWide; x++)
            {
                _map.SetTile(_map.GetTileAt(x, GroundY + 1), (int)TileType.Stone); // holds the sand
                _map.SetTile(_map.GetTileAt(x, GroundY), (int)soil);
            }

            var species = isIpe ? TreeSpecies.Ipes : Geode.IsQuartz((int)soil) ? TreeSpecies.Crystals : new TreeSpecies[] { null! };
            for (int seed = 0; seed < 12; seed++)
            {
                Assert.True(FeatureGenerator.PlantTree(_map, X, GroundY - 1, new Random(seed), species[seed % species.Length]));

                var drops = new List<string>();
                for (int x = X; x <= X + 1; x++) // some trunks are two tiles wide
                {
                    var foot = _map.GetTileAt(x, GroundY - 1);
                    if (TreeSpecies.IsTrunk(foot.TileId)) drops.AddRange(TestHelper.Mine(_map, foot, null!).Select(i => i.Name));
                }
                drops.AddRange(_map.UpdateModifiedTiles().Select(f => f.Item.Name));

                Assert.Equal(Get(wood).Name, Assert.Single(drops.Where(name => !name.EndsWith("Seed")).Distinct()));
                Assert.DoesNotContain(_map.Chunks.SelectMany(c => c.Tiles), t => TreeSpecies.IsTrunk(t.TileId) || TreeSpecies.IsLeaf(t.TileId));
            }
        }

        [Theory]
        [MemberData(nameof(EveryWood))]
        public void AnyWood_MakesEverythingButTheBlocksOfOthers_AndTheVoidBowAndArrows(Items wood)
        {
            var blocks = new[] { Items.WoodenBlock, Items.BorealWoodBlock, Items.PalmWoodBlock, Items.IpeWoodBlock, Items.VoidWoodBlock, Items.QuartzWoodBlock, Items.AshWoodBlock };
            var recipes = _crafting.Recipes.Where(r => r.Ingredients.Any(i => Woods.Any(w => i.Accepts((int)w)))).ToList();
            Assert.True(recipes.Count > 15);

            foreach (var recipe in recipes.Where(r => !blocks.Concat(new[] { Items.VoidArrow, Items.VoidBow }).Contains((Items)r.OutputItemId)))
            {
                var ingredient = Assert.Single(recipe.Ingredients, i => i.Accepts((int)wood));
                Assert.Equal("Any Wood", ingredient.Name);
                Assert.Equal(Woods.Select(w => (int)w), ingredient.ItemIds);
            }

            _player.AddItem(Get(wood), 1);
            var available = _crafting.GetAvailableRecipes(_player).Select(r => (Items)r.OutputItemId).ToHashSet();
            Assert.Equal(new[] { Items.WoodenPlatform, blocks[Array.IndexOf(Woods, wood)] }.ToHashSet(), available);
        }

        [Fact]
        public void Woods_CanBeMixed_AndTheCommonOneIsUsedFirst()
        {
            _player.AddItem(Get(Items.IpeWood), 5);
            _player.AddItem(Get(Items.BorealWood), 4);
            var table = RecipeOf(Items.CraftingTable);
            Assert.False(_crafting.Craft(_player, table)); // 9 of 10
            Assert.Equal((5, 4), (Count(Items.IpeWood), Count(Items.BorealWood)));

            _player.AddItem(Get(Items.Wood), 3);
            Assert.Equal(12, _crafting.GetOwnedQuantity(_player, Assert.Single(table.Ingredients)));
            Assert.True(_crafting.Craft(_player, table));

            Assert.Equal((0, 0, 2), (Count(Items.Wood), Count(Items.BorealWood), Count(Items.IpeWood)));
            Assert.Equal(1, Count(Items.CraftingTable));
        }

        [Fact]
        public void Stations_TakeAnyOfAGroup_AlsoMixed()
        {
            var recipe = Assert.Single(Data.DataLoader.ParseRecipes(
                """[{ "Name": "Test", "Station": "Furnace", "Ingredients": { "Any Wood": 3 }, "Output": "Stone", "Time": 1 }]""", Global.ReferenceItems));
            var station = new ProcessingStation("Furnace", inputSlots: 2);
            station.Inputs[0] = new InventoryItem(Get(Items.PalmWood), 2);
            station.Inputs[1] = new InventoryItem(Get(Items.IpeWood), 2);

            station.Update(1, new[] { recipe });

            Assert.Null(station.Inputs[0]);
            Assert.Equal(1, station.Inputs[1].Quantity);
            Assert.Equal((int)Items.Stone, station.Outputs[0].ItemId);
        }

        [Theory]
        [InlineData(Items.BorealWood, Items.BorealWoodBlock)]
        [InlineData(Items.PalmWood, Items.PalmWoodBlock)]
        [InlineData(Items.IpeWood, Items.IpeWoodBlock)]
        [InlineData(Items.QuartzWood, Items.QuartzWoodBlock)]
        [InlineData(Items.AshWood, Items.AshWoodBlock)]
        public void Block_IsMadeFromItsWood_HasSlopes_AndGivesItselfBack(Items wood, Items block)
        {
            _player.AddItem(Get(wood), 1);
            Assert.True(_crafting.Craft(_player, RecipeOf(block)));
            Assert.Equal((0, 5), (Count(wood), Count(block)));
            Assert.Equal("Block", ItemDetails.For(Get(block), Global.ReferenceItems, _crafting.Recipes).Kind);

            var tile = _map.GetTileAt(5, 5);
            _map.SetTile(_map.GetTileAt(5, 6), (int)TileType.Stone);
            Assert.True(_map.PlaceTile(tile.ChunkId, tile.GlobalId, Get(block).TileId));
            Assert.Equal(block.ToString(), ((TileType)tile.TileId).ToString());

            var textures = new HashSet<Microsoft.Xna.Framework.Rectangle?> { tile.SourceRectangle, Global.AtlasMap["WoodenBlock1"].Rectangle };
            Assert.Equal(2, textures.Count);
            for (int rotation = 0; rotation < 4; rotation++)
            {
                _map.HammerTile(tile);
                Assert.Equal(rotation, tile.SlopeRotation);
                Assert.True(textures.Add(tile.SourceRectangle));
            }

            Assert.Same(Get(block), Assert.Single(TestHelper.Mine(_map, tile, Get(Items.Pickaxe))));
        }
    }
}
