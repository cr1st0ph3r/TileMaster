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
        /// <summary>What the stations that work over time can make: the <see cref="Recipes"/>, and smelting crafted items, see <see cref="SmeltingRules"/>.</summary>
        public IReadOnlyList<Recipe> StationRecipes { get; }
        private readonly Random _random;

        /// <summary>Loads the recipes. <see cref="Global.ReferenceItems"/> must be loaded first.</summary>
        /// <param name="random">Decides what is left to chance, or null for any.</param>
        public CraftingManager(Random random = null)
        {
            _random = random ?? Random.Shared;
            Recipes = DataLoader.LoadRecipes(Global.ReferenceItems);
            StationRecipes = Recipes.Concat(SmeltingRules.GetRecipes(Recipes, Global.ReferenceItems)).ToList();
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

        /// <summary>Raised when what was crafted does not fit in the inventory, with how many of it are left and their enchantment, or null.</summary>
        public event Action<Player, Item, int, Enchantment?> NoRoom;

        /// <summary>Raised when a secondary skill gave more than the recipe makes, with how many more.</summary>
        public event Action<SkillTree, Item, int> MadeMore;

        /// <summary>Raised when a secondary skill left some of the ingots, the quartz or the fish over, with how many.</summary>
        public event Action<SkillTree, int> Saved;

        /// <summary>Raised when gear or a ring came out with an enchantment.</summary>
        public event Action<Item, Enchantment> MadeMasterwork;

        /// <summary>What the secondary skills of the player gave, over all the times that a recipe is made at once.</summary>
        private sealed class Gains
        {
            public int Extra { get; set; }
            public int Saved { get; set; }
        }

        /// <returns>False if the player can't make it.</returns>
        public bool Craft(Player player, Recipe recipe)
        {
            var gains = new Gains();
            if (!Craft(player, recipe, out _, gains)) return false;

            Finish(player, recipe, 1, gains);
            return true;
        }

        /// <summary>What is told once, however often a recipe was made.</summary>
        private void Finish(Player player, Recipe recipe, int made, Gains gains)
        {
            if (PracticeRules.GetTree(recipe.RequiredStation) is not SkillTree tree) return;

            if (gains.Extra > 0) MadeMore?.Invoke(tree, Global.ReferenceItems[recipe.OutputItemId], gains.Extra);
            if (gains.Saved > 0) Saved?.Invoke(tree, gains.Saved);
            player.Practise(tree, recipe.Experience * made);
        }

        /// <summary>
        /// Makes a recipe as often as the ingredients allow. It stops once something doesn't fit in the inventory, so at
        /// most what one craft gives ends up on the ground.
        /// </summary>
        /// <returns>How many times it was made.</returns>
        public int CraftAll(Player player, Recipe recipe)
        {
            // Counted before, so a recipe that gives back one of its ingredients also comes to an end
            int possible = recipe.Ingredients.Min(ingredient => GetOwnedQuantity(player, ingredient) / ingredient.Quantity);
            var gains = new Gains();
            int made = 0;
            bool allFit = true;
            while (made < possible && allFit && Craft(player, recipe, out allFit, gains)) made++;
            Finish(player, recipe, made, gains);
            return made;
        }

        /// <param name="allFit">Whether there was room in the inventory for everything it gave.</param>
        /// <param name="gains">What it gave over the recipe is added to it.</param>
        private bool Craft(Player player, Recipe recipe, out bool allFit, Gains gains)
        {
            allFit = true;
            if (!CanCraft(player, recipe))
                return false;

            var tree = PracticeRules.GetTree(recipe.RequiredStation);
            var bonuses = player.ActiveBonuses;

            // Consume ingredients
            foreach (var ingredient in recipe.Ingredients)
            {
                int left = ingredient.Quantity;
                foreach (int itemId in ingredient.ItemIds)
                {
                    int used = Math.Min(left, GetTotalItemQuantity(player, itemId));
                    if (used > 0)
                    {
                        int saved = CountSaved(used, GetSavingChance(tree, bonuses, Global.ReferenceItems[itemId]));
                        gains.Saved += saved;
                        if (used > saved) player.ConsumeItem(itemId, used - saved);
                        allFit &= GiveBackBuckets(player, itemId, used);
                    }
                    left -= used;
                }
            }

            // Add output to player ActionBar (for now) or Inventory
            var itemRef = Global.ReferenceItems.FirstOrDefault(i => i.Id == recipe.OutputItemId);
            if (itemRef != null)
            {
                int quantity = recipe.OutputQuantity;
                if (Happens(GetDoubleChance(tree, bonuses, itemRef)))
                {
                    quantity *= 2;
                    gains.Extra += recipe.OutputQuantity;
                }
                Enchantment? enchantment = null;
                var fitting = EnchantmentRules.GetFitting(itemRef);
                if (fitting.Count > 0 && Happens(GetEnchantedChance(tree, bonuses)))
                {
                    enchantment = fitting[_random.Next(fitting.Count)];
                    MadeMasterwork?.Invoke(itemRef, enchantment.Value);
                }
                allFit &= Give(player, itemRef, quantity, enchantment);
                player.Records.Crafted.Add(itemRef.Id);
                if (itemRef.Age is Age age) player.ReachAge(age);
            }

            return true;
        }

        private static float GetSavingChance(SkillTree? tree, Bonuses bonuses, Item ingredient) => tree switch
        {
            SkillTree.Blacksmithing when ingredient.IsIngot => bonuses.IngotSaving,
            SkillTree.Jewelcrafting when ingredient.IsTile && WorldGeneration.Geode.IsQuartz(ingredient.TileId) => bonuses.QuartzSaving,
            SkillTree.Cooking when ingredient.IsFish => bonuses.FishSaving,
            _ => 0f
        };

        private static float GetDoubleChance(SkillTree? tree, Bonuses bonuses, Item output) => tree switch
        {
            SkillTree.Alchemy => bonuses.DoubleBrewChance,
            // Gemstones, but not the rings
            SkillTree.Jewelcrafting when output.EquipmentType == null => bonuses.DoubleCutChance,
            SkillTree.Cooking => bonuses.DoubleMealChance,
            _ => 0f
        };

        private static float GetEnchantedChance(SkillTree? tree, Bonuses bonuses) => tree switch
        {
            SkillTree.Blacksmithing => bonuses.MasterworkChance,
            SkillTree.Jewelcrafting => bonuses.EnchantedRingChance,
            _ => 0f
        };

        private bool Happens(float chance) => chance > 0f && _random.NextDouble() < chance;

        /// <summary>How many of some ingots, quartz or fish are left over.</summary>
        private int CountSaved(int used, float chance) => Enumerable.Range(0, used).Count(_ => Happens(chance));

        /// <summary>Only the liquid of a full bucket is used up.</summary>
        /// <returns>Whether there was room for the empty ones.</returns>
        private bool GiveBackBuckets(Player player, int usedId, int quantity)
        {
            if (Global.ReferenceItems.First(i => i.Id == usedId).BucketLiquid == LiquidType.None) return true;

            var empty = Global.ReferenceItems.First(i => i.ToolAction == ToolAction.Bucket && i.BucketLiquid == LiquidType.None);
            return Give(player, empty, quantity);
        }

        /// <returns>Whether there was room for all of them.</returns>
        private bool Give(Player player, Item item, int quantity, Enchantment? enchantment = null)
        {
            int noRoom = player.AddItem(item, quantity, enchantment);
            if (noRoom > 0) NoRoom?.Invoke(player, item, noRoom, enchantment);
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
