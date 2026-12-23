using System.Collections.Generic;
using System.Linq;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Model;

namespace TileMaster.Manager
{
    public class CraftingManager
    {
        public List<Recipe> Recipes { get; private set; }

        /// <summary>Loads the recipes. <see cref="Global.ReferenceItems"/> must be loaded first.</summary>
        public CraftingManager()
        {
            Recipes = DataLoader.LoadRecipes(Global.ReferenceItems);
        }

        public List<Recipe> GetAvailableRecipes(Player player, string nearbyStation = null)
        {
            return Recipes.Where(r => 
                (string.IsNullOrEmpty(r.RequiredStation) || r.RequiredStation == nearbyStation) &&
                CanCraft(player, r)
            ).ToList();
        }

        public bool CanCraft(Player player, Recipe recipe)
        {
            foreach (var ingredient in recipe.Ingredients)
            {
                int totalOwned = GetTotalItemQuantity(player, ingredient.ItemId);
                if (totalOwned < ingredient.Quantity)
                    return false;
            }
            return true;
        }

        public bool Craft(Player player, Recipe recipe)
        {
            if (!CanCraft(player, recipe))
                return false;

            // Consume ingredients
            foreach (var ingredient in recipe.Ingredients)
            {
                player.ConsumeItem(ingredient.ItemId, ingredient.Quantity);
            }

            // Add output to player ActionBar (for now) or Inventory
            var itemRef = Global.ReferenceItems.FirstOrDefault(i => i.Id == recipe.OutputItemId);
            if (itemRef != null)
            {
                int left = player.AddItem(itemRef, recipe.OutputQuantity);
                // What doesn't fit falls at the player's feet. No Game instance exists when running headless (e.g. unit tests)
                if (left > 0) Game.GetInstance()?.PickupManager.Spawn(player.GetRectangle().Center.ToVector2(), itemRef, left, player);
            }

            return true;
        }

        /// <summary>How many of an item the player carries, in the action bar and the inventory.</summary>
        public int GetTotalItemQuantity(Player player, int itemId)
        {
            int total = 0;
            foreach (var item in player.ActionBar.Values)
            {
                if (item != null && item.Item != null && item.Item.Id == itemId)
                    total += item.Quantity;
            }
            foreach (var item in player.Inventory.Values)
            {
                if (item != null && item.Item != null && item.Item.Id == itemId)
                    total += item.Quantity;
            }
            return total;
        }
    }
}
