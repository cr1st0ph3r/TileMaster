using Microsoft.Xna.Framework;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.UI
{
    public class CraftingWindow : Window
    {
        private VerticalStackPanel _recipeList;
        private CraftingManager _craftingManager;
        private Player _player;
        /// <summary>Name of the item whose recipes are shown, or null if crafting by hand.</summary>
        public string StationType { get; private set; }
        private bool _inventoryChanged;

        public CraftingWindow()
        {
            Title = "Crafting";
            Width = WindowLayout.CraftingWidth;
            Height = WindowLayout.CraftingHeight(Global.WindowHeight);
            this.Closed += (sender, args) =>
            {
                Console.WriteLine("Window has been closed!");
               this.Visible = false;
            };
        }

        public void Build(Player player, CraftingManager craftingManager, string stationType)
        {
            if (_player != null) _player.OnInventoryChanged -= OnInventoryChanged;
            _player = player;
            _player.OnInventoryChanged += OnInventoryChanged;
            _craftingManager = craftingManager;
            StationType = stationType;
            Title = stationType ?? "Crafting";

            var mainPanel = new VerticalStackPanel
            {
                Spacing = 10,
                Padding = new Myra.Graphics2D.Thickness(10)
            };

            _recipeList = new VerticalStackPanel
            {
                Spacing = 5
            };

            var scrollViewer = new ScrollViewer
            {
                Content = _recipeList,
                // Without the title bar, the borders and the padding
                Height = Height - 65
            };

            mainPanel.Widgets.Add(scrollViewer);
            Content = mainPanel;
            
            RefreshRecipes();
        }

        private void OnInventoryChanged(int index, bool isActionBar) => _inventoryChanged = true;

        /// <summary>Enables or disables recipes after the player got or lost items. Call every frame.</summary>
        public void Update()
        {
            if (Visible && _inventoryChanged) RefreshRecipes();
        }

        public void RefreshRecipes()
        {
            _inventoryChanged = false;
            _recipeList.Widgets.Clear();

            var recipes = _craftingManager.Recipes.Where(r => 
                string.IsNullOrEmpty(r.RequiredStation) || r.RequiredStation == StationType
            ).ToList();

            foreach (var recipe in recipes)
            {
                _recipeList.Widgets.Add(CreateRecipeWidget(recipe));
            }
        }

        private Widget CreateRecipeWidget(Recipe recipe)
        {
            var panel = new HorizontalStackPanel
            {
                Spacing = 10,
                Padding = new Myra.Graphics2D.Thickness(5),
                Background = new SolidBrush(Color.DimGray)
            };

            var icon = new Image
            {
                Renderable = ItemIcons.Get(Global.ReferenceItems[recipe.OutputItemId]),
                Width = 32,
                Height = 32,
                VerticalAlignment = VerticalAlignment.Center
            };

            var details = new VerticalStackPanel
            {
                Spacing = 2,
                Width = 210
            };
            details.Widgets.Add(new Label { Text = recipe.OutputQuantity > 1 ? $"{recipe.Name} ({recipe.OutputQuantity})" : recipe.Name });
            foreach (var ingredient in recipe.Ingredients)
            {
                details.Widgets.Add(CreateIngredientWidget(ingredient));
            }

            var craftButton = new Button
            {
                Content = new Label { Text = "Craft" },
                Enabled = _craftingManager.CanCraft(_player, recipe),
                Width = 80,
                VerticalAlignment = VerticalAlignment.Center
            };

            craftButton.Click += (s, a) =>
            {
                if (_craftingManager.Craft(_player, recipe))
                {
                    Game.LogMessage($"Crafted {recipe.Name}!", Color.Green, 1.7f);
                    RefreshRecipes(); // Refresh to update button states (Enabled/Disabled)
                }
            };

            panel.Widgets.Add(icon);
            panel.Widgets.Add(details);
            panel.Widgets.Add(craftButton);

            return panel;
        }

        /// <summary>An ingredient with how many the player has and how many it takes, e.g. "Wood 3/10".</summary>
        private Widget CreateIngredientWidget(Ingredient ingredient)
        {
            var item = Global.ReferenceItems[ingredient.ItemId];
            int owned = _craftingManager.GetTotalItemQuantity(_player, ingredient.ItemId);

            var panel = new HorizontalStackPanel { Spacing = 5 };
            panel.Widgets.Add(new Image
            {
                Renderable = ItemIcons.Get(item),
                Width = 16,
                Height = 16,
                VerticalAlignment = VerticalAlignment.Center
            });
            panel.Widgets.Add(new Label
            {
                Text = $"{item.Name} {owned}/{ingredient.Quantity}",
                TextColor = owned >= ingredient.Quantity ? Color.LightGreen : Color.LightCoral
            });
            return panel;
        }
    }
}
