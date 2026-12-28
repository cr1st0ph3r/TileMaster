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

        public bool Craft(Player player, Recipe recipe)
        {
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
                        GiveBackBuckets(player, itemId, used);
                    }
                    left -= used;
                }
            }

            // Add output to player ActionBar (for now) or Inventory
            var itemRef = Global.ReferenceItems.FirstOrDefault(i => i.Id == recipe.OutputItemId);
            if (itemRef != null)
            {
                int noRoom = player.AddItem(itemRef, recipe.OutputQuantity);
                if (noRoom > 0) NoRoom?.Invoke(player, itemRef, noRoom);
                player.Records.Crafted.Add(itemRef.Id);
                if (itemRef.Age is Age age) player.ReachAge(age);
            }

            return true;
        }

        /// <summary>Only the liquid of a full bucket is used up.</summary>
        private void GiveBackBuckets(Player player, int usedId, int quantity)
        {
            if (Global.ReferenceItems.First(i => i.Id == usedId).BucketLiquid == LiquidType.None) return;

            var empty = Global.ReferenceItems.First(i => i.ToolAction == ToolAction.Bucket && i.BucketLiquid == LiquidType.None);
            int noRoom = player.AddItem(empty, quantity);
            if (noRoom > 0) NoRoom?.Invoke(player, empty, noRoom);
        }

        /// <summary>How many items the player carries that can be used as an ingredient.</summary>
        public int GetOwnedQuantity(Player player, Ingredient ingredient) => ingredient.ItemIds.Sum(id => GetTotalItemQuantity(player, id));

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
