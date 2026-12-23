using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using WinImeNext.Settings.Core;

namespace WinImeNext.Settings
{
    internal static class BundledAssetInstaller
    {
        private static readonly (string FileName, string RegistryName)[] Fonts =
        {
            ("MaShanZheng-Regular.ttf", "Ma Shan Zheng (TrueType)"),
            ("ZCOOLKuaiLe-Regular.ttf", "ZCOOL KuaiLe (TrueType)"),
            ("ZCOOLXiaoWei-Regular.ttf", "ZCOOL XiaoWei (TrueType)")
        };

        public static void InstallForCurrentUser()
        {
            try
            {
                InstallFonts();
                InstallRimeBranding();
            }
            catch (Exception ex) when (
                ex is IOException || ex is UnauthorizedAccessException ||
                ex is System.Security.SecurityException || ex is ExternalException)
            {
                WriteLog("Asset installation skipped: " + ex.Message);
            }
        }

        public static void EnsureFontsAvailable()
        {
            try
            {
                InstallFonts();
            }
            catch (Exception ex) when (
                ex is IOException || ex is UnauthorizedAccessException ||
                ex is System.Security.SecurityException || ex is ExternalException)
            {
                WriteLog("Font registration skipped: " + ex.Message);
            }
        }

        public static void InstallFonts()
        {
            var fontDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "Windows", "Fonts");
            Directory.CreateDirectory(fontDirectory);
            using var fontsKey = Registry.CurrentUser.CreateSubKey(
                @"Software\Microsoft\Windows NT\CurrentVersion\Fonts");
            foreach (var font in Fonts)
            {
                var destination = Path.Combine(fontDirectory, font.FileName);
                var source = ApplicationResource.GetStream("Assets/Fonts/" + font.FileName);
                if (!File.Exists(destination) || new FileInfo(destination).Length != source.Length)
                {
                    using var output = File.Create(destination);
                    source.CopyTo(output);
                }
                source.Dispose();
                var current = fontsKey?.GetValue(font.RegistryName) as string;
                if (!string.Equals(current, destination, StringComparison.OrdinalIgnoreCase))
                    fontsKey?.SetValue(font.RegistryName, destination, RegistryValueKind.String);
                var loaded = AddFontResourceEx(destination, 0, IntPtr.Zero);
                if (loaded == 0)
                    throw new IOException("Could not register font: " + destination);
            }
            SendMessageTimeout(
                new IntPtr(0xFFFF), 0x001D, IntPtr.Zero, IntPtr.Zero,
                0x0002, 1000, out _);
        }

        private static void InstallRimeBranding()
        {
            var rimeDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Rime");
            Directory.CreateDirectory(rimeDirectory);
            var iconPath = Path.Combine(rimeDirectory, "ten-years.ico");
            using (var icon = ApplicationResource.GetStream("Assets/ten-years.ico"))
            using (var output = File.Create(iconPath))
                icon.CopyTo(output);
            var trayIconPath = Path.Combine(rimeDirectory, "ten-years-tray.ico");
            using (var icon = ApplicationResource.GetStream("Assets/ten-years-tray.ico"))
            using (var output = File.Create(trayIconPath))
                icon.CopyTo(output);
            foreach (var fileName in new[] { "mode-zh.ico", "mode-en.ico" })
            {
                var modeIconPath = Path.Combine(rimeDirectory, fileName);
                using var icon = ApplicationResource.GetStream("Assets/" + fileName);
                using var output = File.Create(modeIconPath);
                icon.CopyTo(output);
            }

            var defaultCustom = Path.Combine(rimeDirectory, "default.custom.yaml");
            var schemaIds = new List<string> { "rime_ice" };
            if (File.Exists(defaultCustom))
            {
                foreach (var id in RimeSchemaPreferences.ReadEnabled(
                    File.ReadAllText(defaultCustom, Encoding.UTF8)))
                {
                    if (!schemaIds.Exists(existingId =>
                            existingId.Equals(id, StringComparison.OrdinalIgnoreCase)) &&
                        File.Exists(Path.Combine(rimeDirectory, id + ".schema.yaml")))
                        schemaIds.Add(id);
                }
            }
            foreach (var id in schemaIds)
            {
                var customPath = Path.Combine(rimeDirectory, id + ".custom.yaml");
                var existing = File.Exists(customPath)
                    ? File.ReadAllText(customPath, Encoding.UTF8)
                    : null;
                var updated = RimeSchemaBranding.UpsertModeBridge(existing);
                if (File.Exists(customPath) && updated != existing &&
                    !File.Exists(customPath + ".before-decade-ime.bak"))
                    File.Copy(customPath, customPath + ".before-decade-ime.bak");
                File.WriteAllText(customPath, updated, new UTF8Encoding(false));
            }

            var luaDirectory = Path.Combine(rimeDirectory, "lua");
            Directory.CreateDirectory(luaDirectory);
            var luaPath = Path.Combine(luaDirectory, RimeModeBridge.ScriptFileName);
            var currentLua = File.Exists(luaPath) ? File.ReadAllText(luaPath, Encoding.UTF8) : null;
            var updatedLua = RimeModeBridge.Upsert(currentLua);
            if (updatedLua != currentLua)
                File.WriteAllText(luaPath, updatedLua, new UTF8Encoding(false));

            RimeEnglishGloss.Install(rimeDirectory);
        }

        private static void WriteLog(string message)
        {
            try
            {
                var directory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DecadeIME");
                Directory.CreateDirectory(directory);
                File.AppendAllText(
                    Path.Combine(directory, "asset-install.log"),
                    DateTimeOffset.Now.ToString("O") + " " + message + Environment.NewLine,
                    new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int AddFontResourceEx(string name, uint flags, IntPtr reserved);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr window, uint message, IntPtr wParam, IntPtr lParam,
            uint flags, uint timeout, out IntPtr result);
    }

    internal static class ApplicationResource
    {
        public static Stream GetStream(string path)
        {
            var resource = System.Windows.Application.GetResourceStream(
                new Uri("pack://application:,,,/" + path, UriKind.Absolute));
            if (resource == null)
                throw new FileNotFoundException("Embedded resource not found: " + path);
            return resource.Stream;
        }
    }
}
