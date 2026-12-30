using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Data;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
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

        /// <summary>
        /// What can be made at a station, or by hand if it is null. The station's own recipes are first, because they are
        /// what the player went there for, and then those made by hand. Each group is in the order of Recipes.json.
        /// </summary>
        public List<Recipe> GetRecipes(string station = null)
        {
            return Recipes.Where(r => string.IsNullOrEmpty(r.RequiredStation) || r.RequiredStation == station)
                .OrderBy(r => string.IsNullOrEmpty(r.RequiredStation))
                .ToList();
        }

        /// <summary>Those of <see cref="GetRecipes"/> that the player has the level and the ingredients for.</summary>
        public List<Recipe> GetAvailableRecipes(Player player, string nearbyStation = null)
        {
            return GetRecipes(nearbyStation).Where(r => CanCraft(player, r)).ToList();
        }

        /// <summary>Whether the player has the level and the ingredients for it.</summary>
        public bool CanCraft(Player player, Recipe recipe)
        {
            if (player.Level < recipe.RequiredLevel) return false;

            foreach (var ingredient in recipe.Ingredients)
            {
                if (GetOwnedQuantity(player, ingredient) < ingredient.Quantity)
                    return false;
            }
            return true;
        }

        /// <summary>Raised when what was crafted does not fit in the inventory, with how many of it are left.</summary>
        public event Action<Player, Item, int> NoRoom;

        public bool Craft(Player player, Recipe recipe) => Craft(player, recipe, out _);

        /// <summary>
        /// Makes a recipe as often as the ingredients allow. It stops once something doesn't fit in the inventory, so at
        /// most what one craft gives ends up on the ground.
        /// </summary>
        /// <returns>How many times it was made.</returns>
        public int CraftAll(Player player, Recipe recipe)
        {
            // Counted before, so a recipe that gives back one of its ingredients also comes to an end
            int possible = recipe.Ingredients.Min(ingredient => GetOwnedQuantity(player, ingredient) / ingredient.Quantity);
            int made = 0;
            bool allFit = true;
            while (made < possible && allFit && Craft(player, recipe, out allFit)) made++;
            return made;
        }

        /// <param name="allFit">Whether there was room in the inventory for everything it gave.</param>
        private bool Craft(Player player, Recipe recipe, out bool allFit)
        {
            allFit = true;
            if (!CanCraft(player, recipe))
                return false;

            // Consume ingredients
            foreach (var ingredient in recipe.Ingredients)
            {
                int left = ingredient.Quantity;
                foreach (int itemId in ingredient.ItemIds)
                {
                    int used = Math.Min(left, GetTotalItemQuantity(player, itemId));
                    if (used > 0)
                    {
                        player.ConsumeItem(itemId, used);
                        allFit &= GiveBackBuckets(player, itemId, used);
                    }
                    left -= used;
                }
            }

            // Add output to player ActionBar (for now) or Inventory
            var itemRef = Global.ReferenceItems.FirstOrDefault(i => i.Id == recipe.OutputItemId);
            if (itemRef != null)
            {
                allFit &= Give(player, itemRef, recipe.OutputQuantity);
                player.Records.Crafted.Add(itemRef.Id);
                if (itemRef.Age is Age age) player.ReachAge(age);
            }

            return true;
        }

        /// <summary>Only the liquid of a full bucket is used up.</summary>
        /// <returns>Whether there was room for the empty ones.</returns>
        private bool GiveBackBuckets(Player player, int usedId, int quantity)
        {
            if (Global.ReferenceItems.First(i => i.Id == usedId).BucketLiquid == LiquidType.None) return true;

            var empty = Global.ReferenceItems.First(i => i.ToolAction == ToolAction.Bucket && i.BucketLiquid == LiquidType.None);
            return Give(player, empty, quantity);
        }

        /// <returns>Whether there was room for all of them.</returns>
        private bool Give(Player player, Item item, int quantity)
        {
            int noRoom = player.AddItem(item, quantity);
            if (noRoom > 0) NoRoom?.Invoke(player, item, noRoom);
            return noRoom <= 0;
        }

        /// <summary>How many items the player carries that can be used as an ingredient.</summary>
        public int GetOwnedQuantity(Player player, Ingredient ingredient) => ingredient.ItemIds.Sum(id => GetTotalItemQuantity(player, id));

        /// <summary>How many of an item the player carries, in the action bar and the inventory. Without enchanted gear, which is no ingredient.</summary>
        public int GetTotalItemQuantity(Player player, int itemId)
        {
            int total = 0;
            foreach (var item in player.ActionBar.Values)
            {
                if (item != null && item.Item != null && item.Item.Id == itemId && item.Enchantment == null)
                    total += item.Quantity;
            }
            foreach (var item in player.Inventory.Values)
            {
                if (item != null && item.Item != null && item.Item.Id == itemId && item.Enchantment == null)
                    total += item.Quantity;
            }
            return total;
        }
    }
}
