using Microsoft.Xna.Framework;
using Newtonsoft.Json;
using TileMaster.Data;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Manager;
using TileMaster.Map;
using TileMaster.Model;
using Xunit;
using Xunit.Abstractions;

namespace TileMaster.Test
{
    public class UndergroundStructureTests
    {
        private const int TunnelGap = 24;
        private const int TunnelHeight = 6;

        private readonly ITestOutputHelper _output;

        public UndergroundStructureTests(ITestOutputHelper output) => _output = output;

        /// <summary>Unlike <see cref="Map.Map.SetTile(Tile, int, string, float)"/>, it doesn't track the change, which is slow for this many tiles.</summary>
        private static void Set(CollisionTile tile, TileType type)
        {
            tile.TileId = (int)type;
            tile.IsSolid = Global.ReferenceTiles[(int)type].IsSolid;
        }

        /// <summary>A narrow map as deep as a real one, of rock with tunnels from side to side.</summary>
        private static Map.Map CreateMap(TileType rock = TileType.Stone)
        {
            var map = TestHelper.CreateTestMap(12, WorldSize.Small.Height);
            for (int y = map.GroundLevel; y < map.TilesHigh; y++)
            {
                if (y % TunnelGap < TunnelHeight) continue;
                for (int x = 0; x < map.TilesWide; x++) Set(map.GetTileAt(x, y), rock);
            }
            return map;
        }

        private static IEnumerable<CollisionTile> GetTiles(Map.Map map, Rectangle area) =>
            Enumerable.Range(area.Top, area.Height).SelectMany(y => Enumerable.Range(area.Left, area.Width).Select(x => map.GetTileAt(x, y)));

        private static CollisionTile FindChest(Map.Map map, Rectangle area) => Assert.Single(GetTiles(map, area), t => t.PlacedItem?.Name == "Chest");

        private static List<InventoryItem> GetLoot(Map.Map map, CollisionTile chest) =>
            map.containers.GetContainer(chest.ContainerId!.Value).Items.Values.Where(slot => slot != null).ToList();

