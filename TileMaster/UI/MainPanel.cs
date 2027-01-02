using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;
using System.Collections.Generic;
using System.Linq;
using TileMaster.Entity;
using TileMaster.Entity.Enums;
using TileMaster.Entity.Tiles;
using TileMaster.Helper;
using TileMaster.Manager;
using TileMaster.Model;

namespace TileMaster.UI
{
    public partial class MainPanel
    {
        private readonly Game _game;
        private readonly DebugWindow _debugWindow;
        PlayerInventoryWindow inventoryWindow;
        private readonly EquipmentWindow _equipmentWindow = new EquipmentWindow();
        private readonly StatsPanel _statsPanel = new StatsPanel();
        private CraftingWindow _craftingWindow;
        private ContainerInventoryWindow _containerInventoryWindow;
        private readonly StationWindow _stationWindow = new StationWindow();
        private readonly EnchantingWindow _enchantingWindow = new EnchantingWindow();
        private readonly BookWindow _bookWindow = new BookWindow();
        private readonly SkillWindow _skillWindow = new SkillWindow();
        private readonly AlmanacWindow _almanacWindow;
        private readonly ItemBrowserWindow _itemBrowser = new ItemBrowserWindow();
        /// <summary>Where the placed item is that each window was opened from.</summary>
        private readonly Dictionary<Window, Point> _itemPositions = new Dictionary<Window, Point>();
        private readonly ItemInfoPanel _itemInfoPanel = new ItemInfoPanel();
        private readonly WorldMapPanel _worldMapPanel = new WorldMapPanel();
        private Player _player;
        /// <summary>Raised by a right click on an item, with the slots it is in and which one it is.</summary>
        public event Action<Dictionary<int, InventoryItem>, int> SlotUsed;
        /// <summary>Raised when the window of an enchanting table closes, for whatever reason. What is in it has to go back to the player.</summary>
        public event Action EnchantingClosed;
        /// <summary>Raised when the window of a chest closes, for whatever reason, with the place of the chest.</summary>
        public event Action<Point> ContainerClosed;
        public Panel ActionBarPanel;
        private const int ActionBarSlots = 10;
        public int SelectedItem = 0;
        private readonly BackgroundModeToggle _backgroundModeToggle = new BackgroundModeToggle();
        /// <summary>Whether blocks are placed in the background, and the hammer removes them from there.</summary>
        public bool IsBackgroundMode => _backgroundModeToggle.IsOn;
        private readonly WirePicker _wirePicker = new WirePicker();
        /// <summary>The color of the wire that the pliers lay and cut.</summary>
        public WireColor WireColor => _wirePicker.SelectedColor;
        public MainPanel(Game game)
        {
            _game = game;
            _debugWindow = new DebugWindow(game);
            _debugWindow.ItemsClicked += ToggleItemBrowser;
            _almanacWindow = new AlmanacWindow(game.Content);
            BuildUI();

            _debugButton.PressedChanged += _button1_PressedChanged;
            _openInventoryButton.PressedChanged += _openInventoryButton_PressedChanged;

            _skillsButton.Click += (s, e) => ToggleSkills();
            _almanacButton.Click += (s, e) => ToggleAlmanac();

            _startButton.Click += (s, e) => OpenWorldMenu();
            _quitButtonMenu.Click += (s, e) => QuitGame();
            _settingsButton.Click += (s, e) => OpenSettings();

            _resumeButton.Click += (s, e) => _game.Resume();
            _achievementsButton.Click += (s, e) => OpenAchievements();
            _pauseSettingsButton.Click += (s, e) => OpenSettings();
            _saveAndExitButton.Click += (s, e) => _game.ExitToMenu();

            _worldMenu.LoadClicked += world => StartGame(() => _game.LoadWorld(world.FileName));
            _worldMenu.CreateClicked += size => StartGame(() => _game.CreateWorld(size));
            _worldMenu.Closed += () => CloseWorldMenu();

            _settingsMenu.Changed += () => _game.OnSettingsChanged();
            _settingsMenu.VolumeChanged += () => _game.OnVolumeChanged();
            _settingsMenu.DifficultyChanged += () => _game.OnDifficultyChanged();
            _settingsMenu.BackClicked += () => CloseSettings();
            _achievementsMenu.BackClicked += () => CloseAchievements();

            _debugWindow.Closed += (s, a) =>
            {
                _debugButton.IsPressed = false;
            };

            _enchantingWindow.Closed += (s, a) => EnchantingClosed?.Invoke();

            inventoryWindow = new PlayerInventoryWindow();
            _craftingWindow = new CraftingWindow(game);
            _containerInventoryWindow = new ContainerInventoryWindow();
            _containerInventoryWindow.Visible = false;
            _containerInventoryWindow.Closed += (s, a) => ContainerClosed?.Invoke(_itemPositions[_containerInventoryWindow]);
            inventoryWindow.QuickMove = _containerInventoryWindow.TryQuickStore;
            _craftingWindow.Visible = false;
            ActionBarPanel = new Panel { Width = 510, Height = 60 };
            UpdateLayout();
        }

