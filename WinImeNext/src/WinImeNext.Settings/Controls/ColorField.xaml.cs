using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings.Controls
{
    public partial class ColorField : UserControl
    {
        private static readonly (string Name, string Hex)[] Presets =
        {
            ("白色", "#FFFFFF"), ("雾白", "#F4F4F7"), ("浅灰", "#D9D9E0"), ("石墨", "#8E8E93"),
            ("炭黑", "#1D1D1F"), ("墨黑", "#000000"), ("天空蓝", "#007AFF"), ("浅蓝", "#A8C9FF"),
            ("深海蓝", "#12314A"), ("海蓝", "#1976A8"), ("青瓷", "#0F766E"), ("薄荷", "#7ED6C5"),
            ("森林绿", "#248A3D"), ("浅绿", "#C9E8C8"), ("柠檬黄", "#F4C95D"), ("暖砂", "#EDE4D8"),
            ("陶土", "#B86B43"), ("珊瑚", "#FF7A59"), ("红色", "#D13438"), ("玫红", "#D9468F"),
            ("淡紫", "#C7B7FF"), ("紫色", "#6F5BD3"), ("玫紫", "#A34CB8"), ("靛蓝", "#3949AB")
        };

        private readonly List<(Button Button, string Hex)> _presetButtons =
            new List<(Button Button, string Hex)>();
        private bool _ready;
        private bool _updating;

        public ColorField()
        {
            InitializeComponent();
            BuildPresetButtons();
            _ready = true;
            ApplyValue(false);
        }

        public event RoutedEventHandler? ValueChanged;

        public string Value
        {
            get => HexBox.Text.Trim();
            set
            {
                var next = value ?? string.Empty;
                if (string.Equals(HexBox.Text, next, StringComparison.Ordinal))
                    return;
                HexBox.Text = next;
            }
        }

        private void BuildPresetButtons()
        {
            foreach (var preset in Presets)
            {
                var button = new Button
                {
                    Tag = preset.Hex,
                    ToolTip = preset.Name,
                    Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(preset.Hex)),
                    Style = (Style)FindResource("PresetSwatchStyle")
                };
                button.Click += Preset_Click;
                PresetGrid.Children.Add(button);
                _presetButtons.Add((button, preset.Hex));
            }
        }

        private void SwatchButton_Click(object sender, RoutedEventArgs e)
        {
            ApplyValue(false);
            PalettePopup.IsOpen = true;
        }

        private void HexBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_ready || _updating)
                return;
            ApplyValue(true);
        }

        private void Preset_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string hex)
                return;

            var forceEightDigits = false;
            var alpha = (byte)255;
            if (TryParseValue(Value, out var currentAlpha, out _, out var currentHasAlpha))
            {
                alpha = currentAlpha;
                forceEightDigits = currentHasAlpha;
            }
            if (alpha == 0)
                alpha = 255;

            var preset = (Color)ColorConverter.ConvertFromString(hex);
            SetValueWithoutEvents(FormatColor(preset, alpha, forceEightDigits));
            ApplyValue(true);
            PalettePopup.IsOpen = false;
        }

        private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready || _updating)
                return;
            if (!TryParseValue(Value, out _, out var rgb, out var forceEightDigits))
                return;

            var alpha = (byte)Math.Max(0, Math.Min(255, Math.Round(e.NewValue)));
            SetValueWithoutEvents(FormatColor(rgb, alpha, forceEightDigits));
            ApplyValue(true);
        }

        private void SetValueWithoutEvents(string value)
        {
            _updating = true;
            try
            {
                HexBox.Text = value;
            }
            finally
            {
                _updating = false;
            }
        }

        private void ApplyValue(bool raiseChanged)
        {
            if (!TryParseValue(Value, out var alpha, out var rgb, out _))
            {
                ShowInvalidState();
                if (raiseChanged)
                    ValueChanged?.Invoke(this, new RoutedEventArgs());
                return;
            }

            _updating = true;
            try
            {
                var brush = new SolidColorBrush(Color.FromArgb(alpha, rgb.R, rgb.G, rgb.B));
                SwatchButton.Background = brush;
                PopupCurrentFill.Background = new SolidColorBrush(Color.FromArgb(alpha, rgb.R, rgb.G, rgb.B));
                PopupCurrentFill.BeginAnimation(OpacityProperty, null);
                PopupCurrentFill.Opacity = 1;
                if (PalettePopup.IsOpen)
                {
                    PopupCurrentFill.BeginAnimation(OpacityProperty, new DoubleAnimation
                    {
                        From = 0.55,
                        To = 1,
                        Duration = TimeSpan.FromMilliseconds(120),
                        EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                    });
                }
                PopupHexText.Text = Value.ToUpperInvariant();
                OpacitySlider.IsEnabled = true;
                OpacitySlider.Value = alpha;
                OpacityValueText.Text = $"{Math.Round(alpha / 255d * 100)}%";
                InvalidText.Visibility = Visibility.Collapsed;
                HexBox.ClearValue(BorderBrushProperty);
                UpdatePresetSelection(rgb);
            }
            finally
            {
                _updating = false;
            }

            if (raiseChanged)
                ValueChanged?.Invoke(this, new RoutedEventArgs());
        }

        private void ShowInvalidState()
        {
            _updating = true;
            try
            {
                SwatchButton.Background = Brushes.Transparent;
                PopupCurrentFill.Background = Brushes.Transparent;
                PopupHexText.Text = "无效颜色";
                OpacitySlider.IsEnabled = false;
                OpacityValueText.Text = "--";
                InvalidText.Visibility = Visibility.Visible;
                HexBox.BorderBrush = new SolidColorBrush(Color.FromRgb(0xB4, 0x23, 0x18));
                foreach (var preset in _presetButtons)
                {
                    preset.Button.ClearValue(BorderBrushProperty);
                    preset.Button.ClearValue(BorderThicknessProperty);
                }
            }
            finally
            {
                _updating = false;
            }
        }

        private void UpdatePresetSelection(Color rgb)
        {
            var current = $"#{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}";
            foreach (var preset in _presetButtons)
            {
                if (string.Equals(preset.Hex, current, StringComparison.OrdinalIgnoreCase))
                {
                    preset.Button.BorderBrush = (Brush)FindResource("Accent");
                    preset.Button.BorderThickness = new Thickness(2);
                }
                else
                {
                    preset.Button.ClearValue(BorderBrushProperty);
                    preset.Button.ClearValue(BorderThicknessProperty);
                }
            }
        }

        private static bool TryParseValue(
            string? value,
            out byte alpha,
            out Color rgb,
            out bool hasExplicitAlpha)
        {
            alpha = 255;
            rgb = Colors.White;
            hasExplicitAlpha = false;
            if (!ColorCode.IsValid(value))
                return false;

            var hex = value!.Trim();
            if (hex.StartsWith('#'))
                hex = hex[1..];
            hasExplicitAlpha = hex.Length == 8;
            if (hasExplicitAlpha)
                alpha = byte.Parse(hex.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var offset = hasExplicitAlpha ? 2 : 0;
            var red = byte.Parse(hex.AsSpan(offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var green = byte.Parse(hex.AsSpan(offset + 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            var blue = byte.Parse(hex.AsSpan(offset + 4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            rgb = Color.FromRgb(red, green, blue);
            return true;
        }

        private static string FormatColor(Color rgb, byte alpha, bool forceEightDigits)
        {
            var rgbHex = $"{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}";
            return alpha == 255 && !forceEightDigits
                ? "#" + rgbHex
                : $"#{alpha:X2}{rgbHex}";
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape && PalettePopup.IsOpen)
            {
                PalettePopup.IsOpen = false;
                e.Handled = true;
                return;
            }
            base.OnPreviewKeyDown(e);
        }
    }
}
