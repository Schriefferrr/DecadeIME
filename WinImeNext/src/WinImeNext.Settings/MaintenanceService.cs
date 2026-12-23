using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings
{
    internal sealed class MaintenanceProgress
    {
        public MaintenanceProgress(string message, int percent)
        {
            Message = message;
            Percent = percent;
        }
        public string Message { get; }
        public int Percent { get; }
    }

    internal sealed class MaintenanceService
    {
        private const string FontRegistryPath =
            @"Software\Microsoft\Windows NT\CurrentVersion\Fonts";
        private readonly string _packageDirectory;
        private readonly string _appDirectory;
        private readonly string _desktopEntry;
        private readonly string _rimeDirectory;
        private readonly string _programDataDirectory;
        private readonly string _localFontDirectory;
        private readonly string _settingsDirectory;
        private readonly Action<MaintenanceProgress> _progress;
        private readonly Action<string> _log;
        private readonly string[] _fontFiles =
        {
            "MaShanZheng-Regular.ttf",
            "ZCOOLKuaiLe-Regular.ttf",
            "ZCOOLXiaoWei-Regular.ttf"
        };
        private readonly string[] _fontRegistryNames =
        {
            "Ma Shan Zheng (TrueType)",
            "ZCOOL KuaiLe (TrueType)",
            "ZCOOL XiaoWei (TrueType)"
        };
        private static readonly string[] OwnedSchemaIds =
        {
            "rime_ice", "wubi86", "wubi_pinyin", "wubi_trad",
            "double_pinyin", "double_pinyin_abc", "double_pinyin_mspy",
            "double_pinyin_sogou", "double_pinyin_flypy",
            "double_pinyin_ziguang", "double_pinyin_jiajia", "t9",
            "pinyin_simp"
        };
        private static readonly string[] OwnedSchemaSuffixes =
        {
            ".schema.yaml", ".dict.yaml", ".prism.bin",
            ".table.bin", ".reverse.bin", ".custom.yaml"
        };
        private static readonly string[] BundledSchemaIds =
        {
            "rime_ice", "wubi86", "wubi_pinyin", "wubi_trad",
            "double_pinyin", "double_pinyin_flypy", "double_pinyin_jiajia",
            "double_pinyin_sogou", "double_pinyin_mspy",
            "double_pinyin_abc", "double_pinyin_ziguang", "t9"
        };
        private static readonly string[] RequiredIcons =
        {
            "ten-years.ico", "ten-years-tray.ico", "mode-zh.ico", "mode-en.ico"
        };
        private static readonly string[] RequiredLuaFiles =
        {
            "decade_mode_bridge.lua", "decade_en_gloss.lua",
            "decade_en_gloss_data.lua", "decade_en_commit.lua",
            "decade_en_phrases.lua", "decade_en_phrases.tsv",
            "decade_en_gloss.tsv"
        };
        private static readonly string[] RequiredConfigFiles =
        {
            "weasel.custom.yaml", "ten-years.ico", "ten-years-tray.ico",
            "mode-zh.ico", "mode-en.ico", "decade_mode_bridge.lua",
            "decade_en_gloss.lua", "decade_en_gloss_data.lua",
            "decade_en_commit.lua", "decade_en_phrases.lua",
            "decade_en_phrases.tsv", "decade_en_gloss.tsv"
        };
        private static readonly string[] OwnedRimeFiles =
        {
            "lua\\decade_mode_bridge.lua", "lua\\decade_en_gloss.lua",
            "lua\\decade_en_gloss_data.lua", "lua\\decade_en_commit.lua",
            "lua\\decade_en_phrases.lua", "lua\\decade_en_phrases.tsv",
            "lua\\decade_en_gloss.tsv", "ten-years.ico", "ten-years-tray.ico",
            "mode-zh.ico", "mode-en.ico", "decade-ime-schema.txt",
            "decade-ime-mode-state.txt", "decade-en-queue.tsv",
            "decade-en-cache.tsv", "decade-en-cache.rev", "decade-en-worker.txt"
        };

        public MaintenanceService(
            string packageDirectory,
            Action<MaintenanceProgress> progress,
            Action<string> log)
        {
            _packageDirectory = Path.GetFullPath(packageDirectory);
            _appDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "DecadeIME");
            _desktopEntry = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "十年输入法.exe");
            _rimeDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Rime");
            _programDataDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                "DecadeIME");
            _localFontDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Windows", "Fonts");
            _settingsDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "WinImeNext");
            _progress = progress;
            _log = log;
        }

        internal static IReadOnlyList<string> CleanupTargets(
            string rimeDirectory,
            string settingsDirectory)
        {
            var targets = new List<string>();
            if (Directory.Exists(rimeDirectory))
            {
                targets.AddRange(Directory.EnumerateFiles(
                    rimeDirectory, "*", SearchOption.AllDirectories));
                targets.AddRange(Directory.EnumerateDirectories(
                    rimeDirectory, "*", SearchOption.AllDirectories)
                    .OrderByDescending(path => path.Length));
            }
            var locationPath = Path.Combine(settingsDirectory, "clipboard-memory-location.dat");
            if (File.Exists(locationPath))
            {
                try
                {
                    var configured = File.ReadAllText(locationPath, Encoding.UTF8).Trim();
                    var settingsRoot = Path.GetFullPath(settingsDirectory)
                        .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (!string.IsNullOrWhiteSpace(configured))
                    {
                        var full = Path.GetFullPath(configured);
                        if (!full.StartsWith(settingsRoot, StringComparison.OrdinalIgnoreCase))
                            targets.Add(Path.Combine(full, "clipboard-memory.dat"));
                    }
                }
                catch (Exception ex) when (
                    ex is IOException || ex is UnauthorizedAccessException ||
                    ex is ArgumentException || ex is NotSupportedException)
                {
                }
            }
            if (Directory.Exists(settingsDirectory))
            {
                targets.AddRange(Directory.EnumerateFiles(
                    settingsDirectory, "*", SearchOption.AllDirectories));
                targets.AddRange(Directory.EnumerateDirectories(
                    settingsDirectory, "*", SearchOption.AllDirectories)
                    .OrderByDescending(path => path.Length));
            }
            return targets.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        }

        public static bool IsAdministrator()
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(
                System.Security.Principal.WindowsBuiltInRole.Administrator);
        }

        public async Task InstallAsync(CancellationToken cancellationToken)
        {
            await Task.Run(() => Install(cancellationToken), cancellationToken);
        }

        public async Task UninstallAsync(
            bool removeUserData,
            CancellationToken cancellationToken)
        {
            await Task.Run(() => Uninstall(removeUserData, cancellationToken), cancellationToken);
        }

        private void Install(CancellationToken token)
        {
            EnsureAdmin();
            var installer = RequireFile(
                Path.Combine(_packageDirectory, "dependencies", "weasel-0.18.0.0-installer.exe"));
            var rimeIce = RequireFile(
                Path.Combine(_packageDirectory, "dependencies", "rime-ice-full.zip"));
            var wubi = RequireFile(
                Path.Combine(_packageDirectory, "dependencies", "rime-wubi.zip"));
            var pinyinSimp = RequireFile(
                Path.Combine(_packageDirectory, "dependencies", "rime-pinyin-simp.zip"));
            var app = RequireFile(Path.Combine(_packageDirectory, "十年输入法.exe"));
            RequireFile(Path.Combine(_packageDirectory, "config", "weasel.custom.yaml"));
            foreach (var name in RequiredConfigFiles)
                RequireFile(Path.Combine(_packageDirectory, "config", name));
            Report("正在检查安装包", 4);
            VerifyManifest();

            // The installer cannot replace a running server. Stop it before
            // handing control to the official installer.
            StopProcess("WeaselServer");
            Report("正在安装小狼毫运行环境", 12);
            // Always let the official installer refresh its files. This also
            // restores an untouched WeaselServer.exe when upgrading older builds.
            RunAndWait(installer, "/S", 240000, "小狼毫安装程序");
            token.ThrowIfCancellationRequested();

            Report("正在配置输入法", 28);
            var installRoot = WeaselLocator.FindLatestInstallRoot();
            if (string.IsNullOrWhiteSpace(installRoot))
                throw new InvalidOperationException("没有找到小狼毫安装目录。");
            var deployer = Path.Combine(installRoot!, "WeaselDeployer.exe");
            var server = Path.Combine(installRoot!, "WeaselServer.exe");
            RequireFile(deployer);
            WeaselLocator.RepairCurrentUserRoot(installRoot);
            StopProcess("WeaselServer");
            Directory.CreateDirectory(_programDataDirectory);
            CopyFile(
                Path.Combine(_packageDirectory, "config", "ten-years.ico"),
                Path.Combine(_programDataDirectory, "ten-years.ico"));
            BrandLanguageProfiles(Path.Combine(_programDataDirectory, "ten-years.ico"));
            InstallFonts();

            Directory.CreateDirectory(_rimeDirectory);
            Report("正在加入拼音、双拼与五笔方案", 42);
            // Older builds mistook the archives' directory-only entries for
            // rootless ZIPs and left their repository folders one level too
            // deep. Remove those generated duplicates before installing the
            // schemas at the Rime root.
            RemoveDirectory(Path.Combine(_rimeDirectory, "rime-wubi-master"));
            RemoveDirectory(Path.Combine(_rimeDirectory, "rime-pinyin-simp-master"));
            ExtractArchive(rimeIce, _rimeDirectory, false);
            ExtractArchive(wubi, _rimeDirectory, false);
            ExtractArchive(pinyinSimp, _rimeDirectory, false);
            InstallRimeFiles();
            ConfigureSchemaList();
            token.ThrowIfCancellationRequested();

            Report("正在生成输入法词库", 62);
            RunAndWait(deployer, "/deploy", 900000, "Rime 部署");
            StartWeaselServer(server);
            WeaselNotificationSuppressor.SuppressForCurrentUser();

            Report("正在安装十年输入法", 80);
            StopOwnedProcesses();
            Directory.CreateDirectory(_appDirectory);
            CopyFile(app, Path.Combine(_appDirectory, "十年输入法.exe"));
            CopyFile(app, _desktopEntry);
            var translator = Path.Combine(_appDirectory, "translator");
            if (Directory.Exists(translator))
                Directory.Delete(translator, true);
            CopyDirectory(Path.Combine(_packageDirectory, "translator"), translator);
            RemoveBytecode(translator);
            SetModeOverlayStartup();
            Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(_appDirectory, "十年输入法.exe"),
                Arguments = "--mode-overlay",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });
            token.ThrowIfCancellationRequested();
            Report("安装完成", 100);
        }

        private void Uninstall(bool removeUserData, CancellationToken token)
        {
            EnsureAdmin();
            Report("正在停止输入法服务", 8);
            StopOwnedProcesses();
            StopProcess("WeaselServer");
            var root = WeaselLocator.FindLatestInstallRoot();
            if (!string.IsNullOrWhiteSpace(root))
            {
                var uninstaller = Path.Combine(root!, "uninstall.exe");
                if (File.Exists(uninstaller))
                    RunAndWait(uninstaller, "/S", 240000, "小狼毫卸载程序");
            }
            token.ThrowIfCancellationRequested();

            Report("正在清理程序与字体", 40);
            RemoveFile(_desktopEntry);
            RemoveDirectory(_appDirectory);
            RemoveDirectory(_programDataDirectory);
            RemoveFonts();
            RemoveOwnedRegistry();

            Report("正在清理输入法配置", 68);
            RemoveDirectory(Path.Combine(_rimeDirectory, "build"));
            foreach (var id in OwnedSchemaIds)
                foreach (var suffix in OwnedSchemaSuffixes)
                    RemoveFile(Path.Combine(_rimeDirectory, id + suffix));
            foreach (var file in new[]
                     {
                         "lua\\decade_mode_bridge.lua", "lua\\decade_en_gloss.lua",
                         "lua\\decade_en_gloss_data.lua", "lua\\decade_en_commit.lua",
                         "lua\\decade_en_phrases.lua", "lua\\decade_en_phrases.tsv",
                         "lua\\decade_en_gloss.tsv", "ten-years.ico", "ten-years-tray.ico",
                         "mode-zh.ico", "mode-en.ico", "decade-ime-schema.txt",
                         "decade-ime-mode-state.txt", "decade-en-queue.tsv",
                         "decade-en-cache.tsv", "decade-en-cache.rev", "decade-en-worker.txt"
                     })
                RemoveFile(Path.Combine(_rimeDirectory, file));
            if (removeUserData)
            {
                // Capture the custom clipboard path before deleting the
                // settings file that records it.
                var targets = CleanupTargets(_rimeDirectory, _settingsDirectory);
                foreach (var target in targets)
                {
                    if (Directory.Exists(target))
                        RemoveDirectory(target);
                    else
                        RemoveFile(target);
                }
            }
            token.ThrowIfCancellationRequested();
            Report("卸载完成", 100);
        }

        private static void EnsureAdmin()
        {
            if (!IsAdministrator())
                throw new UnauthorizedAccessException("此操作需要管理员权限。");
        }

        private void VerifyManifest()
        {
            var path = RequireFile(Path.Combine(_packageDirectory, "release-manifest.json"));
            var manifest = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path, Encoding.UTF8));
            VerifyHash(
                Path.Combine(_packageDirectory, "dependencies", "weasel-0.18.0.0-installer.exe"),
                manifest.RootElement.GetProperty("weaselInstallerSha256").GetString());
            VerifyHash(
                Path.Combine(_packageDirectory, "dependencies", "rime-ice-full.zip"),
                manifest.RootElement.GetProperty("rimeIceArchiveSha256").GetString());
            VerifyHash(
                Path.Combine(_packageDirectory, "dependencies", "rime-wubi.zip"),
                manifest.RootElement.GetProperty("rimeWubiArchiveSha256").GetString());
            VerifyHash(
                Path.Combine(_packageDirectory, "dependencies", "rime-pinyin-simp.zip"),
                manifest.RootElement.GetProperty("rimePinyinSimpArchiveSha256").GetString());
            VerifyHash(
                Path.Combine(_packageDirectory, "十年输入法.exe"),
                manifest.RootElement.GetProperty("applicationSha256").GetString());
        }

        private static void VerifyHash(string path, string? expected)
        {
            if (string.IsNullOrWhiteSpace(expected))
                throw new InvalidDataException("发布清单缺少哈希：" + Path.GetFileName(path));
            using var stream = File.OpenRead(path);
            var actual = Convert.ToHexString(SHA256.HashData(stream));
            if (!actual.Equals(expected, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("文件完整性校验失败：" + Path.GetFileName(path));
        }

        private void InstallRimeFiles()
        {
            var config = Path.Combine(_packageDirectory, "config");
            foreach (var name in RequiredIcons)
                CopyFile(Path.Combine(config, name), Path.Combine(_rimeDirectory, name));
            var lua = Path.Combine(_rimeDirectory, "lua");
            Directory.CreateDirectory(lua);
            foreach (var name in RequiredLuaFiles)
                CopyFile(Path.Combine(config, name), Path.Combine(lua, name));
            var weaselCustom = Path.Combine(_rimeDirectory, "weasel.custom.yaml");
            var template = File.ReadAllText(
                Path.Combine(config, "weasel.custom.yaml"), Encoding.UTF8);
            if (!File.Exists(weaselCustom))
            {
                File.WriteAllText(weaselCustom, template, new UTF8Encoding(false));
            }
            else
            {
                var current = File.ReadAllText(weaselCustom, Encoding.UTF8);
                if (!current.Contains("Generated by WinImeNext Settings", StringComparison.Ordinal) &&
                    !current.Contains("Generated by DecadeIme Settings", StringComparison.Ordinal) &&
                    !current.Contains("Generated by 十年输入法", StringComparison.Ordinal))
                {
                    if (!File.Exists(weaselCustom + ".before-decade-ime.bak"))
                        File.Copy(weaselCustom, weaselCustom + ".before-decade-ime.bak");
                    File.WriteAllText(weaselCustom, template, new UTF8Encoding(false));
                }
            }
            var defaultPath = RimeSchemaPreferences.DefaultCustomPath(_rimeDirectory);
            var existing = File.Exists(defaultPath)
                ? File.ReadAllText(defaultPath, Encoding.UTF8)
                : null;
            var enabled = RimeSchemaPreferences.ReadEnabled(existing ?? string.Empty);
            var discovered = RimeSchemaCatalog.Discover(_rimeDirectory)
                .Where(schema => File.Exists(Path.Combine(
                    _rimeDirectory, schema.Id + ".schema.yaml")))
                .ToList();
            var selected = RimeSchemaPreferences.LoadSelected(_rimeDirectory, discovered);
            selected ??= "rime_ice";
            var preferred = RimeSchemaPreferences.PreferredOrder(
                BundledSchemaIds.Concat(
                    RimeSchemaPreferences.FindAdditionalSchemas(discovered)));
            var merged = RimeSchemaPreferences.BuildInstallList(
                selected,
                enabled,
                discovered.Select(schema => schema.Id),
                preferred);
            RimeSchemaPreferences.SaveInstallList(_rimeDirectory, selected, merged);
            var style = new WeaselConfigStore(_rimeDirectory).Load() ?? new CandidateStyle();
            foreach (var id in merged)
            {
                var custom = Path.Combine(_rimeDirectory, id + ".custom.yaml");
                var original = File.Exists(custom) ? File.ReadAllText(custom, Encoding.UTF8) : null;
                var updated = RimePreferences.Upsert(original, style);
                if (File.Exists(custom) && updated != original &&
                    !File.Exists(custom + ".before-decade-ime.bak"))
                    File.Copy(custom, custom + ".before-decade-ime.bak");
                File.WriteAllText(custom, updated, new UTF8Encoding(false));
            }
        }

        private void ConfigureSchemaList()
        {
            var path = RimeSchemaPreferences.DefaultCustomPath(_rimeDirectory);
            if (!File.Exists(path))
                return;
            var text = File.ReadAllText(path, Encoding.UTF8);
            var enabled = RimeSchemaPreferences.ReadEnabled(text);
            if (enabled.Count == 0)
                RimeSchemaPreferences.Save(_rimeDirectory, "rime_ice", BundledSchemaIds);
            var full = RimeSchemaCatalog.Discover(_rimeDirectory);
            foreach (var schema in full.Where(schema =>
                         schema.Group == "五笔" || schema.Group == "双拼"))
            {
                var custom = Path.Combine(_rimeDirectory, schema.Id + ".custom.yaml");
                var original = File.Exists(custom) ? File.ReadAllText(custom, Encoding.UTF8) : null;
                var updated = RimePreferences.Upsert(
                    original,
                    new WeaselConfigStore(_rimeDirectory).Load() ?? new CandidateStyle());
                if (File.Exists(custom) && updated != original &&
                    !File.Exists(custom + ".before-decade-ime.bak"))
                    File.Copy(custom, custom + ".before-decade-ime.bak");
                File.WriteAllText(custom, updated, new UTF8Encoding(false));
            }
        }

        private void InstallFonts()
        {
            Directory.CreateDirectory(_localFontDirectory);
            using var key = Registry.CurrentUser.CreateSubKey(FontRegistryPath);
            for (var i = 0; i < _fontFiles.Length; i++)
            {
                var source = RequireFile(
                    Path.Combine(_packageDirectory, "fonts", _fontFiles[i]));
                var destination = Path.Combine(_localFontDirectory, _fontFiles[i]);
                if (!File.Exists(destination) ||
                    new FileInfo(destination).Length != new FileInfo(source).Length)
                {
                    RemoveFont(destination);
                    File.Copy(source, destination, true);
                }
                key?.SetValue(_fontRegistryNames[i], destination, RegistryValueKind.String);
                if (NativeFont.AddFontResourceEx(destination, 0, IntPtr.Zero) == 0)
                    _log("字体加载失败：" + _fontFiles[i]);
            }
            NativeFont.SendMessageTimeout(
                new IntPtr(0xFFFF), 0x001D, IntPtr.Zero, IntPtr.Zero, 2, 1000, out _);
        }

        private void RemoveFonts()
        {
            using var key = Registry.CurrentUser.OpenSubKey(FontRegistryPath, true);
            for (var i = 0; i < _fontFiles.Length; i++)
            {
                var path = Path.Combine(_localFontDirectory, _fontFiles[i]);
                RemoveFont(path);
                key?.DeleteValue(_fontRegistryNames[i], false);
                RemoveFile(path);
            }
        }

        private static void RemoveFont(string path) =>
            _ = NativeFont.RemoveFontResourceEx(path, 0, IntPtr.Zero);

        private static void BrandLanguageProfiles(string iconPath)
        {
            const string tipPath =
                @"SOFTWARE\Microsoft\CTF\TIP\{A3F4CDED-B1E9-41EE-9CA6-7B4D0DE6CB0A}\LanguageProfile";
            const string profileGuid = "{3D02CAB6-2B8E-4781-BA20-1C9267529467}";
            var updated = 0;
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                    using var tip = baseKey.OpenSubKey(tipPath, true);
                    if (tip == null)
                        continue;
                    foreach (var language in tip.GetSubKeyNames())
                    {
                        using var languageKey = tip.OpenSubKey(language, true);
                        using var profile = languageKey?.OpenSubKey(profileGuid, true);
                        if (profile == null)
                            continue;
                        profile.SetValue("Description", "十年输入法", RegistryValueKind.String);
                        profile.SetValue("IconFile", iconPath, RegistryValueKind.String);
                        profile.SetValue("IconIndex", 0, RegistryValueKind.DWord);
                        updated++;
                    }
                }
                catch (Exception ex) when (
                    ex is UnauthorizedAccessException || ex is System.Security.SecurityException ||
                    ex is IOException)
                {
                }
            }
            if (updated == 0)
                throw new InvalidOperationException("没有找到小狼毫已注册的语言配置。");
        }

        private static void RemoveOwnedRegistry()
        {
            using (var run = Registry.CurrentUser.OpenSubKey(
                       @"Software\Microsoft\Windows\CurrentVersion\Run", true))
                run?.DeleteValue("DecadeIME.ModeOverlay", false);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Rime\Weasel", false);
            try
            {
                var appIdRoot = Registry.CurrentUser.OpenSubKey(
                    @"Software\Classes\AppUserModelId");
                if (appIdRoot != null)
                {
                    foreach (var appId in appIdRoot.GetSubKeyNames())
                    {
                        using var app = appIdRoot.OpenSubKey(appId);
                        if (!WeaselNotificationSuppressor.IsWeaselServiceName(
                                app?.GetValue("DisplayName") as string))
                            continue;
                        Registry.CurrentUser.DeleteSubKeyTree(
                            @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\" + appId,
                            false);
                    }
                }
            }
            catch (Exception ex) when (
                ex is UnauthorizedAccessException || ex is System.Security.SecurityException ||
                ex is IOException)
            {
            }
        }

        private void SetModeOverlayStartup()
        {
            using var run = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Run");
            var command = "\"" + Path.Combine(_appDirectory, "十年输入法.exe") + "\" --mode-overlay";
            run?.SetValue("DecadeIME.ModeOverlay", command, RegistryValueKind.String);
        }

        private static void StartWeaselServer(string server)
        {
            if (!File.Exists(server))
                return;
            using var run = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
            run?.SetValue("WeaselServer", "\"" + server + "\"", RegistryValueKind.String);
            Process.Start(new ProcessStartInfo(server)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            });
        }

        private void StopOwnedProcesses()
        {
            var ownApp = Path.Combine(_appDirectory, "十年输入法.exe");
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    if (process.Id == Environment.ProcessId)
                        continue;
                    var path = process.MainModule?.FileName;
                    if (string.Equals(path, ownApp, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(path, _desktopEntry, StringComparison.OrdinalIgnoreCase) ||
                        (path != null && path.StartsWith(
                            Path.Combine(_appDirectory, "translator") + "\\",
                            StringComparison.OrdinalIgnoreCase)))
                    {
                        process.Kill(true);
                        // File replacement starts immediately after this pass.
                        // Wait until the image lock is actually released;
                        // Kill(true) returns before the target has exited.
                        process.WaitForExit(5000);
                    }
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        private static void StopProcess(string name)
        {
            foreach (var process in Process.GetProcessesByName(name))
            {
                try
                {
                    process.Kill(true);
                    process.WaitForExit(5000);
                }
                catch
                {
                }
                finally
                {
                    process.Dispose();
                }
            }
        }

        private static void RunAndWait(
            string fileName, string arguments, int timeout, string displayName)
        {
            using var process = Process.Start(new ProcessStartInfo(fileName, arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            }) ?? throw new InvalidOperationException("无法启动" + displayName + "。");
            if (!process.WaitForExit(timeout))
            {
                try { process.Kill(true); } catch { }
                throw new TimeoutException(displayName + "超时。");
            }
            if (process.ExitCode != 0)
                throw new InvalidOperationException(
                    displayName + "失败，退出码 " + process.ExitCode + "。");
        }

        private static void ExtractArchive(
            string archivePath, string destinationRoot, bool overwrite)
        {
            var root = Path.GetFullPath(destinationRoot) + Path.DirectorySeparatorChar;
            using var archive = ZipFile.OpenRead(archivePath);
            var stripRoot = FindSingleRootDirectory(archive);
            foreach (var entry in archive.Entries)
            {
                var relative = entry.FullName.Replace('/', Path.DirectorySeparatorChar);
                if (string.IsNullOrWhiteSpace(relative) ||
                    relative.StartsWith('\\'))
                    continue;
                if (stripRoot.Length > 0)
                {
                    var prefix = stripRoot + Path.DirectorySeparatorChar;
                    if (relative.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        relative = relative.Substring(prefix.Length);
                    else if (relative.TrimEnd(Path.DirectorySeparatorChar).Equals(
                                 stripRoot, StringComparison.OrdinalIgnoreCase))
                        continue;
                }
                if (relative.Length == 0)
                    continue;
                var destination = Path.GetFullPath(
                    Path.Combine(destinationRoot, relative));
                if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("压缩包包含非法路径：" + entry.FullName);
                if (entry.Name.Length == 0)
                {
                    Directory.CreateDirectory(destination);
                    continue;
                }
                if (!overwrite && File.Exists(destination))
                    continue;
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                entry.ExtractToFile(destination, overwrite);
            }
        }

        internal static string FindSingleRootDirectory(ZipArchive archive)
        {
            string? first = null;
            foreach (var entry in archive.Entries)
            {
                // Directory-only entries (e.g. "repo/" at the archive root)
                // are not files and must not make us treat the archive as
                // rootless. Only file entries determine the single root.
                if (entry.Name.Length == 0)
                    continue;
                var normalized = entry.FullName.Replace('\\', '/').Trim('/');
                if (normalized.Length == 0)
                    continue;
                var slash = normalized.IndexOf('/');
                if (slash < 0)
                    return string.Empty;
                var segment = normalized.Substring(0, slash);
                if (first == null)
                    first = segment;
                else if (!first.Equals(segment, StringComparison.OrdinalIgnoreCase))
                    return string.Empty;
            }
            return first ?? string.Empty;
        }

        private static void CopyDirectory(string source, string destination)
        {
            foreach (var file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(destination,
                    Path.GetRelativePath(source, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, true);
            }
        }

        private static void CopyFile(string source, string destination)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            var verifiedSource = RequireFile(source);
            for (var attempt = 0; ; attempt++)
            {
                try
                {
                    File.Copy(verifiedSource, destination, true);
                    return;
                }
                catch (IOException) when (attempt < 10)
                {
                    // Security scanners and shell thumbnail handlers can keep
                    // a newly replaced executable open briefly.
                    Thread.Sleep(250);
                }
            }
        }

        private static string RequireFile(string path) =>
            File.Exists(path) ? path : throw new FileNotFoundException(
                "安装包缺少文件：" + Path.GetFileName(path), path);

        private static void RemoveBytecode(string directory)
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*.pyc", SearchOption.AllDirectories))
                File.Delete(file);
            foreach (var path in Directory.EnumerateDirectories(
                         directory, "__pycache__", SearchOption.AllDirectories).ToArray())
                Directory.Delete(path, true);
        }

        private static void RemoveFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private static void RemoveDirectory(string path)
        {
            try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { }
        }

        private void Report(string message, int percent)
        {
            _log(DateTime.Now.ToString(
                "HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture) + "  " + message);
            _progress(new MaintenanceProgress(message, percent));
        }

        private static class NativeFont
        {
            [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
            public static extern int AddFontResourceEx(string name, uint flags, IntPtr reserved);
            [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
            public static extern bool RemoveFontResourceEx(string name, uint flags, IntPtr reserved);
            [DllImport("user32.dll", CharSet = CharSet.Unicode)]
            public static extern IntPtr SendMessageTimeout(
                IntPtr window, uint message, IntPtr wParam, IntPtr lParam,
                uint flags, uint timeout, out IntPtr result);
        }
    }
}