        /// <summary>Puts everything that has a fixed place where it belongs. Call after the size of the screen changes.</summary>
        public void UpdateLayout()
        {
            ActionBarPanel.Left = Global.WindowWidth / 2 - ActionBarPanel.Width.Value / 2;
            ActionBarPanel.Top = Global.WindowHeight - ActionBarPanel.Height.Value;
            _backgroundModeToggle.Left = ActionBarPanel.Left + ActionBarPanel.Width.Value + 4;
            _backgroundModeToggle.Top = ActionBarPanel.Top;
            _wirePicker.SetPosition(ActionBarPanel.Left - _wirePicker.Width.Value - 4, ActionBarPanel.Top);
            HealthBar.UpdateLayout();
            ManaBar.UpdateLayout();
            EffectBar.UpdateLayout();
            // The other windows get their place when they open, and none is open while the settings are
            _craftingWindow.Height = WindowLayout.CraftingHeight(Global.WindowHeight);
        }

        public void BuildActionBar(Player player)
        {
            _player = player;
            ActionBarPanel.Background = new SolidBrush(CommonComponents.PanelColor);
            // Of the last world
            ActionBarPanel.Widgets.Clear();
            SelectedItem = 0;

            int buttonWidth = 40;
            for (int i = 0; i < ActionBarSlots; i++)
            {
                var butt = new ItemButton();
                butt.Id = "ActionBarButton" + i;

                var panel = new Panel();
                var image = new Image();
                image.Id = "Image";
                panel.Widgets.Add(image);

                if (player.ActionBar.ContainsKey(i) && player.ActionBar[i] is not null)
                {
                    var label = new Label();
                    label.Text = player.ActionBar[i].Quantity.ToString();
                    label.TextAlign = FontStashSharp.RichText.TextHorizontalAlignment.Center;
                    label.VerticalAlignment = VerticalAlignment.Center;
                    label.HorizontalAlignment = HorizontalAlignment.Center;
                    label.Id = "Label";
                    panel.Widgets.Add(label);
                    image.Renderable = ItemIcons.Get(player.ActionBar[i].Item);
                }
                else
                {
                    var label = new Label();
                    label.Id = "Label";
                    label.Visible = false;
                    panel.Widgets.Add(label);
                    image.Visible = false;
                }

                butt.Content = panel;
                butt.Index = i;
                butt.SourceInventory = player.ActionBar;
                butt.Click += _actionBarButtonClick;
                butt.Width = buttonWidth;
                butt.Padding = new Thickness(5, 5);
                butt.PressedChanged += _actionBarButtonPress;
                butt.Background = new SolidBrush(CommonComponents.ActionBarButtonColor);
                butt.Height = 40;
                butt.Top = 10;
                butt.Left = 10 + (i * buttonWidth) + ((i * buttonWidth) / 4);

                ActionBarPanel.Widgets.Add(butt);
            }

            player.OnInventoryChanged += (index, isActionBar) =>
            {
                if (isActionBar)
                {
                    var button = ActionBarPanel.Widgets.FirstOrDefault(x => x.Id == "ActionBarButton" + index) as ItemButton;
                    button?.RefreshSlot();
                }
            };

            if (!Widgets.Contains(ActionBarPanel)) Widgets.Add(ActionBarPanel);

            if (!Widgets.Contains(_backgroundModeToggle)) Widgets.Add(_backgroundModeToggle);
            if (!Widgets.Contains(_wirePicker))
            {
                Widgets.Add(_wirePicker);
                Widgets.Add(_wirePicker.Palette);
            }

            //set the first action bar button as selected
            ActionBarPanel.Widgets.First(x => x.Id == "ActionBarButton0").Background = new SolidBrush(CommonComponents.ButtonPressedColor);
        }
        public void BuildPlayerInventory(Player player)
        {
            inventoryWindow.BuildInventory(player);
            _equipmentWindow.Build(player);
        }
        /// <returns>False if one is already open, which stays.</returns>
        public bool BuildAndDisplayContainerInventory(Player player, ContainerManager containers, Entity.Container container, string title, Point itemPosition)
        {
            if (_containerInventoryWindow.Visible) return false;

            _itemPositions[_containerInventoryWindow] = itemPosition;
            _containerInventoryWindow.BuildInventory(containers, container, title, player);
            _containerInventoryWindow.Show(Desktop, WindowLayout.Container(Global.WindowWidth));
            return true;
        }
        public void BuildAndDisplayCraftingWindow(Player player, CraftingManager cm, string name, Point itemPosition)
        {
            // Also when it is already open: it now belongs to this item, which can be another kind of station
            _itemPositions[_craftingWindow] = itemPosition;
            bool wasVisible = _craftingWindow.Visible;
            if (wasVisible && _craftingWindow.StationType == name) return;

            _craftingWindow.Build(player, cm, name);
            if (wasVisible) return;

            ShowCrafting();
        }

