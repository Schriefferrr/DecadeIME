using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using WinImeNext.Settings.Controls;
using WinImeNext.Settings.Core;
using Microsoft.Win32;

namespace WinImeNext.Settings
{
    public partial class MainWindow : Window, IDisposable
    {
        private readonly WeaselConfigStore _store = new WeaselConfigStore();
        private ClipboardMemoryStore _memoryStore = new ClipboardMemoryStore();
        private ClipboardMemoryWatcher? _memoryWatcher;
        private readonly DispatcherTimer _autoSaveTimer;
        private bool _autoSaveReady;
        private const int MemoryPageSize = 10;
        private int _memoryPageIndex;
        private string? _editingMemoryId;
        private const int WmNcHitTest = 0x0084;
        private const double ResizeEdgeThickness = 8d;
        private const int HtLeft = 10;
        private const int HtRight = 11;
        private const int HtTop = 12;
        private const int HtTopLeft = 13;
        private const int HtTopRight = 14;
        private const int HtBottom = 15;
        private const int HtBottomLeft = 16;
        private const int HtBottomRight = 17;
        private HwndSource? _windowSource;
        private readonly IReadOnlyList<string> _previewWords = new[]
        {
            "你好", "拟定", "内容", "逆光", "年度",
            "拈花", "呢喃", "暖意", "能力", "宁和"
        };
        private readonly IReadOnlyList<string> _previewComments = new[]
        {
            "hello", "draft", "content", "backlight", "annual",
            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty
        };
        private CandidateStyle? _previewStyle;
        private bool _schemaReady;
        private string? _selectedSchemaId;
        private readonly string _rimeDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Rime");

