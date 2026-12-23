using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;

namespace WinImeNext.Settings.Core
{
    public static class WeaselLocator
    {
        private const string RegistryKeyPath = @"SOFTWARE\Rime\Weasel";

        public static string? FindDeployer(
            IEnumerable<string>? roots = null,
            Func<string, string?>? readInstallRoot = null)
        {
            var reader = readInstallRoot ?? ReadInstallRoot;
            foreach (var candidateRoot in roots ?? DefaultRoots())
            {
                if (string.IsNullOrWhiteSpace(candidateRoot))
                    continue;
                var root = candidateRoot!.Trim();
                var fromRegistry = reader(root);
                if (fromRegistry != null && !string.IsNullOrWhiteSpace(fromRegistry))
                {
                    var located = FindUnderRoot(fromRegistry);
                    if (located != null)
                        return located;
                }

                var underCandidate = FindUnderRoot(root!);
                if (underCandidate != null)
                    return underCandidate;
            }
            return null;
        }

        public static string? FindLatestInstallRoot(
            IEnumerable<string>? roots = null,
            Func<string, string?>? readInstallRoot = null)
        {
            var reader = readInstallRoot ?? ReadInstallRoot;
            foreach (var candidateRoot in roots ?? DefaultRoots())
            {
                if (string.IsNullOrWhiteSpace(candidateRoot))
                    continue;
                var fromRegistry = reader(candidateRoot!.Trim());
                var located = FindRoot(fromRegistry);
                if (located != null)
                    return located;
                var underCandidate = FindRoot(candidateRoot);
                if (underCandidate != null)
                    return underCandidate;
            }
            return null;
        }

        private static string? FindUnderRoot(string root)
        {
            var direct = Path.Combine(root, "WeaselDeployer.exe");
            if (File.Exists(direct))
                return direct;
            if (!Directory.Exists(root))
                return null;
            try
            {
                return Directory.EnumerateDirectories(root, "weasel-*")
                    .OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase)
                    .Select(path => Path.Combine(path, "WeaselDeployer.exe"))
                    .FirstOrDefault(File.Exists);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        private static string? FindRoot(string? root)
        {
            if (string.IsNullOrWhiteSpace(root))
                return null;
            var direct = Path.Combine(root!, "WeaselDeployer.exe");
            if (File.Exists(direct))
                return Path.GetFullPath(root!);
            if (!Directory.Exists(root))
                return null;
            try
            {
                return Directory.EnumerateDirectories(root!, "weasel-*")
                    .OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase)
                    .Where(path => File.Exists(Path.Combine(path, "WeaselDeployer.exe")))
                    .Select(Path.GetFullPath)
                    .FirstOrDefault();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return null;
            }
        }

        public static bool RepairCurrentUserRoot(string? expectedRoot = null)
        {
            var root = expectedRoot ?? FindLatestInstallRoot();
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                return false;
            try
            {
                using var key = Registry.CurrentUser.CreateSubKey(@"Software\Rime\Weasel");
                if (key == null)
                    return false;
                var current = key.GetValue("WeaselRoot") as string;
                if (string.Equals(current, root, StringComparison.OrdinalIgnoreCase))
                    return true;
                key.SetValue("WeaselRoot", root, RegistryValueKind.String);
                return string.Equals(
                    key.GetValue("WeaselRoot") as string,
                    root,
                    StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (
                ex is UnauthorizedAccessException ||
                ex is System.Security.SecurityException ||
                ex is IOException)
            {
                return false;
            }
        }

        private static IEnumerable<string> DefaultRoots()
        {
            yield return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Rime");
            yield return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Rime");
        }

        private static string? ReadInstallRoot(string registryRoot)
        {
            foreach (var view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view);
                    using var key = baseKey.OpenSubKey(RegistryKeyPath);
                    if (key?.GetValue("InstallDir") is string installDir &&
                        !string.IsNullOrWhiteSpace(installDir))
                        return installDir;
                    if (key?.GetValue("WeaselRoot") is string weaselRoot &&
                        !string.IsNullOrWhiteSpace(weaselRoot))
                        return weaselRoot;
                }
                catch (Exception ex) when (ex is IOException ||
                                           ex is UnauthorizedAccessException ||
                                           ex is System.Security.SecurityException)
                {
                }
            }
            return registryRoot;
        }
    }
}
