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

        /// <summary>Raised after the player changes a setting.</summary>
        public event Action Changed;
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

        private void UpdateFrameRateCapLabel()
        {
            _frameRateCapLabel.Text = "Framerate cap: " + (_settings.FrameRateCap == 0 ? "Off" : $"{_settings.FrameRateCap} FPS");
        }
    }
}
