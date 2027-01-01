using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using TileMaster.Entity;

namespace TileMaster.Model
{
    /// <summary>Items that give a bonus while all of them are worn at once, besides what each one does. Defined in ItemSets.json.</summary>
    public class ItemSet : Bonuses
    {
        /// <summary>Must be unique.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }

        /// <summary>Names in Items.json.</summary>
        [JsonProperty(Required = Required.Always)]
        public List<string> Items { get; set; }

        /// <summary>Whether the void takes hold of who wears all of it, see <see cref="Entity.VoidLook"/>.</summary>
        public bool VoidLook { get; set; }

        /// <summary>Whether who wears all of it can survive an explosive trap, which kills everyone else.</summary>
        public bool BlastProof { get; set; }

        /// <summary>Ids of <see cref="Items"/>, found by <see cref="Data.DataLoader.ParseItemSets"/>.</summary>
        [JsonIgnore]
        public List<int> ItemIds { get; set; } = new List<int>();

        public bool IsComplete(IEnumerable<Item> worn) => ItemIds.All(id => worn.Any(item => item.Id == id));
    }
}
