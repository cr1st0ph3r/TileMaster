using System.Collections.Generic;

namespace TileMaster.Model
{
    public class Recipe
    {
        public string Name { get; set; }
        public List<Ingredient> Ingredients { get; set; }
        public int OutputItemId { get; set; }
        public int OutputQuantity { get; set; }
        /// <summary>Name of the item it is made at (e.g., "Anvil"), or null if it is crafted by hand.</summary>
        public string RequiredStation { get; set; }
        /// <summary>
        /// The time (in seconds) each craft takes in a <see cref="Entity.ProcessingStation"/>. Not used by recipes that are crafted by hand.
        /// </summary>
        public double ProcessingTime { get; set; }

        public Recipe(string name, int outputItemId, int outputQuantity, string requiredStation = null, double processingTime = 0)
        {
            Name = name;
            OutputItemId = outputItemId;
            OutputQuantity = outputQuantity;
            RequiredStation = requiredStation;
            ProcessingTime = processingTime;
            Ingredients = new List<Ingredient>();
        }
    }

    public class Ingredient
    {
        public int ItemId { get; set; }
        public int Quantity { get; set; }

        public Ingredient(int itemId, int quantity)
        {
            ItemId = itemId;
            Quantity = quantity;
        }
    }
}
