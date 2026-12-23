using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace WinImeNext.Settings
{
    /// <summary>
    /// Starts the bundled, tray-less offline translator as a background
    /// process. The worker owns a single-instance mutex, so repeated input
    /// method sessions cannot create duplicate model instances.
    /// </summary>
    internal static class TranslatorWorkerLauncher
    {
        public static void EnsureStarted()
        {
            try
            {
                var appDirectory = AppContext.BaseDirectory;
                var translatorDirectory = Path.Combine(appDirectory, "translator");
                if (!File.Exists(Path.Combine(translatorDirectory, "runtime", "pythonw.exe")))
                {
                    translatorDirectory = Path.Combine(
                        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "DecadeIME", "translator");
                }
                var runtime = Path.Combine(translatorDirectory, "runtime");
                var python = Path.Combine(runtime, "pythonw.exe");
                var script = Path.Combine(translatorDirectory, "offline_translator.py");
                var model = Path.Combine(translatorDirectory, "model");
                var state = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Rime");
                if (!File.Exists(python) || !File.Exists(script) || !Directory.Exists(model))
                    return;
                Directory.CreateDirectory(state);
                var status = Path.Combine(state, "decade-en-worker.txt");
                if (IsRunning(status))
                    return;
                var start = new ProcessStartInfo(python)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WindowStyle = ProcessWindowStyle.Hidden,
                    WorkingDirectory = Path.GetDirectoryName(script)!
                };
                start.ArgumentList.Add("-B");
                start.ArgumentList.Add("-S");
                start.ArgumentList.Add(script);
                start.ArgumentList.Add("--runtime-dir");
                start.ArgumentList.Add(runtime);
                start.ArgumentList.Add("--model-dir");
                start.ArgumentList.Add(model);
                start.ArgumentList.Add("--state-dir");
                start.ArgumentList.Add(state);
                start.ArgumentList.Add("--threads");
                start.ArgumentList.Add("4");
                Process.Start(start);
            }
            catch
            {
                // The input method keeps using the static glossary if the
                // optional model runtime is missing or cannot be started.
            }
        }

        private static bool IsRunning(string statusPath)
        {
            try
            {
                if (!File.Exists(statusPath))
                    return false;
                var text = File.ReadAllText(statusPath).Trim();
                if (!text.StartsWith("ready\t", StringComparison.Ordinal))
                    return false;
                foreach (var field in text.Split('\t'))
                {
                    if (!field.StartsWith("pid=", StringComparison.Ordinal) ||
                        !int.TryParse(field.AsSpan(4), out var pid))
                        continue;
                    using var process = Process.GetProcessById(pid);
                    return !process.HasExited;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }
    }
}
