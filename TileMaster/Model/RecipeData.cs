using Newtonsoft.Json;
using System.Collections.Generic;

namespace TileMaster.Model
{
    /// <summary>
    /// A recipe as written in Recipes.json, which refers to items by name. <see cref="Data.DataLoader.LoadRecipes"/> turns it into a <see cref="Recipe"/>.
    /// </summary>
    public class RecipeData
    {
        /// <summary>Must be unique.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Name { get; set; }
        /// <summary>Name of the item it is made at, or null if it is crafted by hand.</summary>
        public string Station { get; set; }
        /// <summary>Names of items, or of an <see cref="Entity.Item.MaterialGroup"/>, and how many of each are used.</summary>
        [JsonProperty(Required = Required.Always)]
        public Dictionary<string, int> Ingredients { get; set; }
        /// <summary>Name of the item it makes.</summary>
        [JsonProperty(Required = Required.Always)]
        public string Output { get; set; }
        public int OutputQuantity { get; set; } = 1;
        /// <summary>Seconds each craft takes. Only for stations that work over time, like the furnace.</summary>
        public double Time { get; set; }
        /// <summary>The level the player needs to make it. Not for stations that work over time, which work without the player.</summary>
        public int Level { get; set; } = 1;
        /// <summary>How much making it teaches in the secondary skill of its station. Only for stations that have one, where it is 20 if left out.</summary>
        public int? Experience { get; set; }
    }
}