        /// <summary>Opens the crafting window with only the recipes that need no station, or closes it if it is open.</summary>
        public void ToggleHandCrafting(Player player, CraftingManager cm)
        {
            if (_craftingWindow.Visible)
            {
                _craftingWindow.Close();
                return;
            }

            // It belongs to no placed item, so it stays open wherever the player goes
            _itemPositions.Remove(_craftingWindow);
            _craftingWindow.Build(player, cm, null);
            ShowCrafting();
        }

        private void ShowCrafting()
        {
            if (_bookWindow.Visible) _bookWindow.Close();
            _craftingWindow.Show(Desktop, WindowLayout.Crafting(Global.WindowWidth));
        }

        /// <summary>Opens a book, in the place of the crafting window. Nothing changes if it is already open, to stay on its page.</summary>
        public void ShowBook(Item book)
        {
            if (_bookWindow.IsShowing(book)) return;

            if (_bookWindow.Visible) _bookWindow.Close();
            if (_craftingWindow.Visible) _craftingWindow.Close();
            _bookWindow.Build(book, WindowLayout.CraftingHeight(Global.WindowHeight));
            _bookWindow.Show(Desktop, WindowLayout.Crafting(Global.WindowWidth));
        }

        public void ShowStation(Player player, StationManager stations, ProcessingStation station, string title, Point itemPosition)
        {
            if (_stationWindow.IsShowing(station)) return;

            if (_stationWindow.Visible) _stationWindow.Close();
            if (_enchantingWindow.Visible) _enchantingWindow.Close();
            _itemPositions[_stationWindow] = itemPosition;
            _stationWindow.Build(player, stations, station, title);
            _stationWindow.Show(Desktop, WindowLayout.Station(Global.WindowWidth, Global.WindowHeight));
        }
        /// <summary>Opens the window that enchants gear, in the place of that of a station.</summary>
        public void ShowEnchanting(Player player, Point itemPosition)
        {
            _itemPositions[_enchantingWindow] = itemPosition;
            if (_enchantingWindow.Visible) return;

            if (_stationWindow.Visible) _stationWindow.Close();
            _enchantingWindow.Build(player);
            _enchantingWindow.Show(Desktop, WindowLayout.Station(Global.WindowWidth, Global.WindowHeight));
        }

