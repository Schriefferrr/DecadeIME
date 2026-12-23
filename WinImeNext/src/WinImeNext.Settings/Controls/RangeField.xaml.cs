using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace WinImeNext.Settings.Controls
{
    public partial class RangeField : UserControl
    {
        private bool _ready;

        public RangeField()
        {
            InitializeComponent();
            _ready = true;
            SyncSlider();
        }

        public static readonly DependencyProperty LabelProperty = DependencyProperty.Register(
            nameof(Label),
            typeof(string),
            typeof(RangeField),
            new PropertyMetadata(string.Empty));

        public static readonly DependencyProperty MinimumProperty = DependencyProperty.Register(
            nameof(Minimum),
            typeof(double),
            typeof(RangeField),
            new PropertyMetadata(0d, RangePropertyChanged));

        public static readonly DependencyProperty MaximumProperty = DependencyProperty.Register(
            nameof(Maximum),
            typeof(double),
            typeof(RangeField),
            new PropertyMetadata(100d, RangePropertyChanged));

        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(double),
            typeof(RangeField),
            new FrameworkPropertyMetadata(
                0d,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                RangePropertyChanged));

        public static readonly DependencyProperty ValueSuffixProperty = DependencyProperty.Register(
            nameof(ValueSuffix),
            typeof(string),
            typeof(RangeField),
            new PropertyMetadata(string.Empty, ValuePropertyChanged));

        public event RoutedEventHandler? ValueChanged;

        public string Label
        {
            get => (string)GetValue(LabelProperty);
            set => SetValue(LabelProperty, value);
        }

        public double Minimum
        {
            get => (double)GetValue(MinimumProperty);
            set => SetValue(MinimumProperty, value);
        }

        public double Maximum
        {
            get => (double)GetValue(MaximumProperty);
            set => SetValue(MaximumProperty, value);
        }

        public double Value
        {
            get => (double)GetValue(ValueProperty);
            set => SetValue(ValueProperty, value);
        }

        public string ValueSuffix
        {
            get => (string)GetValue(ValueSuffixProperty);
            set => SetValue(ValueSuffixProperty, value);
        }

        public int IntegerValue => (int)Math.Round(Value, MidpointRounding.AwayFromZero);

        private static void RangePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RangeField field)
                field.SyncSlider();
        }

        private static void ValuePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is RangeField field)
                field.SyncValueText();
        }

        private void SyncSlider()
        {
            if (!_ready)
                return;
            RangeSlider.Minimum = Minimum;
            RangeSlider.Maximum = Maximum;
            RangeSlider.Value = Math.Max(Minimum, Math.Min(Maximum, Value));
            SyncValueText();
        }

        private void SyncValueText()
        {
            if (!_ready)
                return;
            ValueText.Text = Value.ToString("0", CultureInfo.InvariantCulture) + ValueSuffix;
        }

        private void RangeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (!_ready)
                return;
            Value = Math.Round(e.NewValue, MidpointRounding.AwayFromZero);
            SyncValueText();
            ValueChanged?.Invoke(this, new RoutedEventArgs());
        }
    }
}
