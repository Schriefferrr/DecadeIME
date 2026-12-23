using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Windows.Forms;

namespace WinImeNext.Launcher
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                string self = Assembly.GetExecutingAssembly().Location;
                bool uninstall = Path.GetFileName(self).Equals(
                    "卸载十年输入法.exe", StringComparison.OrdinalIgnoreCase);
                if (args.Length > 0 && (args[0].Equals("--uninstall", StringComparison.OrdinalIgnoreCase) ||
                                        args[0].Equals("--uninstall-ui", StringComparison.OrdinalIgnoreCase)))
                    uninstall = true;
                if (!IsAdministrator())
                {
                    var elevated = new ProcessStartInfo
                    {
                        FileName = self,
                        Arguments = uninstall ? "--uninstall" : string.Empty,
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    Process.Start(elevated);
                    return 0;
                }
                string directory = Path.GetDirectoryName(self);
                string target = FindMain(directory);
                if (target == null)
                    target = FindMain(Environment.CurrentDirectory);
                if (target == null)
                    target = FindMain(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
                if (target == null)
                {
                    MessageBox.Show(
                        "没有找到十年输入法主程序。请先把整个压缩包完整解压，再运行此入口。",
                        "十年输入法", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 3;
                }
                Process.Start(new ProcessStartInfo
                {
                    FileName = target,
                    Arguments = uninstall ? "--uninstall-ui" : "--install-ui",
                    WorkingDirectory = Path.GetDirectoryName(target),
                    UseShellExecute = true
                });
                return 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开十年输入法维护界面：\n" + ex.Message,
                    "十年输入法", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static string FindMain(string directory)
        {
            if (String.IsNullOrWhiteSpace(directory))
                return null;
            string[] relative =
            {
                "十年输入法.exe",
                "app\\十年输入法.exe",
                "十年输入法\\十年输入法.exe"
            };
            foreach (string item in relative)
            {
                string candidate = Path.Combine(directory, item);
                if (File.Exists(candidate))
                    return candidate;
            }
            return null;
        }

        private static bool IsAdministrator()
        {
            using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
            {
                return new WindowsPrincipal(identity).IsInRole(
                    WindowsBuiltInRole.Administrator);
            }
        }
    }
}
