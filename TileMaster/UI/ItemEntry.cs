using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Model;

namespace TileMaster.UI
{
    /// <summary>An item of the <see cref="ItemBrowserWindow"/>, with all there is to know about it.</summary>
    /// <param name="Sources">Where it comes from, or empty if it can't be had by playing.</param>
    public sealed record ItemEntry(Item Item, ItemDetails Details, IReadOnlyList<ItemSource> Sources)
    {
        private readonly string _text = string.Join("\n", Details.Stats.Concat(Sources.Select(source => source.ToString()))
            .Prepend(Details.Description).Prepend(Details.Kind).Prepend(Item.Name));

        /// <summary>Every item, in the order of their ids.</summary>
        public static List<ItemEntry> CreateAll(IReadOnlyList<Recipe> recipes, Difficulty difficulty)
        {
            var items = Global.ReferenceItems;
            var sources = ItemSources.Find(items, Global.ReferenceTiles, recipes, Global.ReferenceMobs, Global.LootTiers, Global.FishingCatches, difficulty);
            return items.Select(item => new ItemEntry(item, ItemDetails.For(item, items, recipes), sources[item.Id].ToList())).ToList();
        }

        /// <summary>Whether every word of a search is somewhere in what is told about it, so that the name of a mob finds what it drops. A number also finds the item with that id.</summary>
        public bool Matches(string search)
        {
            if (string.IsNullOrWhiteSpace(search)) return true;
            if (search.Trim() == Item.Id.ToString()) return true;
            return search.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word => _text.Contains(word, StringComparison.OrdinalIgnoreCase));
        }
    }
}
