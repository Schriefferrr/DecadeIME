using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;

namespace WinImeNext.Settings
{
    public partial class MaintenanceWindow : Window, IDisposable
    {
        private readonly bool _uninstall;
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private bool _running;

        public MaintenanceWindow(bool uninstall)
        {
            InitializeComponent();
            _uninstall = uninstall;
            TitleText.Text = uninstall ? "卸载十年输入法" : "安装十年输入法";
            SubtitleText.Text = uninstall
                ? "移除输入法、字体和自有配置"
                : "离线安装，无需保持联网";
            RemoveUserDataBox.Visibility = uninstall ? Visibility.Visible : Visibility.Collapsed;
            StageText.Text = "准备中";
            Loaded += OnLoaded;
        }

        private async void OnLoaded(object sender, RoutedEventArgs e)
        {
            _running = true;
            var packageDirectory = AppContext.BaseDirectory.TrimEnd(
                System.IO.Path.DirectorySeparatorChar);
            var service = new MaintenanceService(
                packageDirectory,
                progress => Dispatcher.Invoke(() =>
                {
                    StageText.Text = progress.Message;
                    PercentText.Text = progress.Percent + "%";
                    ProgressFill.Width = Math.Max(0,
                        (ActualWidth - 64) * progress.Percent / 100.0);
                    AppendLog(progress.Message);
                }),
                message => Dispatcher.BeginInvoke(new Action(() => AppendLog(message))));
            var removeUserData = RemoveUserDataBox.IsChecked == true;
            try
            {
                if (_uninstall)
                    await service.UninstallAsync(
                        removeUserData, _cancellation.Token);
                else
                    await service.InstallAsync(_cancellation.Token);
                CancelButton.Visibility = Visibility.Collapsed;
                CloseButton.Visibility = Visibility.Visible;
                RemoveUserDataBox.Visibility = Visibility.Collapsed;
                if (_uninstall)
                {
                    StageText.Text = "卸载完成";
                    SubtitleText.Text = "程序、字体与自有注册信息已清理";
                    AppendLog(removeUserData
                        ? "已完成。Rime 用户词库、配置和剪切板内容已一并删除。"
                        : "已完成。未勾选删除的 Rime 用户词库、配置和剪切板内容仍然保留。");
                }
                else
                {
                    StageText.Text = "安装完成";
                    SubtitleText.Text = "十年输入法已经可以使用";
                    AppendLog("安装和部署已完成。");
                }
            }
            catch (OperationCanceledException)
            {
                StageText.Text = "操作已取消";
                AppendLog("已停止后续步骤。");
                CancelButton.Visibility = Visibility.Collapsed;
                CloseButton.Visibility = Visibility.Visible;
            }
            catch (Exception ex)
            {
                StageText.Text = "操作未完成";
                SubtitleText.Text = "请查看下方信息";
                AppendLog("错误：" + ex.Message);
                CancelButton.Visibility = Visibility.Collapsed;
                CloseButton.Visibility = Visibility.Visible;
            }
            finally
            {
                _running = false;
            }
        }

        private void AppendLog(string message)
        {
            LogText.Text += (LogText.Text.Length == 0 ? string.Empty : Environment.NewLine) + message;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            if (_running)
            {
                StageText.Text = "正在停止…";
                CancelButton.IsEnabled = false;
                _cancellation.Cancel();
                return;
            }
            Close();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            if (_running)
            {
                _cancellation.Cancel();
                return;
            }
            Close();
        }

        public void Dispose()
        {
            _cancellation.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
