using System;
using System.Windows;
using System.Windows.Threading;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings
{
    internal sealed class ClipboardMemoryWatcher : IDisposable
    {
        private readonly ClipboardMemoryStore _store;
        private readonly Action _changed;
        private readonly DispatcherTimer _timer;
        private string? _lastText;
        private bool _disposed;

        public ClipboardMemoryWatcher(ClipboardMemoryStore store, Action changed)
        {
            _store = store;
            _changed = changed;
            _lastText = TryReadText();
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(700)
            };
            _timer.Tick += OnTimerTick;
            _timer.Start();
        }

        private void OnTimerTick(object? sender, EventArgs e)
        {
            if (_disposed)
                return;
            var text = TryReadText();
            if (string.IsNullOrWhiteSpace(text) || string.Equals(text, _lastText, StringComparison.Ordinal))
                return;
            _lastText = text;
            if (_store.Capture(text))
                _changed();
        }

        private static string? TryReadText()
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch
            {
                return null;
            }
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
        }
    }
}
