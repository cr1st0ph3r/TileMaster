using Newtonsoft.Json;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Model;
using Xunit;

namespace TileMaster.Test
{
    public class ItemSetTests : IDisposable
    {
        private static readonly List<Item> Gear = new List<Item>
        {
            new Item { Id = 0, Name = "Cap", EquipmentType = EquipmentType.Head },
            new Item { Id = 1, Name = "Hat", EquipmentType = EquipmentType.Head },
            new Item { Id = 2, Name = "Ring", EquipmentType = EquipmentType.Accessory },
            new Item { Id = 3, Name = "Amulet", EquipmentType = EquipmentType.Accessory },
            new Item { Id = 4, Name = "Rock" }
        };

        private readonly List<ItemSet> _previousSets;

        public ItemSetTests()
        {
            TestHelper.Initialize();
            _previousSets = Global.ItemSets;
        }

        public void Dispose() => Global.ItemSets = _previousSets;

        [Fact]
        public void EveryCompleteSet_GivesItsBonus_WhicheverSlotTheAccessoriesAreIn()
        {
            Global.ItemSets = DataLoader.ParseItemSets("""
                [{ "Name": "A", "Items": ["Cap", "Ring"], "Defense": 2 },
                 { "Name": "B", "Items": ["Ring", "Amulet"], "Defense": 3 },
                 { "Name": "C", "Items": ["Hat", "Ring"], "Defense": 10 }]
                """, Gear);
            var player = new Player();
            player.Equipment[0] = new InventoryItem(Gear[0], 1);
            Assert.Equal(0, player.Defense);

            player.Equipment[7] = new InventoryItem(Gear[2], 1);
            Assert.Equal(2, player.Defense);

            player.Equipment[5] = new InventoryItem(Gear[3], 1);
            Assert.Equal(5, player.Defense);
        }

        [Theory]
        [InlineData("""[{ "Name": "A", "Items": ["Cap", "Rnig"] }]""", "Rnig")]
        [InlineData("""[{ "Name": "A", "Items": ["Cap", "Rock"] }]""", "can't be worn")]
        [InlineData("""[{ "Name": "A", "Items": ["Cap", "Hat"] }]""", "at once")]
        [InlineData("""[{ "Name": "A", "Items": ["Ring", "Ring"] }]""", "more than once")]
        [InlineData("""[{ "Name": "A", "Items": ["Ring"] }]""", "at least 2")]
        [InlineData("""[{ "Name": "A", "Items": ["Cap", "Ring"] }, { "Name": "A", "Items": ["Hat", "Ring"] }]""", "this name")]
        public void Parse_RejectsInvalidSets(string json, string problem)
        {
            var error = Assert.Throws<InvalidDataException>(() => DataLoader.ParseItemSets(json, Gear));
            Assert.Contains(problem, error.Message);
        }

        [Fact]
        public void Parse_RejectsUnknownProperties()
        {
            Assert.ThrowsAny<JsonException>(() => DataLoader.ParseItemSets("""[{ "Name": "A", "Items": ["Cap", "Ring"], "Defence": 1 }]""", Gear));
        }
    }
}
