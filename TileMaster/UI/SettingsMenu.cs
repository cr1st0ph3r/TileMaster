using Myra.Graphics2D;
using Myra.Graphics2D.Brushes;
using Myra.Graphics2D.UI;
using System;

namespace TileMaster.UI
{
    /// <summary>The settings, opened from the main menu and from the pause menu. Every change is applied right away.</summary>
    public class SettingsMenu : VerticalStackPanel
    {
        private readonly GameSettings _settings;
        private readonly Label _frameRateCapLabel = new Label();
        private readonly Label _difficultyLabel = new Label();

        /// <summary>The volumes move in steps of this many percent.</summary>
        private const int VolumeStep = 5;

        /// <summary>Raised after the player changes a setting other than the volumes and the difficulty.</summary>
        public event Action Changed;
        /// <summary>Raised for each step while the player drags a volume.</summary>
        public event Action VolumeChanged;
        public event Action DifficultyChanged;
        public event Action BackClicked;

        public SettingsMenu(GameSettings settings)
        {
            _settings = settings;

            Width = 340;
            Spacing = 15;
            Padding = new Thickness(20);
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            Background = new SolidBrush(CommonComponents.PanelColor);

            Widgets.Add(new Label { Text = "SETTINGS", HorizontalAlignment = HorizontalAlignment.Center });

            var difficulty = CommonComponents.CreateMenuButton(_difficultyLabel);
            difficulty.Click += (sender, args) =>
            {
                _settings.SelectNextDifficulty();
                UpdateDifficultyLabel();
                DifficultyChanged?.Invoke();
            };
            UpdateDifficultyLabel();
            Widgets.Add(difficulty);

            AddCheck("VSync", settings.VSync, isOn => _settings.VSync = isOn);
            AddCheck("Full screen", settings.FullScreen, isOn => _settings.FullScreen = isOn);

            var frameRateCap = CommonComponents.CreateMenuButton(_frameRateCapLabel);
            frameRateCap.Click += (sender, args) =>
            {
                _settings.SelectNextFrameRateCap();
                UpdateFrameRateCapLabel();
                Changed?.Invoke();
            };
            UpdateFrameRateCapLabel();
            Widgets.Add(frameRateCap);
            AddVolume("Master volume", settings.MasterVolume, volume => _settings.MasterVolume = volume);
            AddVolume("Ambience volume", settings.AmbienceVolume, volume => _settings.AmbienceVolume = volume);

            var back = CommonComponents.CreateMenuButton("BACK");
            back.Click += (sender, args) => BackClicked?.Invoke();
            Widgets.Add(back);
        }

        private void AddCheck(string text, bool isOn, Action<bool> set)
        {
            var check = new CheckButton { Content = new Label { Text = text }, CheckContentSpacing = 10, IsChecked = isOn };
            check.IsCheckedChanged += (sender, args) =>
            {
                set(check.IsChecked);
                Changed?.Invoke();
            };
            Widgets.Add(check);
        }

        private void AddVolume(string name, int current, Action<int> set)
        {
            var label = new Label();
            void UpdateLabel() => label.Text = $"{name}: " + (current == 0 ? "Off" : $"{current}%");
            UpdateLabel();

            var slider = new HorizontalSlider { Minimum = 0, Maximum = 100, Value = current, HorizontalAlignment = HorizontalAlignment.Stretch };
            slider.ValueChanged += (sender, args) =>
            {
                int volume = (int)Math.Round(slider.Value / VolumeStep) * VolumeStep;
                if (volume == current) return;

                current = volume;
                set(volume);
                UpdateLabel();
                VolumeChanged?.Invoke();
            };

            var volumePanel = new VerticalStackPanel { Spacing = 5 };
            volumePanel.Widgets.Add(label);
            volumePanel.Widgets.Add(slider);
            Widgets.Add(volumePanel);
        }

        private void UpdateDifficultyLabel()
        {
            _difficultyLabel.Text = $"Difficulty: {_settings.Difficulty}";
        }

        private void UpdateFrameRateCapLabel()
        {
            _frameRateCapLabel.Text = "Framerate cap: " + (_settings.FrameRateCap == 0 ? "Off" : $"{_settings.FrameRateCap} FPS");
        }
    }
}