        /// <summary>Updates the inventory and the windows of placed items, and closes those the player walked away from. Call every frame.</summary>
        public void UpdateItemWindows(MouseState mouse, MouseState previousMouse, Player player)
        {
            foreach (var (window, itemPosition) in _itemPositions)
            {
                if (window.Visible && !player.CanReach(itemPosition)) window.Close();
            }
            if (mouse.LeftButton == ButtonState.Pressed && previousMouse.LeftButton == ButtonState.Released) _itemBrowser.OnClick(mouse.Position);
            inventoryWindow.Update();
            _equipmentWindow.Update();
            _stationWindow.Update(mouse, previousMouse);
            if (_enchantingWindow.Visible) _enchantingWindow.Update();
            _containerInventoryWindow.Update();
            _craftingWindow.Update();
            UpdateStats(player);

            bool rightClick = mouse.RightButton == ButtonState.Pressed && previousMouse.RightButton == ButtonState.Released;
            if (rightClick && _game.IsActive && ItemButton.Hovered is { UsesOnRightClick: true, Item: not null } slot)
            {
                SlotUsed?.Invoke(slot.SourceInventory, slot.Index);
                slot.RefreshSlot();
            }
        }

        /// <summary>Shows the stats of the player below the inventory, unless an open container is there.</summary>
        private void UpdateStats(Player player)
        {
            // It belongs to the desktop, as the windows do
            if (!Desktop.Widgets.Contains(_statsPanel)) Desktop.Widgets.Add(_statsPanel);

            _statsPanel.Visible = _openInventoryButton.IsPressed && !_containerInventoryWindow.Visible;
            if (!_statsPanel.Visible) return;

            // Stays below the inventory when that is dragged
            var place = WindowLayout.Stats(Global.WindowWidth);
            place.Offset(new Point(inventoryWindow.Left, inventoryWindow.Top) - WindowLayout.Inventory(Global.WindowWidth));
            _statsPanel.Update(player, place);
        }

        /// <summary>Shows the details of the item in the slot or the recipe under the cursor, whichever window it is in. Call every frame.</summary>
        public void UpdateItemInfo(MouseState mouse, IReadOnlyList<Recipe> recipes)
        {
            // It belongs to the desktop, not to this panel, to be drawn over the windows
            if (!Desktop.Widgets.Contains(_itemInfoPanel)) Desktop.Widgets.Add(_itemInfoPanel);

            // An item in the hand is drawn at the cursor, where the panel would be
            var stack = _player.CursorItem == null ? ItemButton.Hovered?.Stack : null;
            var item = _player.CursorItem == null ? stack?.Item ?? _craftingWindow.HoveredItem : null;
            var viewport = MyraEnvironment.GraphicsDevice.Viewport;
            _itemInfoPanel.Update(item, recipes, mouse.Position, new Point(viewport.Width, viewport.Height), stack?.Enchantment);
        }

        public void UpdateState(GameState state)
        {
            // The settings and the list of worlds take the place of the menu they were opened from
            _menuContainer.Visible = state == GameState.Menu && !_settingsMenu.Visible && !_worldMenu.Visible;
            if (state != GameState.Menu) ShowMenuMessage(null);
            _pauseOverlay.Visible = state == GameState.Paused;
            _pauseMenu.Visible = !_settingsMenu.Visible && !_achievementsMenu.Visible;

            // Also hidden while paused, so that nothing in it can be clicked
            bool running = state == GameState.Running;
            _gameUIContainer.Visible = running;
            ActionBarPanel.Visible = running;
            _backgroundModeToggle.Visible = running;
            if (!running)
            {
                _wirePicker.Update(false, 0);
                _itemInfoPanel.Visible = false;
                _statsPanel.Visible = false;
                CloseWorldMap();
            }
        }

        private void OpenSettings()
        {
            _settingsMenu.Visible = true;
            UpdateState(_game.State);
        }