        public MainWindow()
        {
            InitializeComponent();
            _autoSaveTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(450)
            };
            _autoSaveTimer.Tick += AutoSaveTimer_Tick;
            FontFaceBox.ItemsSource = FontCatalog.All;
            LoadStyle(_store.Load() ?? new CandidateStyle());
            RefreshMemory();
            _autoSaveReady = true;
            Loaded += OnWindowLoaded;
            Closed += OnWindowClosed;
            SourceInitialized += OnSourceInitialized;
            StateChanged += OnWindowStateChanged;
        }

        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            _windowSource = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
            _windowSource?.AddHook(WindowProc);
            UpdateWindowCorners();
        }

        private IntPtr WindowProc(
            IntPtr hwnd,
            int message,
            IntPtr wParam,
            IntPtr lParam,
            ref bool handled)
        {
            if (message == WmNcHitTest && WindowState == WindowState.Normal)
            {
                var packed = lParam.ToInt64();
                var screenPoint = new Point(
                    unchecked((short)(packed & 0xFFFF)),
                    unchecked((short)((packed >> 16) & 0xFFFF)));
                var hit = GetResizeHitTest(
                    WindowState,
                    ActualWidth,
                    ActualHeight,
                    PointFromScreen(screenPoint));
                if (hit != IntPtr.Zero)
                {
                    handled = true;
                    return hit;
                }
            }
            return IntPtr.Zero;
        }

        internal static IntPtr GetResizeHitTest(
            WindowState state,
            double width,
            double height,
            Point point)
        {
            if (state != WindowState.Normal || width <= 0 || height <= 0)
                return IntPtr.Zero;

            var left = point.X >= 0 && point.X <= ResizeEdgeThickness;
            var right = point.X >= width - ResizeEdgeThickness && point.X <= width;
            var top = point.Y >= 0 && point.Y <= ResizeEdgeThickness;
            var bottom = point.Y >= height - ResizeEdgeThickness && point.Y <= height;

            if (top && left)
                return new IntPtr(HtTopLeft);
            if (top && right)
                return new IntPtr(HtTopRight);
            if (bottom && left)
                return new IntPtr(HtBottomLeft);
            if (bottom && right)
                return new IntPtr(HtBottomRight);
            if (left)
                return new IntPtr(HtLeft);
            if (right)
                return new IntPtr(HtRight);
            if (top)
                return new IntPtr(HtTop);
            if (bottom)
                return new IntPtr(HtBottom);
            return IntPtr.Zero;
        }

        private void OnWindowStateChanged(object? sender, EventArgs e)
        {
            UpdateWindowCorners();
        }

        private void UpdateWindowCorners()
        {
            PageRoot.CornerRadius = WindowState == WindowState.Maximized
                ? new CornerRadius(0)
                : new CornerRadius(10);
        }

        private void OnWindowLoaded(object sender, RoutedEventArgs e)
        {
            FitToWorkArea();
            _memoryWatcher = new ClipboardMemoryWatcher(_memoryStore, RefreshMemory);
            WeaselNotificationSuppressor.SuppressForCurrentUser();
            WeaselLocator.RepairCurrentUserRoot();
            var installedStyle = _store.Load();
            if (installedStyle != null)
            {
                // Migrate configurations written by older versions so newly
                // added Rime preferences are available before the first edit.
                _store.Save(installedStyle);
            }
            AppearanceNav.IsChecked = true;
        }

        private void FitToWorkArea()
        {
            var workArea = SystemParameters.WorkArea;
            var margin = 24d;
            var availableWidth = Math.Max(640d, workArea.Width - margin * 2);
            var availableHeight = Math.Max(480d, workArea.Height - margin * 2);

            MinWidth = Math.Min(MinWidth, availableWidth);
            MinHeight = Math.Min(MinHeight, availableHeight);
            Width = Math.Min(Width, availableWidth);
            Height = Math.Min(Height, availableHeight);
            Left = workArea.Left + Math.Max(0d, (workArea.Width - Width) / 2);
            Top = workArea.Top + Math.Max(0d, (workArea.Height - Height) / 2);
        }

        private void OnWindowClosed(object? sender, EventArgs e)
        {
            Dispose();
        }

        public void Dispose()
        {
            if (_windowSource != null)
            {
                _windowSource.RemoveHook(WindowProc);
                _windowSource = null;
            }
            _memoryWatcher?.Dispose();
            _memoryWatcher = null;
            _autoSaveTimer.Stop();
            GC.SuppressFinalize(this);
        }

        private CandidateStyle? ReadStyle()
        {
            try
            {
                var style = new CandidateStyle
                {
                    FontFace = (FontFaceBox.SelectedItem as FontEntry)?.FamilyName ?? "Microsoft YaHei",
                    FontPoint = ParseDouble(FontPointBox.Text, "候选字号"),
                    CommentFontFace = "Segoe UI Semilight",
                    CommentFontPoint = 10,
                    AlignType = "bottom",
                    EnglishCommitShortcut = RimePreferences.EnglishCommitShortcut,
                    ShowEnglishComments = ShowCommentsBox.IsChecked == true,
                    CandidateCount = CandidateCountField.IntegerValue,
                    BorderWidth = BorderWidthField.IntegerValue,
                    MarginX = MarginXField.IntegerValue,
                    MarginY = MarginYField.IntegerValue,
                    CandidateSpacing = CandidateSpacingField.IntegerValue,
                    HilitePadding = HilitePaddingField.IntegerValue,
                    CornerRadius = CornerRadiusField.IntegerValue,
                    MinWidth = MinWidthField.IntegerValue,
                    ShadowRadius = ShadowRadiusField.IntegerValue,
                    MaxWidth = 0,
                    MinHeight = MinHeightField.IntegerValue,
                    MaxHeight = MaxHeightField.IntegerValue,
                    ShadowOffsetX = ShadowOffsetXField.IntegerValue,
                    ShadowOffsetY = ShadowOffsetYField.IntegerValue,
                    LineSpacing = LineSpacingField.IntegerValue,
                    Baseline = BaselineField.IntegerValue,
                    BackColor = BackColorBox.Value,
                    CandidateBackColor = CandidateBackColorBox.Value,
                    BorderColor = BorderColorBox.Value,
                    CandidateTextColor = CandidateTextColorBox.Value,
                    HilitedBackColor = HilitedBackColorBox.Value,
                    HilitedCandidateBackColor = HilitedCandidateBackColorBox.Value,
                    HilitedCandidateTextColor = HilitedCandidateTextColorBox.Value,
                    HilitedLabelColor = HilitedLabelColorBox.Value,
                    LabelColor = LabelColorBox.Value,
                    TextColor = TextColorBox.Value,
                    HilitedTextColor = TextColorBox.Value,
                    CommentTextColor = CommentTextColorBox.Value,
                    HilitedCommentTextColor = HilitedCommentTextColorBox.Value,
                    ShadowColor = ShadowColorBox.Value,
                    CandidateShadowColor = CandidateShadowColorBox.Value,
                    HilitedCandidateShadowColor = HilitedCandidateShadowColorBox.Value,
                    ArrowKeyPaging = true,
                    CommaPeriodKeyPaging = CommaPeriodPagingBox.IsChecked == true,
                    MinusEqualKeyPaging = MinusEqualPagingBox.IsChecked == true,
                    BracketKeyPaging = BracketPagingBox.IsChecked == true,
                    ControlSpaceModeSwitch = false,
                    ShiftModeSwitch = ShiftModeSwitchBox.IsChecked == true,
                    ControlModeSwitch = false,
                    ShiftSpaceFullShape = ShiftSpaceFullShapeBox.IsChecked == true,
                    ControlPeriodAsciiPunctuation =
                        ControlPeriodAsciiPunctuationBox.IsChecked == true
                };
                return style;
            }
            catch (FormatException ex)
            {
                ValidationText.Text = ex.Message;
                return null;
            }
        }

        private static double ParseDouble(string text, string name)
        {
            if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                throw new FormatException($"{name}必须是数字。");
            return value;
        }

        private static int ParseInt(string text, string name)
        {
            if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
                throw new FormatException($"{name}必须是整数。");
            return value;
        }

        private void LoadStyle(CandidateStyle style)
        {
            style.CommentFontFace = "Segoe UI Semilight";
            style.CommentFontPoint = 10;
            style.AlignType = "bottom";
            var font = FontCatalog.Ensure(style.FontFace);
            if (!FontFaceBox.Items.Contains(font))
            {
                var items = FontCatalog.All.ToList();
                items.Insert(0, font);
                FontFaceBox.ItemsSource = items;
            }
            FontFaceBox.SelectedItem = font;
            FontPointBox.Text = style.FontPoint.ToString(CultureInfo.InvariantCulture);
            CandidateCountField.Value = style.CandidateCount;
            BorderWidthField.Value = style.BorderWidth;
            MarginXField.Value = style.MarginX;
            MarginYField.Value = style.MarginY;
            CandidateSpacingField.Value = style.CandidateSpacing;
            HilitePaddingField.Value = style.HilitePadding;
            CornerRadiusField.Value = style.CornerRadius;
            MinWidthField.Value = style.MinWidth;
            ShadowRadiusField.Value = style.ShadowRadius;
            style.MaxWidth = 0;
            ShowCommentsBox.IsChecked = style.ShowEnglishComments;
            MinHeightField.Value = style.MinHeight;
            MaxHeightField.Value = style.MaxHeight;
            ShadowOffsetXField.Value = style.ShadowOffsetX;
            ShadowOffsetYField.Value = style.ShadowOffsetY;
            LineSpacingField.Value = style.LineSpacing;
            BaselineField.Value = style.Baseline;
            BackColorBox.Value = style.BackColor;
            CandidateBackColorBox.Value = style.CandidateBackColor;
            BorderColorBox.Value = style.BorderColor;
            CandidateTextColorBox.Value = style.CandidateTextColor;
            HilitedBackColorBox.Value = style.HilitedBackColor;
            HilitedCandidateBackColorBox.Value = style.HilitedCandidateBackColor;
            HilitedCandidateTextColorBox.Value = style.HilitedCandidateTextColor;
            HilitedLabelColorBox.Value = style.HilitedLabelColor;
            LabelColorBox.Value = style.LabelColor;
            TextColorBox.Value = style.HilitedTextColor;
            CommentTextColorBox.Value = style.CommentTextColor;
            HilitedCommentTextColorBox.Value = style.HilitedCommentTextColor;
            ShadowColorBox.Value = style.ShadowColor;
            CandidateShadowColorBox.Value = style.CandidateShadowColor;
            HilitedCandidateShadowColorBox.Value = style.HilitedCandidateShadowColor;
            CommaPeriodPagingBox.IsChecked = style.CommaPeriodKeyPaging;
            MinusEqualPagingBox.IsChecked = style.MinusEqualKeyPaging;
            BracketPagingBox.IsChecked = style.BracketKeyPaging;
            ShiftModeSwitchBox.IsChecked = style.ShiftModeSwitch;
            ShiftSpaceFullShapeBox.IsChecked = style.ShiftSpaceFullShape;
            NoFullShapeSwitchBox.IsChecked = !style.ShiftSpaceFullShape;
            ControlPeriodAsciiPunctuationBox.IsChecked =
                style.ControlPeriodAsciiPunctuation;
            NoAsciiPunctuationSwitchBox.IsChecked =
                !style.ControlPeriodAsciiPunctuation;
            RenderPreview(style);
        }

        private void RenderPreview(CandidateStyle style)
        {
            try
            {
                PreviewSurface.Background = Brush(style.BackColor);
                PreviewSurface.BorderBrush = Brush(style.BorderColor);
                PreviewSurface.BorderThickness = new Thickness(Math.Min(style.BorderWidth, 8));
                PreviewSurface.CornerRadius = new CornerRadius(Math.Min(style.CornerRadius, 32));
                // Weasel expands every highlight by hilite_padding and uses
                // max(margin, hilite_padding) as the window inset. In WPF the
                // item Border already includes that padding, so subtract it
                // once to keep the visible panel edge aligned with Weasel.
                var outerInsetX = Math.Max(style.MarginX - style.HilitePadding, 0) +
                                  Math.Min(style.BorderWidth, 8);
                var outerInsetY = Math.Max(style.MarginY - style.HilitePadding, 0) +
                                  Math.Min(style.BorderWidth, 8);
                PreviewSurface.Padding = new Thickness(
                    outerInsetX,
                    outerInsetY,
                    outerInsetX,
                    outerInsetY);
                PreviewSurface.MinWidth = style.MinWidth;
                PreviewSurface.MaxWidth = double.PositiveInfinity;
                PreviewSurface.MinHeight = style.MinHeight;
                PreviewSurface.MaxHeight = style.MaxHeight > 0 ? style.MaxHeight : double.PositiveInfinity;
                PreviewPreedit.Foreground = Brush(style.HilitedTextColor);
                PreviewPreeditHost.Background = Brush(style.HilitedBackColor);
                PreviewPreeditHost.Padding = new Thickness(
                    style.HilitePadding,
                    style.HilitePadding,
                    style.HilitePadding,
                    style.HilitePadding);
                PreviewPreeditHost.Margin = new Thickness(
                    0, 0, 0, Math.Max(style.Spacing - style.HilitePadding * 2, 0));
                PreviewPreedit.FontFamily = FontCatalog.Resolve(style.FontFace);
                _previewStyle = style;
                UpdatePreviewLayout();
                ValidationText.Text = string.Empty;
            }
            catch (Exception ex) when (ex is FormatException || ex is ArgumentException)
            {
                ValidationText.Text = ex.Message;
            }
        }

        internal static ItemsPanelTemplate BuildCandidatePanel()
        {
            var factory = new FrameworkElementFactory(typeof(StackPanel));
            factory.SetValue(StackPanel.OrientationProperty, PreviewCandidateOrientation);
            var template = new ItemsPanelTemplate();
            template.VisualTree = factory;
            return template;
        }

        internal static Orientation PreviewCandidateOrientation => Orientation.Horizontal;

        private void PreviewViewport_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_previewStyle != null)
                UpdatePreviewLayout();
        }

        private void UpdatePreviewLayout()
        {
            var style = _previewStyle;
            if (style == null)
                return;

            var availableWidth = GetPreviewAvailableWidth();
            var scale = 1d;
            if (availableWidth > 0)
            {
                ApplyPreviewScale(style, 1);
                PreviewSurface.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                var desiredWidth = PreviewSurface.DesiredSize.Width;
                if (desiredWidth > availableWidth)
                    scale = Math.Max(0.1, availableWidth / desiredWidth * 0.995);
            }
            ApplyPreviewScale(style, scale);
            PreviewSurface.MinWidth = style.MinWidth * scale;
            PreviewSurface.MaxWidth = availableWidth > 0
                ? Math.Max(availableWidth, PreviewSurface.MinWidth)
                : double.PositiveInfinity;
            PreviewShadowLayer.Effect = BuildPreviewShadow(style, scale);
        }

        private double GetPreviewAvailableWidth()
        {
            return Math.Max(PreviewViewport.ActualWidth, 0);
        }

        private void ApplyPreviewScale(CandidateStyle style, double scale)
        {
            var borderWidth = Math.Min(style.BorderWidth, 8) * scale;
            var outerInsetX = (Math.Max(style.MarginX - style.HilitePadding, 0) +
                               Math.Min(style.BorderWidth, 8)) * scale;
            var outerInsetY = (Math.Max(style.MarginY - style.HilitePadding, 0) +
                               Math.Min(style.BorderWidth, 8)) * scale;
            PreviewSurface.BorderThickness = new Thickness(borderWidth);
            PreviewSurface.CornerRadius = new CornerRadius(style.CornerRadius * scale);
            PreviewSurface.Padding = new Thickness(
                outerInsetX,
                outerInsetY,
                outerInsetX,
                outerInsetY);
            PreviewPreeditHost.Padding = new Thickness(
                style.HilitePadding * scale,
                style.HilitePadding * scale,
                style.HilitePadding * scale,
                style.HilitePadding * scale);
            PreviewPreeditHost.Margin = new Thickness(
                0,
                0,
                0,
                Math.Max(style.Spacing - style.HilitePadding * 2, 0) * scale);
            PreviewPreedit.FontSize = Math.Max(8, style.FontPoint * 96.0 / 72.0 * scale);
            PreviewCandidates.ItemsSource = BuildPreviewItems(
                style,
                _previewWords,
                commentWords: style.ShowEnglishComments ? _previewComments : null,
                scale: scale);
        }

        private static DropShadowEffect? BuildPreviewShadow(CandidateStyle style, double scale)
        {
            var shadow = BuildShadow(style);
            if (shadow == null)
                return null;
            shadow.BlurRadius = Math.Max(0.5, style.ShadowRadius * scale);
            shadow.ShadowDepth = Math.Sqrt(
                style.ShadowOffsetX * style.ShadowOffsetX +
                style.ShadowOffsetY * style.ShadowOffsetY) * scale;
            return shadow;
        }

        internal static IReadOnlyList<PreviewItem> BuildPreviewItems(
            CandidateStyle style,
            IReadOnlyList<string> previewWords,
            Func<string, FontFamily>? fontResolver = null,
            IReadOnlyList<string>? commentWords = null,
            double scale = 1)
        {
            var resolveFont = fontResolver ?? FontCatalog.Resolve;
            scale = Math.Max(0.1, scale);
            var count = Math.Max(1, Math.Min(style.CandidateCount, previewWords.Count));
            // Weasel expands each candidate's highlight by hilite_padding and
            // normalizes candidate_spacing to at least twice that padding.
            // The WPF item Border carries the same padding, so the gap between
            // the visible item boxes is what remains after the expansion.
            var candidateGap = Math.Max(style.CandidateSpacing - style.HilitePadding * 2, 0) * scale;
            var items = new List<PreviewItem>(count);
            for (var i = 0; i < count; i++)
            {
                var selected = i == 0;
                items.Add(new PreviewItem(
                    style.LabelFormat.Replace("%s", (i + 1).ToString(CultureInfo.InvariantCulture)),
                    previewWords[i],
                    selected ? style.HilitedLabelColor : style.LabelColor,
                    selected ? style.HilitedCandidateTextColor : style.CandidateTextColor,
                    selected ? style.HilitedCandidateBackColor : style.CandidateBackColor,
                    commentWords != null && i < commentWords.Count ? commentWords[i] : string.Empty,
                    selected ? style.HilitedCommentTextColor : style.CommentTextColor,
                    selected ? style.HilitedCandidateShadowColor : style.CandidateShadowColor,
                    i == count - 1 ? 0 : candidateGap,
                    style,
                    resolveFont,
                    scale));
            }
            return items;
        }

        private static SolidColorBrush Brush(string value)
        {
            if (!ColorCode.IsValid(value))
                throw new ArgumentException($"颜色值无效：{value}");
            var hex = value[0] == '#' ? value.Substring(1) : value;
            if (hex.Length == 6)
                hex = "FF" + hex;
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#" + hex));
        }

        internal static DropShadowEffect? BuildShadow(CandidateStyle style)
        {
            if (style.ShadowRadius <= 0)
                return null;
            return BuildShadow(style, style.ShadowColor);
        }

        internal static DropShadowEffect? BuildShadow(CandidateStyle style, string shadowColor)
        {
            if (style.ShadowRadius <= 0 || !ColorCode.IsValid(shadowColor))
                return null;
            var shadow = Brush(shadowColor);
            var color = shadow.Color;
            if (color.A == 0)
                return null;
            return new DropShadowEffect
            {
                Color = Color.FromRgb(color.R, color.G, color.B),
                Opacity = color.A / 255d,
                BlurRadius = style.ShadowRadius,
                ShadowDepth = Math.Sqrt(
                    style.ShadowOffsetX * style.ShadowOffsetX +
                    style.ShadowOffsetY * style.ShadowOffsetY),
                Direction = Math.Atan2(style.ShadowOffsetY, style.ShadowOffsetX) * 180 / Math.PI
            };
        }

        private void Input_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded)
                return;
            var style = ReadStyle();
            if (style == null)
                return;
            RenderPreview(style);
            if (_autoSaveReady)
            {
                _autoSaveTimer.Stop();
                _autoSaveTimer.Start();
            }
        }

        private void FontSelection_Changed(object sender, SelectionChangedEventArgs e)
        {
            Input_Changed(sender, e);
        }

        private void ColorField_ValueChanged(object sender, RoutedEventArgs e)
        {
            if (IsLoaded &&
                sender is ColorField field &&
                ShouldEnableShadowRadius(field.Value, ShadowRadiusField.IntegerValue) &&
                (ReferenceEquals(field, ShadowColorBox) ||
                 ReferenceEquals(field, CandidateShadowColorBox) ||
                 ReferenceEquals(field, HilitedCandidateShadowColorBox)))
            {
                ShadowRadiusField.Value = 4;
            }
            Input_Changed(sender, e);
        }

        internal static bool ShouldEnableShadowRadius(string value, int currentRadius)
        {
            if (currentRadius != 0 || !ColorCode.IsValid(value))
                return false;
            var hex = value[0] == '#' ? value.Substring(1) : value;
            if (hex.Length == 6)
                return true;
            return !int.TryParse(
                hex.AsSpan(0, 2),
                NumberStyles.HexNumber,
                CultureInfo.InvariantCulture,
                out var alpha) || alpha != 0;
        }

        private void RangeField_ValueChanged(object sender, RoutedEventArgs e)
        {
            Input_Changed(sender, e);
        }

        private void Shortcut_Changed(object sender, RoutedEventArgs e)
        {
            Input_Changed(sender, e);
        }

        private void ShowStatus(string message, bool fadeOut)
        {
            StatusText.BeginAnimation(OpacityProperty, null);
            StatusText.Opacity = 1;
            StatusText.Text = message;
            if (!fadeOut)
                return;

            var fade = new DoubleAnimation
            {
                From = 1,
                To = 0,
                BeginTime = TimeSpan.FromMilliseconds(1200),
                Duration = TimeSpan.FromMilliseconds(320),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
                FillBehavior = FillBehavior.HoldEnd
            };
            StatusText.BeginAnimation(OpacityProperty, fade);
        }

        private void AutoSaveTimer_Tick(object? sender, EventArgs e)
        {
            _autoSaveTimer.Stop();
            if (!_autoSaveReady)
                return;
            var style = ReadStyle();
            if (style == null)
                return;
            var errors = style.Validate().ToList();
            if (errors.Count > 0)
            {
                ValidationText.Text = string.Join(Environment.NewLine, errors);
                ShowStatus("设置未保存：请修正输入", false);
                return;
            }
            try
            {
                _store.Save(style);
                ValidationText.Text = string.Empty;
                ShowStatus(TryDeploy() ? "已自动保存并更新" : "已自动保存", true);
            }
            catch (Exception ex)
            {
                ValidationText.Text = ex.Message;
                ShowStatus("自动保存失败", false);
            }
        }

        private void ThemeCard_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || sender is not RadioButton button || button.Tag is not string preset)
                return;
            ApplyPreset(preset);
        }

        private void ApplyPreset(string preset)
        {
            var theme = PresetThemes.All.FirstOrDefault(x => x.Id == preset);
            if (theme == null)
                return;
            var style = ReadStyle();
            if (style == null)
                return;
            PresetThemes.ApplyPalette(style, theme);
            LoadStyle(style);
            RenderPreview(style);
            if (_autoSaveReady)
            {
                _autoSaveTimer.Stop();
                _autoSaveTimer.Start();
            }
        }

        private static bool TryDeploy()
        {
            var deployer = WeaselLocator.FindDeployer();
            if (deployer == null)
                return false;
            try
            {
                WeaselNotificationSuppressor.SuppressForCurrentUser();
                Process.Start(new ProcessStartInfo(deployer, "/deploy")
                {
                    UseShellExecute = true,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void RefreshMemory()
        {
            var page = _memoryStore.Query(MemorySearchBox.Text, _memoryPageIndex, MemoryPageSize);
            _memoryPageIndex = page.PageIndex;
            MemoryList.ItemsSource = page.Entries.Select(entry => new MemoryItem(
                entry.Id,
                entry.Text,
                entry.CapturedAt.ToLocalTime().ToString("MM-dd HH:mm", CultureInfo.CurrentCulture),
                entry.IsPinned)).ToList();
            if (page.OverallCount == 0)
                MemorySummaryText.Text = "还没有记录。复制任意文本后会自动出现在这里。";
            else if (page.TotalCount == 0)
                MemorySummaryText.Text = $"没有找到匹配内容；共保存 {page.OverallCount} 条。";
            else
                MemorySummaryText.Text = $"已保存 {page.OverallCount} 条文本；置顶条目优先，其余按时间倒序。";
            MemoryPathText.Text = _memoryStore.MemoryPath;
            MemoryPageBox.Text = (page.PageIndex + 1).ToString(CultureInfo.InvariantCulture);
            MemoryPageCountText.Text = $"/ {page.PageCount}";
            PreviousMemoryPageButton.IsEnabled = page.PageIndex > 0;
            NextMemoryPageButton.IsEnabled = page.PageIndex + 1 < page.PageCount;
            MemoryList.Visibility = page.Entries.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            PreviousMemoryPageButton.Visibility = page.PageCount > 1 ? Visibility.Visible : Visibility.Hidden;
            NextMemoryPageButton.Visibility = page.PageCount > 1 ? Visibility.Visible : Visibility.Hidden;
            MemoryPageControls.Visibility = page.PageCount > 1 ? Visibility.Visible : Visibility.Hidden;
        }

        private void ClearMemory_Click(object sender, RoutedEventArgs e)
        {
            var count = _memoryStore.Load().Count;
            if (count == 0)
            {
                ShowStatus("剪切板内容已经是空的", false);
                return;
            }
            if (!ConfirmationDialog.Confirm(
                    this,
                    "清空剪切板",
                    $"确定清空全部 {count} 条剪切板内容吗？此操作无法撤销。",
                    "清空全部"))
                return;
            _memoryStore.Clear();
            _memoryPageIndex = 0;
            RefreshMemory();
            ShowStatus("已清空剪切板内容", false);
        }

        private void OpenMemoryFolder_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(_memoryStore.StorageDirectory);
                Process.Start(new ProcessStartInfo(_memoryStore.StorageDirectory) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.ComponentModel.Win32Exception)
            {
                ShowStatus($"无法打开文件夹：{ex.Message}", false);
            }
        }

        private void ChangeMemoryPath_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFolderDialog
            {
                Title = "选择剪切板内容保存位置",
                InitialDirectory = _memoryStore.StorageDirectory,
                Multiselect = false
            };
            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                _memoryStore.SetStorageDirectory(dialog.FolderName);
                _memoryWatcher?.Dispose();
                _memoryWatcher = new ClipboardMemoryWatcher(_memoryStore, RefreshMemory);
                _memoryPageIndex = 0;
                RefreshMemory();
                ShowStatus("剪切板保存位置已更新", false);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is ArgumentException)
            {
                ShowStatus($"无法更改保存位置：{ex.Message}", false);
            }
        }

        private void ExportMemory_Click(object sender, RoutedEventArgs e)
        {
            var entries = _memoryStore.Load();
            if (entries.Count == 0)
            {
                ShowStatus("没有可导出的剪切板内容", false);
                return;
            }

            var dialog = new SaveFileDialog
            {
                Title = "导出剪切板内容",
                Filter = "文本文件 (*.txt)|*.txt",
                DefaultExt = ".txt",
                AddExtension = true,
                FileName = $"十年输入法-剪切板-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
            };
            if (dialog.ShowDialog(this) != true)
                return;

            try
            {
                File.WriteAllText(
                    dialog.FileName,
                    ClipboardMemoryStore.ExportText(entries),
                    new System.Text.UTF8Encoding(true));
                ShowStatus($"已导出 {entries.Count} 条剪切板内容", false);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                ShowStatus($"导出失败：{ex.Message}", false);
            }
        }

        private void AddMemory_Click(object sender, RoutedEventArgs e)
        {
            _editingMemoryId = null;
            MemoryEditorTitle.Text = "添加剪切板内容";
            MemoryEditorBox.Text = string.Empty;
            MemoryEditorPanel.Visibility = Visibility.Visible;
            MemoryEditorBox.Focus();
        }

        private void EditMemory_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string id)
                return;
            var entry = _memoryStore.Load().FirstOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.Ordinal));
            if (entry == null)
                return;
            _editingMemoryId = id;
            MemoryEditorTitle.Text = "编辑剪切板内容";
            MemoryEditorBox.Text = entry.Text;
            MemoryEditorPanel.Visibility = Visibility.Visible;
            MemoryEditorBox.Focus();
            MemoryEditorBox.CaretIndex = MemoryEditorBox.Text.Length;
        }

        private void SaveMemoryEdit_Click(object sender, RoutedEventArgs e)
        {
            var text = MemoryEditorBox.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                ShowStatus("剪切板内容不能为空", false);
                MemoryEditorBox.Focus();
                return;
            }

            var wasEditing = _editingMemoryId != null;
            if (!wasEditing)
                _memoryStore.Add(text);
            else
                _memoryStore.Update(_editingMemoryId!, text);
            CancelMemoryEdit();
            if (!wasEditing)
                _memoryPageIndex = 0;
            RefreshMemory();
            ShowStatus(wasEditing ? "已更新剪切板内容" : "已添加剪切板内容", false);
        }

        private void CancelMemoryEdit_Click(object sender, RoutedEventArgs e)
        {
            CancelMemoryEdit();
        }

        private void CancelMemoryEdit()
        {
            _editingMemoryId = null;
            MemoryEditorBox.Text = string.Empty;
            MemoryEditorPanel.Visibility = Visibility.Collapsed;
        }

        private void DeleteMemory_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string id)
                return;
            var entry = _memoryStore.Load().FirstOrDefault(item =>
                string.Equals(item.Id, id, StringComparison.Ordinal));
            if (entry == null)
                return;
            var preview = entry.Text.Length <= 36
                ? entry.Text
                : string.Concat(entry.Text.AsSpan(0, 36), "…");
            if (!ConfirmationDialog.Confirm(
                    this,
                    "删除这条内容",
                    $"删除后无法恢复。{Environment.NewLine}{Environment.NewLine}{preview}",
                    "删除"))
                return;
            _memoryStore.Remove(id);
            CancelMemoryEdit();
            RefreshMemory();
            ShowStatus("已删除剪切板内容", false);
        }

        private void TogglePinMemory_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string id)
                return;
            if (!_memoryStore.TogglePinned(id))
                return;
            CancelMemoryEdit();
            RefreshMemory();
            ShowStatus("已更新置顶状态", true);
        }

        private void MemorySearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded)
                return;
            _memoryPageIndex = 0;
            RefreshMemory();
        }

        private void PreviousMemoryPage_Click(object sender, RoutedEventArgs e)
        {
            if (_memoryPageIndex <= 0)
                return;
            _memoryPageIndex--;
            RefreshMemory();
        }

        private void NextMemoryPage_Click(object sender, RoutedEventArgs e)
        {
            _memoryPageIndex++;
            RefreshMemory();
        }

        private void MemoryPageBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key != System.Windows.Input.Key.Enter)
                return;
            if (!int.TryParse(
                    MemoryPageBox.Text,
                    System.Globalization.NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var requestedPage) ||
                requestedPage < 1)
            {
                RefreshMemory();
                return;
            }
            _memoryPageIndex = requestedPage - 1;
            RefreshMemory();
            e.Handled = true;
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded || sender is not RadioButton item)
                return;

            switch (item.CommandParameter as string)
            {
                case "appearance":
                    ShowPage("外观", string.Empty, ThemeCard, FontCard, ColorCard);
                    break;
                case "layout":
                    ShowPage("候选布局", string.Empty, LayoutCard);
                    break;
                case "shortcuts":
                    ShowPage("快捷键", string.Empty, ShortcutCard);
                    break;
                case "memory":
                    RefreshMemory();
                    ShowPage("剪切板",
                        string.Empty,
                        MemoryCard);
                    break;
                case "schemas":
                    RefreshSchemas();
                    ShowPage("输入方案", string.Empty, SchemaCard);
                    break;
            }
        }

        private void ShowPage(string title, string description, params UIElement[] visibleCards)
        {
            BreadcrumbText.Text = $"设置中心  /  {title}";
            PageTitleText.Text = title;
            PageDescriptionText.Text = description;
            PageDescriptionText.Visibility = string.IsNullOrWhiteSpace(description)
                ? Visibility.Collapsed
                : Visibility.Visible;
            var showPreview = PageShowsPreview(title);
            UpdatePreviewVisibility(showPreview);
            ThemeCard.Visibility = Visibility.Collapsed;
            FontCard.Visibility = Visibility.Collapsed;
            LayoutCard.Visibility = Visibility.Collapsed;
            ColorCard.Visibility = Visibility.Collapsed;
            ShortcutCard.Visibility = Visibility.Collapsed;
            MemoryCard.Visibility = Visibility.Collapsed;
            SchemaCard.Visibility = Visibility.Collapsed;
            foreach (var card in visibleCards)
                card.Visibility = Visibility.Visible;
            PageScroll.ScrollToTop();
        }

        internal static bool PageShowsPreview(string title)
        {
            return title == "外观" || title == "候选布局";
        }

        private void RefreshSchemas()
        {
            _schemaReady = false;
            var discovered = RimeSchemaCatalog.Discover(_rimeDirectory);
            var defaultPath = RimeSchemaPreferences.DefaultCustomPath(_rimeDirectory);
            var deployed = File.Exists(defaultPath)
                ? RimeSchemaPreferences.ReadEnabled(
                    File.ReadAllText(defaultPath, System.Text.Encoding.UTF8))
                : null;
            var schemas = RimeSchemaPreferences.OrderForDisplay(discovered, deployed);
            _selectedSchemaId = RimeSchemaPreferences.LoadSelected(_rimeDirectory, schemas);
            SchemaList.ItemsSource = schemas.Select(schema => new SchemaItem(
                schema,
                string.Equals(schema.Id, _selectedSchemaId, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            SchemaCountText.Text = $"{schemas.Count} 个方案";
            SchemaEmptyText.Visibility = schemas.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            SchemaList.Visibility = schemas.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
            var current = schemas.FirstOrDefault(schema =>
                string.Equals(schema.Id, _selectedSchemaId, StringComparison.OrdinalIgnoreCase));
            SchemaStatusText.Text = current == null
                ? "选择方案后会自动保存并重新部署。"
                : $"当前使用：{current.Name}。切换后会自动保存并重新部署。";
            SchemaList.SelectedItem = SchemaList.Items.Cast<SchemaItem>().FirstOrDefault(item =>
                string.Equals(item.Id, _selectedSchemaId, StringComparison.OrdinalIgnoreCase));
            _schemaReady = true;
        }

        private void SchemaList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (!_schemaReady || !IsLoaded || SchemaList.SelectedItem is not SchemaItem item)
                return;
            if (string.Equals(item.Id, _selectedSchemaId, StringComparison.OrdinalIgnoreCase))
                return;
            try
            {
                var available = SchemaList.Items.Cast<SchemaItem>().Select(entry => entry.Id).ToList();
                RimeSchemaPreferences.Save(_rimeDirectory, item.Id, available);
                _selectedSchemaId = item.Id;
                foreach (var entry in SchemaList.Items.Cast<SchemaItem>())
                    entry.RefreshCurrent(string.Equals(entry.Id, item.Id, StringComparison.OrdinalIgnoreCase));
                SchemaStatusText.Text = $"正在启用：{item.Name}…";
                var deployed = TryDeploy();
                SchemaStatusText.Text = deployed
                    ? $"已保存并开始重新部署：{item.Name}。稍候片刻即可使用。"
                    : $"已保存：{item.Name}。未找到 WeaselDeployer，下次启动输入法时生效。";
                ShowStatus(deployed ? "输入方案已更新" : "输入方案已保存", true);
            }
            catch (Exception ex)
            {
                SchemaStatusText.Text = "切换失败：" + ex.Message;
                ShowStatus("输入方案切换失败", false);
            }
        }

        private void UpdatePreviewVisibility(bool show)
        {
            PreviewCard.BeginAnimation(OpacityProperty, null);
            if (PreviewCard.RenderTransform is TranslateTransform translate)
                translate.BeginAnimation(TranslateTransform.YProperty, null);
            PreviewCard.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (!show)
                return;

            var fade = new DoubleAnimation
            {
                From = 0,
                To = 1,
                Duration = TimeSpan.FromMilliseconds(180),
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            };
            PreviewCard.BeginAnimation(OpacityProperty, fade);
            if (PreviewCard.RenderTransform is TranslateTransform offset)
            {
                var rise = new DoubleAnimation
                {
                    From = 8,
                    To = 0,
                    Duration = TimeSpan.FromMilliseconds(220),
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
                };
                offset.BeginAnimation(TranslateTransform.YProperty, rise);
            }
        }

        private void Nav_Loaded(object sender, RoutedEventArgs e)
        {
            if (sender is RadioButton item && item.IsChecked == true)
                Nav_Checked(sender, e);
        }

        private void TitleBar_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }
            if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
                DragMove();
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void Maximize_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized
                ? WindowState.Normal
                : WindowState.Maximized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        internal sealed class PreviewItem
        {
            public PreviewItem(
                string label,
                string text,
                string labelForeground,
                string textForeground,
                string background,
                string comment,
                string commentForeground,
                string shadowColor,
                double trailingGap,
                CandidateStyle style,
                Func<string, FontFamily> fontResolver,
                double scale = 1)
            {
                Label = label;
                Text = text;
                Comment = comment;
                LabelForeground = Brush(labelForeground);
                Foreground = Brush(textForeground);
                Background = Brush(background);
                CommentForeground = Brush(commentForeground);
                // Weasel's font_point is a point size. WPF FontSize is DIPs,
                // so convert both label and candidate sizes at 96 DPI.
                scale = Math.Max(0.1, scale);
                FontSize = Math.Max(8, style.FontPoint * 96.0 / 72.0 * scale);
                LabelFontSize = Math.Max(8, style.LabelFontPoint * 96.0 / 72.0 * scale);
                FontFamily = fontResolver(style.FontFace);
                LabelFontFamily = fontResolver(style.LabelFontFace);
                CommentFontFamily = fontResolver(style.CommentFontFace);
                LabelMargin = new Thickness(
                    0,
                    0,
                    Math.Max(style.HiliteSpacing, style.HilitePadding) * scale,
                    0);
                Margin = new Thickness(0, 0, trailingGap, 0);
                CommentFontSize = Math.Max(8, style.CommentFontPoint * 96.0 / 72.0 * scale);
                CommentMargin = new Thickness(
                    string.IsNullOrEmpty(comment) ? 0 : Math.Max(style.HiliteSpacing, 0) * scale,
                    style.AlignType == "bottom" ? 2 * scale : 0,
                    0,
                    0);
                Padding = new Thickness(
                    style.HilitePadding * scale,
                    style.HilitePadding * scale,
                    style.HilitePadding * scale,
                    style.HilitePadding * scale);
                CornerRadius = new CornerRadius(style.CornerRadius * scale);
                Effect = BuildShadow(style, shadowColor);
                if (Effect != null)
                {
                    Effect.BlurRadius = Math.Max(0.5, style.ShadowRadius * scale);
                    Effect.ShadowDepth = Math.Sqrt(
                        style.ShadowOffsetX * style.ShadowOffsetX +
                        style.ShadowOffsetY * style.ShadowOffsetY) * scale;
                }
            }

            public string Label { get; }
            public string Text { get; }
            public string Comment { get; }
            public Brush LabelForeground { get; }
            public Brush Foreground { get; }
            public Brush Background { get; }
            public Brush CommentForeground { get; }
            public double FontSize { get; }
            public double LabelFontSize { get; }
            public double CommentFontSize { get; }
            public FontFamily FontFamily { get; }
            public FontFamily LabelFontFamily { get; }
            public FontFamily CommentFontFamily { get; }
            public Thickness Margin { get; }
            public Thickness LabelMargin { get; }
            public Thickness CommentMargin { get; }
            public Thickness Padding { get; }
            public CornerRadius CornerRadius { get; }
            public DropShadowEffect? Effect { get; }

        }

        private sealed class MemoryItem
        {
            public MemoryItem(string id, string text, string capturedAt, bool isPinned)
            {
                Id = id;
                Text = text;
                CapturedAt = capturedAt;
                PinLabel = isPinned ? "取消置顶" : "置顶";
            }

            public string Id { get; }
            public string Text { get; }
            public string CapturedAt { get; }
            public string PinLabel { get; }
        }

    }
}
