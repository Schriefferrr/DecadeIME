using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace WinImeNext.Settings.Core
{
    public static class WeaselNotificationSuppressor
    {
        private const string AppUserModelIdPath = @"Software\Classes\AppUserModelId";
        private const string NotificationSettingsPath =
            @"Software\Microsoft\Windows\CurrentVersion\Notifications\Settings";

        public static int SuppressForCurrentUser()
        {
            var appIds = new List<string>();
            try
            {
                using var classes = Registry.CurrentUser.OpenSubKey(AppUserModelIdPath);
                if (classes == null)
                    return 0;
                foreach (var appId in classes.GetSubKeyNames())
                {
                    try
                    {
                        using var key = classes.OpenSubKey(appId);
                        if (key != null && IsWeaselServiceName(key.GetValue("DisplayName") as string))
                            appIds.Add(appId);
                    }
                    catch (Exception ex) when (IsRegistryReadFailure(ex))
                    {
                    }
                }
            }
            catch (Exception ex) when (IsRegistryReadFailure(ex))
            {
                return 0;
            }

            var suppressed = 0;
            foreach (var appId in appIds)
            {
                try
                {
                    using var settings = Registry.CurrentUser.CreateSubKey(
                        NotificationSettingsPath + "\\" + appId);
                    if (settings == null)
                        continue;
                    var current = settings.GetValue("Enabled");
                    if (!(current is int value && value == 0))
                    {
                        settings.SetValue("Enabled", 0, RegistryValueKind.DWord);
                    }
                    suppressed++;
                }
                catch (Exception ex) when (IsRegistryWriteFailure(ex))
                {
                }
            }
            return suppressed;
        }

        public static bool IsWeaselServiceName(string? displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return false;
            var name = displayName!.Trim();
            return name.Equals("小狼毫算法服务", StringComparison.Ordinal) ||
                   name.Equals("小狼毫算法服務", StringComparison.Ordinal) ||
                   name.Equals("Weasel algorithm service", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsRegistryReadFailure(Exception ex) =>
            ex is UnauthorizedAccessException ||
            ex is System.Security.SecurityException ||
            ex is System.IO.IOException;

        private static bool IsRegistryWriteFailure(Exception ex) =>
            IsRegistryReadFailure(ex) || ex is ArgumentException;
    }
}