        /// <summary>Goes back from the settings to the menu they were opened from.</summary>
        /// <returns>False if they were not open.</returns>
        public bool CloseSettings()
        {
            if (!_settingsMenu.Visible) return false;

            _settingsMenu.Visible = false;
            UpdateState(_game.State);
            return true;
        }

        private void OpenAchievements()
        {
            _achievementsMenu.Open(_player);
            UpdateState(_game.State);
        }

        /// <summary>Goes back from the achievements to the pause menu.</summary>
        /// <returns>False if they were not open.</returns>
        private bool CloseAchievements()
        {
            if (!_achievementsMenu.Visible) return false;

            _achievementsMenu.Visible = false;
            UpdateState(_game.State);
            return true;
        }

        /// <summary>Goes one step back in the settings, the achievements or the menu of worlds.</summary>
        /// <returns>False if none was open.</returns>
        public bool GoBack()
        {
            if (CloseSettings() || CloseAchievements()) return true;
            if (!_worldMenu.Visible) return false;

            _worldMenu.GoBack();
            return true;
        }

        private void OpenWorldMenu()
        {
            ShowMenuMessage(null);
            _worldMenu.Open();
            UpdateState(_game.State);
        }

        private void CloseWorldMenu()
        {
            _worldMenu.Visible = false;
            UpdateState(_game.State);
        }

        /// <summary>Shows a message over the main menu, or hides the last one if it is null.</summary>
        public void ShowMenuMessage(string message)
        {
            _menuMessage.Text = message ?? string.Empty;
            _menuMessage.Visible = message != null;
        }

        public void ToggleBackgroundMode() => _backgroundModeToggle.Toggle();

        /// <summary>Shows the color of the wire while the player has pliers.</summary>
        public void UpdateWirePicker(Player player) => _wirePicker.Update(player.HasPliers, player.CountItem((int)Items.Wire));

        /// <summary>Opens or closes the map of the explored world.</summary>
        public void ToggleWorldMap()
        {
            if (CloseWorldMap()) return;

            _worldMapPanel.Visible = true;
            // Added each time it opens, to be over the windows that are already open
            Desktop.Widgets.Add(_worldMapPanel);
        }

        /// <returns>False if it was not open.</returns>
        private bool CloseWorldMap()
        {
            if (!_worldMapPanel.Visible) return false;

            _worldMapPanel.Visible = false;
            Desktop.Widgets.Remove(_worldMapPanel);
            return true;
        }

        /// <summary>Call every frame.</summary>
        public void UpdateWorldMap(Map.ExploredMap explored, Player player) => _worldMapPanel.Update(explored, new Point(player.GridX, player.GridY));

        /// <summary>Opens or closes the trees of skills. They stay closed until there is something in them, see <see cref="Player.CanOpenSkills"/>.</summary>
        public void ToggleSkills()
        {
            if (_skillWindow.Visible)
            {
                _skillWindow.Close();
                return;
            }
            if (_almanacWindow.Visible) _almanacWindow.Close();
            CloseItemBrowser();
            _skillWindow.Show(Desktop, WindowLayout.Skills(Global.WindowWidth, Global.WindowHeight));
        }

        /// <summary>Opens or closes the almanac of enemies, in the place of the skills.</summary>
        public void ToggleAlmanac()
        {
            if (_almanacWindow.Visible)
            {
                _almanacWindow.Close();
                return;
            }
            if (_skillWindow.Visible) _skillWindow.Close();
            CloseItemBrowser();
            _almanacWindow.Show(Desktop, WindowLayout.Almanac(Global.WindowWidth, Global.WindowHeight));
        }

        /// <summary>Opens or closes the list of every item, in the place of the almanac.</summary>
        public void ToggleItemBrowser()
        {
            if (CloseItemBrowser()) return;

            if (_skillWindow.Visible) _skillWindow.Close();
            if (_almanacWindow.Visible) _almanacWindow.Close();
            _itemBrowser.Prepare(_game.CraftingManager.Recipes, _game.Settings.Difficulty);
            _itemBrowser.Show(Desktop, WindowLayout.Almanac(Global.WindowWidth, Global.WindowHeight));
        }

