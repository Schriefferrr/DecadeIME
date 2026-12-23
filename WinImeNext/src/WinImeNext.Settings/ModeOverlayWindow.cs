using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings
{
    public sealed class ModeOverlayWindow : Window
    {
        private readonly TextBlock _label;
        private readonly DispatcherTimer _poll;
        private long _lastTimestamp;
        private string _lastSignature = string.Empty;
        private bool _primed;

        public ModeOverlayWindow()
        {
            Width = 112;
            Height = 52;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            ShowInTaskbar = false;
            ShowActivated = false;
            Topmost = true;
            IsHitTestVisible = false;
            Focusable = false;
            Title = "十年输入法模式提示";

            _label = new TextBlock
            {
                Text = "中文",
                Foreground = new SolidColorBrush(Color.FromRgb(20, 20, 20)),
                FontFamily = new FontFamily("Ma Shan Zheng, Microsoft YaHei UI"),
                FontSize = 26,
                FontWeight = FontWeights.Normal,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Content = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(238, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(38, 0, 0, 0)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Child = _label
            };

            var workArea = SystemParameters.WorkArea;
            Left = workArea.Left + (workArea.Width - Width) / 2;
            Top = workArea.Bottom - Height - 112;
            Opacity = 0;

            _poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
            _poll.Tick += OnPoll;
            SourceInitialized += (_, _) => _poll.Start();
            Closed += (_, _) => _poll.Stop();
        }

        private void OnPoll(object? sender, EventArgs e)
        {
            try
            {
                var path = DecadeModeState.StatePath;
                if (!File.Exists(path))
                    return;
                var lines = File.ReadAllLines(path);
                if (lines.Length < 3)
                    return;
                var signature = string.Join("\n", lines);
                if (signature == _lastSignature)
                    return;
                _lastSignature = signature;
                if (!long.TryParse(lines[1], out var timestamp))
                    return;
                if (_lastTimestamp != 0 && timestamp < _lastTimestamp)
                    return;
                _lastTimestamp = timestamp;
                if (!_primed)
                {
                    _primed = true;
                    return;
                }
                _label.Text = lines[0] == "english" ? "英文" : "中文";
                Animate();
            }
            catch (IOException)
            {
            }
        }

        private void Animate()
        {
            BeginAnimation(OpacityProperty, null);
            var fadeIn = new DoubleAnimation
            {
                From = Opacity,
                To = 0.96,
                Duration = TimeSpan.FromMilliseconds(110),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            var fadeOut = new DoubleAnimation
            {
                From = 0.96,
                To = 0,
                BeginTime = TimeSpan.FromMilliseconds(900),
                Duration = TimeSpan.FromMilliseconds(280),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
                FillBehavior = FillBehavior.HoldEnd
            };
            var animation = new DoubleAnimationUsingKeyFrames
            {
                FillBehavior = FillBehavior.HoldEnd
            };
            animation.KeyFrames.Add(new EasingDoubleKeyFrame(
                0.96,
                KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(110)),
                new CubicEase { EasingMode = EasingMode.EaseOut }));
            animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(
                0.96,
                KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(900))));
            animation.KeyFrames.Add(new EasingDoubleKeyFrame(
                0,
                KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1180)),
                new CubicEase { EasingMode = EasingMode.EaseInOut }));
            BeginAnimation(OpacityProperty, animation);
        }
    }
}
