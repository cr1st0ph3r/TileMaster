using System.Text.Json.Serialization;
using TileMaster.Entity.Enums;

namespace TileMaster.Entity.Tiles
{
    public class InventoryItem
    {
        public InventoryItem()
        {
                
        }
        public InventoryItem(Item item,int quantity)
        {
            Item = item;
            ItemId = item.Id;
            Quantity = quantity;
        }
        [JsonConstructorAttribute]
        public InventoryItem(int itemId, int quantity)
        {
            ItemId = itemId;
            Quantity = quantity;
        }
        [JsonIgnore]
        public Item Item { get; set; }
        public int ItemId { get; set; }
        public int Quantity { get; set; }
        /// <summary>What this piece of gear is enchanted with, or null. It has to go along wherever the item is moved. Left out of saves without one, like those made before there were any.</summary>
        [JsonConverter(typeof(JsonStringEnumConverter))]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public Enchantment? Enchantment { get; set; }
    }
}