        /// <returns>False if it was not open.</returns>
        private bool CloseItemBrowser()
        {
            if (!_itemBrowser.Visible) return false;

            _itemBrowser.EndSearch();
            // The open list of kinds belongs to the desktop, and would stay
            Desktop.HideContextMenu();
            _itemBrowser.Close();
            return true;
        }

        /// <summary>Whether the keyboard writes in the search box of the list of items.</summary>
        public bool IsSearchingItems => _itemBrowser.IsSearching;

        public void EndItemSearch() => _itemBrowser.EndSearch();

        /// <summary>Call every frame.</summary>
        public void UpdateAlmanac(Player player, Difficulty difficulty, GameTime gameTime) => _almanacWindow.Update(player, difficulty, gameTime);

        /// <summary>Updates the trees of skills and their button. Call every frame.</summary>
        public void UpdateSkills(Player player)
        {
            if (_skillWindow.Visible && !player.CanOpenSkills) _skillWindow.Close();
            _skillWindow.Update(player);

            _skillsButton.Visible = player.CanOpenSkills;
            var label = (Label)_skillsButton.Content;
            int points = SkillWindow.GetPointsToSpend(player);
            string text = points > 0 ? $"Skills ({points})" : "Skills";
            if (label.Text == text) return;
            label.Text = text;
            label.TextColor = points > 0 ? Color.Gold : Color.White;
        }

        /// <summary>Goes through the button, which opens and closes the window when its state changes.</summary>
        public void ToggleInventory() => _openInventoryButton.IsPressed = !_openInventoryButton.IsPressed;

        /// <summary>Closes every open window, and the command box without running what was typed in it.</summary>
        /// <returns>False if there was nothing to close.</returns>
        public bool CloseAll()
        {
            bool anyOpen = _openInventoryButton.IsPressed || _debugButton.IsPressed || _craftingWindow.Visible
                || _containerInventoryWindow.Visible || _stationWindow.Visible || _enchantingWindow.Visible || _bookWindow.Visible || _skillWindow.Visible || _almanacWindow.Visible || _itemBrowser.Visible || CommandBox.Visible || _worldMapPanel.Visible;

            // The windows of these two follow their buttons
            _openInventoryButton.IsPressed = false;
            _debugButton.IsPressed = false;

            if (_craftingWindow.Visible) _craftingWindow.Close();
            if (_containerInventoryWindow.Visible) _containerInventoryWindow.Close();
            if (_stationWindow.Visible) _stationWindow.Close();
            if (_enchantingWindow.Visible) _enchantingWindow.Close();
            if (_bookWindow.Visible) _bookWindow.Close();
            if (_skillWindow.Visible) _skillWindow.Close();
            if (_almanacWindow.Visible) _almanacWindow.Close();
            CloseItemBrowser();
            CloseWorldMap();
            if (_wirePicker.ClosePalette()) anyOpen = true;

            if (CommandBox.Visible)
            {
                CommandBox.Text = string.Empty;
                CommandBox.Visible = false;
                Desktop.FocusedKeyboardWidget = null;
            }
            return anyOpen;
        }

        public void AddItemToSlot()
        {

        }

        private void StartGame(Action start)
        {
            _worldMenu.Visible = false;
            start();
        }
        public void ShowWindows()
        {
            //_debugButton.IsPressed = true;
            //_button2.IsPressed = true;
            //_button3.IsPressed = true;
            // _actionBarWindow.Show(Desktop, new Point(300, Global.WindowHeight-100));
        }

        /// <summary>Moves the selection by one slot. Past either end it continues at the other.</summary>
        /// <param name="step">1 for the next slot, -1 for the previous one.</param>
        public void ChangeActionBarSelectedItem(int step) => SelectActionBarItem((SelectedItem + step + ActionBarSlots) % ActionBarSlots);

        /// <summary>Selects the slot with the given index, starting at 0.</summary>
        public void SelectActionBarItem(int index)
        {
            var button = ActionBarPanel.Widgets.FirstOrDefault(x => x.Id == "ActionBarButton" + index) as ItemButton;
            if (button != null)
            {
                HandleActionBarPress(button);
            }
        }

