using System.Collections.Generic;
using System.Linq;

namespace TileMaster.Model
{
    public class Recipe
    {
        public string Name { get; set; }
        public List<Ingredient> Ingredients { get; set; }
        public int OutputItemId { get; set; }
        public int OutputQuantity { get; set; }
        /// <summary>What it gives besides the output, each a different item. Only in a <see cref="Entity.ProcessingStation"/>.</summary>
        public List<RecipeOutput> ExtraOutputs { get; } = new List<RecipeOutput>();
        /// <summary>Everything it gives.</summary>
        public IEnumerable<RecipeOutput> Outputs => ExtraOutputs.Prepend(new RecipeOutput(OutputItemId, OutputQuantity));
        /// <summary>Name of the item it is made at (e.g., "Anvil"), or null if it is crafted by hand.</summary>
        public string RequiredStation { get; set; }
        /// <summary>
        /// The time (in seconds) each craft takes in a <see cref="Entity.ProcessingStation"/>. Not used by recipes that are crafted by hand.
        /// </summary>
        public double ProcessingTime { get; set; }
        /// <summary>The level the player needs to make it, see <see cref="Entity.Player.Level"/>. 1 for everyone.</summary>
        public int RequiredLevel { get; set; } = 1;
        /// <summary>How much making it once teaches, in the secondary skill of its station, see <see cref="PracticeRules.GetTree"/>.</summary>
        public int Experience { get; set; }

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

    /// <summary>An item that a recipe gives, and how many of it.</summary>
    public readonly record struct RecipeOutput(int ItemId, int Quantity);

    public class Ingredient
    {
        /// <summary>
        /// The items that can be used, also mixed, in the order they are used up. More than one if the recipe asks for
        /// a <see cref="Entity.Item.MaterialGroup"/>.
        /// </summary>
        public IReadOnlyList<int> ItemIds { get; }
        /// <summary>The item that stands for all of them, like in the picture of the ingredient.</summary>
        public int ItemId => ItemIds[0];
        /// <summary>As written in the recipe: the name of the item or of the group.</summary>
        public string Name { get; }
        public int Quantity { get; }

        public Ingredient(string name, IEnumerable<int> itemIds, int quantity)
        {
            Name = name;
            ItemIds = itemIds.ToList();
            Quantity = quantity;
        }

        public bool Accepts(int itemId) => ItemIds.Contains(itemId);
    }
}