        [Fact]
        public void Plans_HaveAChest_AnEntrance_AndAFullFloor()
        {
            foreach (var plan in Structure.Underground)
            {
                Assert.All(plan.Rows, row => Assert.Equal(plan.Width, row.Length));
                Assert.All(plan.Rows[^1], symbol => Assert.Equal('#', symbol));
                Assert.All(plan.Rows[^4..^1], row => Assert.Equal('.', row[0]));
                Assert.Single(string.Concat(plan.Rows), 'C');
                for (int row = 0; row < plan.Height; row++)
                    for (int column = 0; column < plan.Width; column++)
                        if (Structure.PlacedItems.TryGetValue(plan.Rows[row][column], out var item))
                            Assert.Equal(plan.Height - 1, row + Math.Max(1, Global.ReferenceItems[(int)item].Height));
            }
            foreach (var layer in new[] { Layer.Caverns, Layer.Underground, Layer.Underworld })
                Assert.Contains(Structure.Underground, plan => plan.Layers.Contains(layer));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        public void EveryLayer_HasThem_WithTheChestOfItsTier(int seed)
        {
            var map = CreateMap();
            var built = StructureGenerator.GenerateUnderground(map, new Random(seed));

            foreach (var layer in new[] { Layer.Caverns, Layer.Underground, Layer.Underworld }) Assert.Contains(built, b => map.GetLayer(b.Area.Top) == layer);
            foreach (var (structure, area) in built)
            {
                var layer = map.GetLayer(area.Top);
                Assert.Contains(layer, structure.Layers);

                var tier = Assert.Single(Global.LootTiers, t => t.Layer == layer);
                var loot = GetLoot(map, FindChest(map, area));
                Assert.Contains(loot[0].ItemId, tier.OneOf.Select(item => item.ItemId));
                Assert.All(loot.Skip(1), slot => Assert.Contains(slot.ItemId, tier.Items.Select(item => item.ItemId)));

                foreach (char symbol in "FAJ")
                    if (structure.Rows.Any(row => row.Contains(symbol)))
                        Assert.Single(GetTiles(map, area), t => t.PlacedItem?.Id == (int)Structure.PlacedItems[symbol]);
            }
            for (int i = 0; i < built.Count; i++)
                for (int j = 0; j < i; j++) Assert.False(built[i].Area.Intersects(built[j].Area));
        }

        [Fact]
        public void EveryLayer_HasAJewelcraftingStation_ThatIsPlacedInBothDirections()
        {
            TestHelper.Initialize();
            foreach (var layer in new[] { Layer.Caverns, Layer.Underground, Layer.Underworld })
                Assert.Contains(Structure.Underground, plan => plan.Layers.Contains(layer) && plan.Rows.Any(row => row.Contains('J')));

            foreach (var plan in Structure.Underground.Where(plan => plan.Rows.Any(row => row.Contains('J'))))
            {
                foreach (bool mirrored in new[] { false, true })
                {
                    var map = TestHelper.CreateTestMap(2, 1);
                    var area = new Rectangle(20, 10, plan.Width, plan.Height);
                    StructureGenerator.Build(map, plan, area.X, area.Y, new Random(1), mirrored);
                    var station = Assert.Single(GetTiles(map, area), t => t.PlacedItem?.Id == (int)Items.JewelcraftingStation);
                    Assert.Equal(area.Bottom - 3, station.Y);
                }
            }
        }

        [Fact]
        public void Chests_CanBeReachedFromTheCave()
        {
            for (int seed = 0; seed < 5; seed++)
            {
                var map = CreateMap();
                foreach (var (structure, area) in StructureGenerator.GenerateUnderground(map, new Random(seed)))
                {
                    var chest = FindChest(map, area);
                    int floor = area.Bottom - 1;
                    bool IsOpen(int x) => Enumerable.Range(floor - 3, 3).All(y => !map.GetTileAt(x, y).IsSolid);
                    bool fromLeft = Enumerable.Range(area.Left - 1, chest.X - area.Left + 1).All(IsOpen);
                    bool fromRight = Enumerable.Range(chest.X, area.Right - chest.X + 1).All(IsOpen);
                    Assert.True(fromLeft || fromRight, $"{structure.Name} at {area}, seed {seed}");
                    Assert.All(Enumerable.Range(area.Left, area.Width), x => Assert.True(map.GetTileAt(x, floor).IsSolid));
                }
            }
        }

        [Fact]
        public void SomeHaveALight_AtTheEntrance()
        {
            TestHelper.Initialize();
            var lights = new List<string>();
            int total = 0;
            for (int seed = 0; seed < 100; seed++)
            {
                var map = TestHelper.CreateTestMap(2, 1);
                var plan = Structure.Underground[seed % Structure.Underground.Length];
                bool mirrored = seed / Structure.Underground.Length % 2 == 0;
                var area = new Rectangle(20, 10, plan.Width, plan.Height);
                StructureGenerator.Build(map, plan, area.X, area.Y, new Random(seed), mirrored);
                total++;

                var lit = GetTiles(map, area).Where(t => t.PlacedItem is { IsLightSource: true, LightsOnlyWhenActive: false }).ToList();
                if (lit.Count == 0) continue;
                var light = Assert.Single(lit);
                lights.Add(light.PlacedItem.Name);
                Assert.Equal(area.Bottom - 2, light.Y);
                Assert.InRange(mirrored ? area.Right - 1 - light.X : light.X - area.Left, 0, 2);
            }
            Assert.InRange(lights.Count, total * 45 / 100, total * 75 / 100);
            Assert.Equal(new[] { "Lantern", "Torch" }, lights.Distinct().Order());
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void TheyKeepAwayFromLavaAndSand(bool lava)
        {
            var map = CreateMap(lava ? TileType.Stone : TileType.Sand);
            if (lava)
            {
                foreach (var tile in map.Chunks.SelectMany(c => c.Tiles).Where(t => !t.IsSolid && t.Y > map.GroundLevel)) { tile.Water = 1; tile.IsLava = true; }
            }
            Assert.Empty(StructureGenerator.GenerateUnderground(map, new Random(1)));
        }

        [Fact]
        public void Spikes_DoNotFloatAroundThem()
        {
            var map = CreateMap();
            foreach (var tile in map.Chunks.SelectMany(c => c.Tiles).Where(t => t.Y > map.GroundLevel && !t.IsSolid).ToList())
            {
                if (map.GetTileAt(tile.X, tile.Y - 1)?.IsSolid == true) Set(tile, TileType.Stalactite);
                else if (map.GetTileAt(tile.X, tile.Y + 1)?.IsSolid == true) Set(tile, TileType.Stalagmite);
            }
            Assert.NotEmpty(StructureGenerator.GenerateUnderground(map, new Random(1)));

            foreach (var tile in map.Chunks.SelectMany(c => c.Tiles))
            {
                if (tile.TileId == (int)TileType.Stalactite) Assert.True(map.GetTileAt(tile.X, tile.Y - 1).IsSolid, $"({tile.X}, {tile.Y})");
                if (tile.TileId == (int)TileType.Stalagmite) Assert.True(map.GetTileAt(tile.X, tile.Y + 1).IsSolid, $"({tile.X}, {tile.Y})");
            }
        }

        [Fact]
        public void Tiers_GetBetterWithDepth_AndAreFoundByLayer()
        {
            TestHelper.Initialize();
            Assert.Equal("Workshop", LootTier.Find(Global.LootTiers, Layer.Sky).Name);
            Assert.Equal("Workshop", LootTier.Find(Global.LootTiers, Layer.Surface).Name);
            var best = new[] { Layer.Caverns, Layer.Underground, Layer.Underworld }.Select(layer =>
                LootTier.Find(Global.LootTiers, layer).OneOf.Max(item => Global.ReferenceItems[item.ItemId].WeaponDamage)).ToList();
            Assert.Equal(best.Order(), best);
            Assert.Equal(3, best.Distinct().Count());
        }

        [Fact]
        public void Roll_HasExactlyOneOfTheBest_AndTheOthersByChance()
        {
            TestHelper.Initialize();
            var tier = Assert.Single(DataLoader.ParseLootTiers("""
                [{ "Name": "A", "Layer": "Caverns", "OneOf": [{ "Item": "Iron Sword" }, { "Item": "Iron Pickaxe" }],
                   "Items": [{ "Item": "Torch", "Min": 2, "Max": 4 }, { "Item": "Gel", "Chance": 0.25 }] }]
                """, Global.ReferenceItems));

            var random = new Random(1);
            var rolls = Enumerable.Range(0, 1000).Select(_ => tier.Roll(random)).ToList();
            Assert.All(rolls, loot => Assert.Single(loot, slot => slot.ItemId is (int)Items.IronSword or (int)Items.IronPickaxe));
            Assert.InRange(rolls.Count(loot => loot[0].ItemId == (int)Items.IronSword), 400, 600);
            Assert.All(rolls, loot => Assert.InRange(Assert.Single(loot, slot => slot.ItemId == (int)Items.Torch).Quantity, 2, 4));
            Assert.InRange(rolls.Count(loot => loot.Exists(slot => slot.ItemId == (int)Items.Gel)), 200, 300);
        }

        [Theory]
        [InlineData("""[]""", "no loot tiers")]
        [InlineData("""[{ "Name": "A", "Layer": "Caverns" }]""", "no items")]
        [InlineData("""[{ "Name": "A", "Layer": "Caverns", "Items": [{ "Item": "Nothing" }] }]""", "no item with this name")]
        [InlineData("""[{ "Name": "A", "Layer": "Caverns", "Items": [{ "Item": "Torch", "Chance": 0 }] }]""", "Chance")]
        [InlineData("""[{ "Name": "A", "Layer": "Caverns", "OneOf": [{ "Item": "Torch", "Chance": 0.5 }] }]""", "OneOf")]
        [InlineData("""[{ "Name": "A", "Layer": "Caverns", "Items": [{ "Item": "Iron Sword", "Max": 2 }] }]""", "stack")]
        [InlineData("""[{ "Name": "A", "Layer": "Underworld", "Items": [{ "Item": "Torch" }] }, { "Name": "B", "Layer": "Caverns", "Items": [{ "Item": "Torch" }] }]""", "below")]
        public void InvalidTiers_AreReported(string json, string problem)
        {
            TestHelper.Initialize();
            Assert.Contains(problem, Assert.Throws<InvalidDataException>(() => DataLoader.ParseLootTiers(json, Global.ReferenceItems)).Message);
        }

        [Fact]
        public void Typos_AreReported()
        {
            TestHelper.Initialize();
            Assert.ThrowsAny<JsonException>(() => DataLoader.ParseLootTiers("""[{ "Name": "A", "Layer": "Caverns", "Item": [] }]""", Global.ReferenceItems));
        }

        /// <summary>Uses the save files, so it must not run at the same time as other tests that do.</summary>
        [Fact]
        public void NewWorld_HasChestsInTheCaves_WithWallsBehind()
        {
            TestHelper.Initialize();
            string world = SaveDataManager.CurrentWorld;
            SaveDataManager.CurrentWorld = "Underground test";
            try
            {
                var map = new Map.Map();
                map.SetSize(WorldSize.Small.Width, WorldSize.Small.Height);
                map.mapManager.GenerateMap();
                map.Chunks = Enumerable.Range(1, map.TotalChunks).Select(id => SaveDataManager.LoadChunk(id, map.ChunksPerRow)).ToArray();

                var chests = map.Chunks.SelectMany(c => c.Tiles).Where(t => t.PlacedItem?.Name == "Chest")
                    // The dungeons have their own, as many as their rooms ask for
                    .Where(t => map.GetBackgroundTileAt(t.X, t.Y).TileId != (int)TileType.DungeonBrick).ToList();
                foreach (var chest in chests)
                {
                    _output.WriteLine($"{map.GetLayer(chest.Y)} ({chest.X}, {chest.Y}): {string.Join(", ", GetLoot(map, chest).Select(slot => $"{slot.Quantity} {slot.Item.Name}"))}");
                    for (int y = chest.Y - 9; y < chest.Y + 5; y++)
                        _output.WriteLine(string.Concat(Enumerable.Range(chest.X - 20, 41).Select(x => Draw(map, x, y))));
                }
                foreach (var layer in new[] { Layer.Caverns, Layer.Underground, Layer.Underworld })
                {
                    var found = chests.Where(chest => map.GetLayer(chest.Y) == layer).ToList();
                    // The caverns of the underworld have some of their own besides those of the layer
                    Assert.InRange(found.Count, 3, layer == Layer.Underworld ? 32 : 20);
                    Assert.Contains(found, chest => (TileType)map.GetBackgroundTileAt(chest.X, chest.Y).TileId
                        is TileType.WoodenBlock or TileType.StoneBrick or TileType.ClayBrick or TileType.SandstoneBrick or TileType.BasaltBrick);
                }
            }
            finally
            {
                File.Delete(Path.Combine(Global.SaveDataFolderName, "Underground test.tlm"));
                SaveDataManager.CurrentWorld = world;
            }
        }

        private static char Draw(Map.Map map, int x, int y)
        {
            var tile = map.GetTileAt(x, y);
            if (tile == null) return ' ';
            if (tile.PlacedItem != null) return tile.PlacedItem.Name[0];
            if (tile.MultiTileOffset != Point.Zero) return '+';
            if (tile.Water > 0) return tile.IsLava ? '~' : 'w';
            return (TileType)tile.TileId switch
            {
                TileType.Air => ' ',
                TileType.WoodenBlock or TileType.StoneBrick or TileType.ClayBrick or TileType.SandstoneBrick => '#',
                TileType.WoodenPlatform => '=',
                TileType.Cobweb => '%',
                TileType.Stalactite or TileType.Stalagmite => '\'',
                _ => tile.IsSolid ? ':' : ','
            };
        }
    }
}