        public void HandleActionBarPress(ItemButton pressedButton)
        {
            pressedButton.Background = new SolidBrush(CommonComponents.ButtonPressedColor);

            SelectedItem = pressedButton.Index;

            foreach (var butt in ActionBarPanel.Widgets.Where(x => x.Id != pressedButton.Id))
            {
                butt.Background = new SolidBrush(CommonComponents.ActionBarButtonColor);
            }
        }

        public void InitializeLoadProgress(string action)
        {
            _loadMapProgressBar.Value = 0;
            _loadMapProgressBar.Visible = true;
            _progreessLabel.Text = action;
            _progreessLabel.Visible = true;
        }
        public void UpdateLoadProgress(int value)
        {
            _loadMapProgressBar.Value = value;
        }

        public void HideLoadProgress()
        {
            _loadMapProgressBar.Visible = false;
            _progreessLabel.Visible = false;
        }

        public void ToggleCommand()
        {
            if (!CommandBox.Visible)
            {
                CommandBox.Visible = true;
                CommandBox.Text = string.Empty;
            }

            CommandBox.SetKeyboardFocus();

        }
        private void ProccessCommand(string command)
        {
            CommandBox.Text = "";
            CommandBox.Visible = false;
            _game.ProccessCommand(command);
        }

        #region Debug
        public void UpdateFPS(int value)
        {
            _debugWindow.SPFramesPerSecond.Value = value;
        }
        public void UpdateTimings(Helper.FrameTimings timings) => _debugWindow.UpdateTimings(timings);
        public void UpdateEnemyCount(int count) => _debugWindow.UpdateEnemyCount(count);
        public void UpdatePlayerPos(int x, int y)
        {
            _debugWindow.SPPlayerPositionX.Value = x;
            _debugWindow.SPPlayerPositionY.Value = y;
        }

        public void UpdateDebugInfo(
            string cameraPos, string mapSize, string playerGrid, string cursorGrid,
            string isMoving, string velocity, string insideBlock, string layer, string biome,
            string steppingOn, string onChunk, string solidGround, string mouseChunk,
            string mousePos, string mouseBlock,
            TileMaster.Entity.Tiles.Tile block)
        {
            _debugWindow.UpdateDebugInfo(cameraPos, mapSize, playerGrid, cursorGrid, isMoving, velocity, insideBlock, layer, biome, steppingOn, onChunk, solidGround, mouseChunk, mousePos, mouseBlock, block);
        }
        #endregion

        #region Handlers
        private void _actionBarButtonPress(object sender, EventArgs e)
        {
            HandleActionBarPress(sender as ItemButton);
        }

        private void _actionBarButtonClick(object sender, EventArgs e)
        {
            var butt = sender as ItemButton;
            if (butt == null || _containerInventoryWindow.TryQuickStore(butt)) return;

            new ItemSlot(_player, butt.SourceInventory, butt.Index).MoveStack();
            butt.RefreshSlot();
        }

        private void _button1_PressedChanged(object sender, EventArgs e)
        {
            if (_debugButton.IsPressed)
            {
                _debugWindow.Show(Desktop, new Point(Global.WindowWidth - 500, 100));
            }
            else
            {
                _debugWindow.Close();
            }
        }

        /// <summary>
        /// Handles the opening and closing of the inventory, and of the equipment with it
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void _openInventoryButton_PressedChanged(object sender, EventArgs e)
        {
            if (_openInventoryButton.IsPressed)
            {
                inventoryWindow.Show(Desktop, WindowLayout.Inventory(Global.WindowWidth));
                _equipmentWindow.Show(Desktop, WindowLayout.Equipment(Global.WindowWidth));
            }
            else
            {
                inventoryWindow.Close();
                _equipmentWindow.Close();
            }
        }

        private void QuitGame()
        {
            //since the games takes a bit to unload everything and quit,
            //perform a minimize action to make it looks like the game quit faster
            SdlWindow.Minimize(_game.Window);

            //quit game dialog?

            _game.Exit();
        }
        #endregion
    }
}