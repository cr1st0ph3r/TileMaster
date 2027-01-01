using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;

namespace TileMaster.Model
{
    /// <summary>
    /// What crafted items give back when they are smelted: a part of the ingredients that the fire leaves, see
    /// <see cref="Item.SurvivesSmelting"/>. It follows from the recipes, so new gear can be smelted without a recipe for it.
    /// </summary>
    public static class SmeltingRules
    {
        /// <summary>How much of each ingredient comes back. Rounded down, so nothing gives back more than this.</summary>
        public const double ReturnedPart = 0.5;

        /// <summary>Seconds it takes to smelt an item.</summary>
        public const double Seconds = 3;

        /// <summary>The recipes that smelt every crafted item that gives something back.</summary>
        public static List<Recipe> GetRecipes(IReadOnlyList<Recipe> recipes, IReadOnlyList<Item> items) =>
            items.Select(item => For(item, recipes, items)).Where(recipe => recipe != null).ToList();

        /// <summary>The recipe that smelts an item, or null if that gives nothing back.</summary>
        public static Recipe For(Item item, IReadOnlyList<Recipe> recipes, IReadOnlyList<Item> items)
        {
            // Materials, like gemstones, are not taken apart, bombs and scrolls don't belong in a fire, and a companion would be lost for a few ingots
            if (item.SurvivesSmelting || item.IsThrown || item.Enchantment != null || item.Companion != null) return null;

            // What a station makes over time was only smelted, not put together
            var made = recipes.FirstOrDefault(r => r.OutputItemId == item.Id && r.ProcessingTime <= 0);
            if (made == null) return null;

            var returned = made.Ingredients
                .Where(i => items[i.ItemId].SurvivesSmelting)
                .Select(i => new RecipeOutput(i.ItemId, (int)(i.Quantity * ReturnedPart / made.OutputQuantity)))
                .Where(output => output.Quantity > 0)
                .ToList();
            if (returned.Count == 0) return null;

            var recipe = new Recipe($"Smelt {item.Name}", returned[0].ItemId, returned[0].Quantity, items[(int)Items.Furnace].Name, Seconds);
            recipe.ExtraOutputs.AddRange(returned.Skip(1));
            recipe.Ingredients.Add(new Ingredient(item.Name, new[] { item.Id }, 1));
            return recipe;
        }
    }
}
