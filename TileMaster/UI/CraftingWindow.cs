using Microsoft.Xna.Framework;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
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
        private readonly Game _game;
        /// <summary>Name of the item whose recipes are shown, or null if crafting by hand.</summary>
        public string StationType { get; private set; }
        private bool _inventoryChanged;
        /// <summary>The level of the player when the recipes were last shown.</summary>
        private int _shownLevel;
        private Image _hoveredIcon;
        private Item _hoveredItem;

        /// <summary>What the recipe whose icon is under the cursor makes, or null. An icon that was closed or rebuilt doesn't count.</summary>
        public Item HoveredItem => _hoveredIcon is { Desktop: not null, IsMouseInside: true } ? _hoveredItem : null;

        public CraftingWindow(Game game)
        {
            _game = game;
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

        /// <summary>Enables or disables recipes after the player got or lost items, or changed level. Call every frame.</summary>
        public void Update()
        {
            if (Visible && (_inventoryChanged || _player.Level != _shownLevel)) RefreshRecipes();
        }

        public void RefreshRecipes()
        {
            _inventoryChanged = false;
            _shownLevel = _player.Level;
            _recipeList.Widgets.Clear();

            foreach (var recipe in _craftingManager.GetRecipes(StationType))
            {
                _recipeList.Widgets.Add(CreateRecipeWidget(recipe));
            }
        }

        private Widget CreateRecipeWidget(Recipe recipe)
        {
            var output = Global.ReferenceItems[recipe.OutputItemId];
            var panel = new HorizontalStackPanel
            {
                Spacing = 10,
                Padding = new Myra.Graphics2D.Thickness(5),
                Background = new SolidBrush(Color.DimGray)
            };

            var icon = new Image
            {
                Renderable = ItemIcons.Get(output),
                Width = 32,
                Height = 32,
                VerticalAlignment = VerticalAlignment.Center
            };
            icon.MouseEntered += (s, a) =>
            {
                _hoveredIcon = icon;
                _hoveredItem = output;
            };

            var details = new VerticalStackPanel
            {
                Spacing = 2,
                Width = 210
            };
            details.Widgets.Add(new Label
            {
                Text = recipe.OutputQuantity > 1 ? $"{recipe.Name} ({recipe.OutputQuantity})" : recipe.Name,
                TextColor = CommonComponents.GetNameColor(output.Quality)
            });
            if (recipe.RequiredLevel > 1)
            {
                details.Widgets.Add(new Label
                {
                    Text = $"Needs level {recipe.RequiredLevel}",
                    TextColor = GetRequirementColor(_player.Level >= recipe.RequiredLevel)
                });
            }
            foreach (var ingredient in recipe.Ingredients)
            {
                details.Widgets.Add(CreateIngredientWidget(ingredient));
            }

            var buttons = new VerticalStackPanel
            {
                Spacing = 4,
                VerticalAlignment = VerticalAlignment.Center
            };
            buttons.Widgets.Add(CreateCraftButton("Craft", recipe, () => _craftingManager.Craft(_player, recipe) ? 1 : 0));
            buttons.Widgets.Add(CreateCraftButton("Craft all", recipe, () => _craftingManager.CraftAll(_player, recipe)));

            panel.Widgets.Add(icon);
            panel.Widgets.Add(details);
            panel.Widgets.Add(buttons);

            return panel;
        }

        /// <param name="craft">Makes the recipe, and returns how many times it did.</param>
        private Button CreateCraftButton(string text, Recipe recipe, Func<int> craft)
        {
            var button = new Button
            {
                Content = new Label { Text = text, HorizontalAlignment = HorizontalAlignment.Center },
                Enabled = _craftingManager.CanCraft(_player, recipe),
                Width = 80
            };
            button.Click += (s, a) =>
            {
                int times = craft();
                if (times == 0) return;

                int quantity = times * recipe.OutputQuantity;
                _game.LogMessage(times > 1 ? $"Crafted {quantity} {recipe.Name}!" : $"Crafted {recipe.Name}!", Color.Green, 1.7f);
                RefreshRecipes(); // Refresh to update button states (Enabled/Disabled)
            };
            return button;
        }

        private static Color GetRequirementColor(bool isMet) => isMet ? Color.LightGreen : Color.LightCoral;

        /// <summary>An ingredient with how many the player has and how many it takes, e.g. "Any Wood 3/10".</summary>
        private Widget CreateIngredientWidget(Ingredient ingredient)
        {
            var item = Global.ReferenceItems[ingredient.ItemId];
            int owned = _craftingManager.GetOwnedQuantity(_player, ingredient);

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
                Text = $"{ingredient.Name} {owned}/{ingredient.Quantity}",
                TextColor = GetRequirementColor(owned >= ingredient.Quantity)
            });
            return panel;
        }
    }
}
