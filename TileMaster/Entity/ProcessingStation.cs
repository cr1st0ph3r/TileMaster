using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using TileMaster.Entity.Tiles;
using TileMaster.Model;

namespace TileMaster.Entity
{
    /// <summary>
    /// The contents and progress of a placed item that turns items into others over time, like a furnace.
    /// It keeps making whatever its inputs allow, one craft after the other, until they run out or the output is full.
    /// </summary>
    public class ProcessingStation
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        /// <summary>The recipes it can make are those with this <see cref="Recipe.RequiredStation"/>.</summary>
        public string Type { get; set; }
        public Dictionary<int, InventoryItem> Inputs { get; set; } = new Dictionary<int, InventoryItem>();
        public Dictionary<int, InventoryItem> Outputs { get; set; } = new Dictionary<int, InventoryItem>();
        /// <summary>Name of the recipe being made, or null.</summary>
        public string CurrentRecipe { get; set; }
        /// <summary>Seconds spent on the current craft.</summary>
        public double Elapsed { get; set; }
        /// <summary>Seconds the current craft takes.</summary>
        public double Duration { get; set; }

        [JsonIgnore]
        public bool IsWorking => CurrentRecipe != null;
        /// <summary>How much of the current craft is done, from 0 to 1.</summary>
        [JsonIgnore]
        public double Progress => IsWorking && Duration > 0 ? Math.Min(Elapsed / Duration, 1) : 0;

        //needed by deserialization
        public ProcessingStation()
        {
        }

        public ProcessingStation(string type, int inputSlots = 1, int outputSlots = 1)
        {
            Type = type;
            for (int i = 0; i < inputSlots; i++) Inputs[i] = null;
            for (int i = 0; i < outputSlots; i++) Outputs[i] = null;
        }

        /// <summary>Everything inside, inputs and outputs.</summary>
        public IEnumerable<InventoryItem> GetContents() => Inputs.Values.Concat(Outputs.Values).Where(slot => slot != null);

        public void Update(double seconds, IEnumerable<Recipe> recipes)
        {
            while (true)
            {
                var recipe = recipes.FirstOrDefault(CanMake);
                if (recipe == null)
                {
                    CurrentRecipe = null;
                    Elapsed = 0;
                    return;
                }
                if (recipe.Name != CurrentRecipe)
                {
                    CurrentRecipe = recipe.Name;
                    Elapsed = 0;
                }

                Duration = recipe.ProcessingTime;
                Elapsed += seconds;
                if (Elapsed < Duration) return;

                // What is left of the time goes to the next craft, so the speed doesn't depend on the framerate
                seconds = Elapsed - Duration;
                Elapsed = 0;
                Make(recipe);
            }
        }

        private bool CanMake(Recipe recipe)
        {
            return recipe.RequiredStation == Type && recipe.Ingredients.Count > 0
                && recipe.Ingredients.All(i => Inputs.Values.Where(slot => IsUsable(slot, i)).Sum(slot => slot.Quantity) >= i.Quantity)
                && FindOutputSlots(recipe) != null;
        }

        /// <summary>Enchanted gear is never used up, like when crafting.</summary>
        private static bool IsUsable(InventoryItem slot, Ingredient ingredient) =>
            slot != null && slot.Enchantment == null && ingredient.Accepts(slot.ItemId);

        /// <summary>The slot for each thing a recipe gives, or null if there isn't room for all of them.</summary>
        private Dictionary<int, RecipeOutput> FindOutputSlots(Recipe recipe)
        {
            var found = new Dictionary<int, RecipeOutput>();
            foreach (var output in recipe.Outputs)
            {
                int stackSize = Global.ReferenceItems[output.ItemId].StackSize;
                // A stack that was started goes before an empty slot
                int? index = Outputs.Where(o => o.Value != null && o.Value.ItemId == output.ItemId && o.Value.Quantity + output.Quantity <= stackSize)
                    .Concat(Outputs.Where(o => o.Value == null && !found.ContainsKey(o.Key)))
                    .Select(o => (int?)o.Key)
                    .FirstOrDefault();
                if (index == null) return null;
                found[index.Value] = output;
            }
            return found;
        }

        private void Make(Recipe recipe)
        {
            var outputs = FindOutputSlots(recipe);
            foreach (var ingredient in recipe.Ingredients)
            {
                int remaining = ingredient.Quantity;
                foreach (int index in Inputs.Keys.ToList())
                {
                    var slot = Inputs[index];
                    if (!IsUsable(slot, ingredient)) continue;

                    int used = Math.Min(remaining, slot.Quantity);
                    slot.Quantity -= used;
                    remaining -= used;
                    if (slot.Quantity <= 0) Inputs[index] = null;
                }
            }

            foreach (var (index, output) in outputs)
            {
                if (Outputs[index] == null) Outputs[index] = new InventoryItem(Global.ReferenceItems[output.ItemId], output.Quantity);
                else Outputs[index].Quantity += output.Quantity;
            }
        }
    }
}
