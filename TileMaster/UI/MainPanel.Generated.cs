using AssetManagementBase;
using Myra;
using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System.Linq;
using TileMaster.Entity;

namespace TileMaster.UI
{
    partial class MainPanel : Panel
    {
        private void BuildUI()
        {
            _gameUIContainer = new Panel();
            _gameUIContainer.Visible = false;

            _debugButton = new ToggleButton();
            _debugButton.Content = new Label { Text = "Debug" };
            _debugButton.Id = "_button1";

            _openInventoryButton = new ToggleButton();
            var _openInventoryButtonLabel = new Label();
            _openInventoryButtonLabel.Text = "Open Inventory";
            _openInventoryButton.Content = _openInventoryButtonLabel;
            _openInventoryButton.Id = "_openInventoryButton";

            // Its text is set while playing
            _skillsButton = new Button { Content = new Label(), Visible = false };

            _almanacButton = new Button { Content = new Label { Text = "Almanac" } };

            CommandBox = new TextBox();
            CommandBox.Visible = false;
            CommandBox.Top = 50;
            CommandBox.Width = 800;
            CommandBox.KeyDown += (s, e) =>
            {
                if (e.Data == Microsoft.Xna.Framework.Input.Keys.Enter)
                {
                    string input = CommandBox.Text;

                    if (!string.IsNullOrWhiteSpace(input))
                    {
                        ProccessCommand(input);
                    }
                }
            };

            //progres bar
            _loadMapProgressBar = new HorizontalProgressBar();
            Grid.SetColumn(_loadMapProgressBar, 2);
            _loadMapProgressBar.Visible = false;
            _loadMapProgressBar.Id = "_horizontalProgressBar";
            _loadMapProgressBar.VerticalAlignment = Myra.Graphics2D.UI.VerticalAlignment.Center;

            _progreessLabel = new Label();
            _progreessLabel.Text = "placehoder";
            _progreessLabel.TextColor = Microsoft.Xna.Framework.Color.White;
            _progreessLabel.VerticalAlignment = Myra.Graphics2D.UI.VerticalAlignment.Center;
            _progreessLabel.HorizontalAlignment = Myra.Graphics2D.UI.HorizontalAlignment.Center;
            _progreessLabel.Id = "_progreessLabel";
            _progreessLabel.Visible = false;
            _progreessLabel.ZIndex = 999;

            var horizontalStackPanel1 = new HorizontalStackPanel();
            horizontalStackPanel1.Spacing = 8;
            horizontalStackPanel1.Widgets.Add(_debugButton);
            horizontalStackPanel1.Widgets.Add(_openInventoryButton);
            horizontalStackPanel1.Widgets.Add(_almanacButton);
            horizontalStackPanel1.Widgets.Add(_skillsButton);

            HealthBar = new HealthBar();
            ManaBar = new ManaBar();
            EffectBar = new EffectBar();

            _gameUIContainer.Widgets.Add(horizontalStackPanel1);
            _gameUIContainer.Widgets.Add(HealthBar);
            _gameUIContainer.Widgets.Add(ManaBar);
            _gameUIContainer.Widgets.Add(EffectBar);
            _gameUIContainer.Widgets.Add(AchievementToast);
            _gameUIContainer.Widgets.Add(CommandBox);

            // Menu UI
            _menuContainer = new VerticalStackPanel();
            _menuContainer.Spacing = 15;
            _menuContainer.HorizontalAlignment = HorizontalAlignment.Center;
            _menuContainer.VerticalAlignment = VerticalAlignment.Center;
            _menuContainer.Width = 300;

            _startButton = CommonComponents.CreateMenuButton("START");
            _settingsButton = CommonComponents.CreateMenuButton("SETTINGS");
            _quitButtonMenu = CommonComponents.CreateMenuButton("QUIT");

            _menuContainer.Widgets.Add(_startButton);
            _menuContainer.Widgets.Add(_settingsButton);
            _menuContainer.Widgets.Add(_quitButtonMenu);

            Widgets.Add(_gameUIContainer);
            Widgets.Add(_menuContainer);

            // What went wrong with the last world, over the menu
            _menuMessage = new Label
            {
                Top = 40,
                Visible = false,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextColor = Microsoft.Xna.Framework.Color.White,
                Background = new SolidBrush(CommonComponents.PanelColor),
                Padding = new Thickness(10)
            };
            Widgets.Add(_menuMessage);

            _worldMenu = new WorldMenu { Visible = false };
            Widgets.Add(_worldMenu);

            // Shown while a world is created, without the rest of the menu
            Widgets.Add(_loadMapProgressBar);
            Widgets.Add(_progreessLabel);

            // Pause menu, over the darkened world
            _pauseMenu = new VerticalStackPanel
            {
                Spacing = 15,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Width = 300
            };
            _resumeButton = CommonComponents.CreateMenuButton("RESUME");
            _achievementsButton = CommonComponents.CreateMenuButton("ACHIEVEMENTS");
            _pauseSettingsButton = CommonComponents.CreateMenuButton("SETTINGS");
            _saveAndExitButton = CommonComponents.CreateMenuButton("SAVE AND EXIT TO MENU");
            _pauseMenu.Widgets.Add(new Label { Text = "PAUSED", HorizontalAlignment = HorizontalAlignment.Center });
            _pauseMenu.Widgets.Add(_resumeButton);
            _pauseMenu.Widgets.Add(_achievementsButton);
            _pauseMenu.Widgets.Add(_pauseSettingsButton);
            _pauseMenu.Widgets.Add(_saveAndExitButton);

            _pauseOverlay = new Panel { Visible = false, Background = new SolidBrush(Microsoft.Xna.Framework.Color.Black * 0.5f) };
            _pauseOverlay.Widgets.Add(_pauseMenu);
            Widgets.Add(_pauseOverlay);

            _settingsMenu = new SettingsMenu(_game.Settings) { Visible = false };
            Widgets.Add(_settingsMenu);

            _achievementsMenu = new AchievementsMenu { Visible = false };
            Widgets.Add(_achievementsMenu);
        }

        public ToggleButton _debugButton;  
        public static ToggleButton _openInventoryButton;
        private Button _skillsButton;
        private Button _almanacButton;
        public Button _startButton;
        public Button _settingsButton;
        public Button _quitButtonMenu;
        public Panel _gameUIContainer;
        public VerticalStackPanel _menuContainer;
        private Panel _pauseOverlay;
        private VerticalStackPanel _pauseMenu;
        private Button _resumeButton;
        private Button _achievementsButton;
        private Button _pauseSettingsButton;
        private Button _saveAndExitButton;
        private SettingsMenu _settingsMenu;
        private AchievementsMenu _achievementsMenu;
        private WorldMenu _worldMenu;
        private Label _menuMessage;
        public Label _progreessLabel;
        public HorizontalProgressBar _loadMapProgressBar;
        public TextBox CommandBox;
        public HealthBar HealthBar;
        public ManaBar ManaBar;
        public EffectBar EffectBar;
        public readonly AchievementToast AchievementToast = new AchievementToast();

    }
}
