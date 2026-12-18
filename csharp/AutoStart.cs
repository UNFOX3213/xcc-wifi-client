using System;
using System.Reflection;
using Microsoft.Win32;

namespace XccWifi
{
    public static class AutoStartManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ApprovedKeyPath =
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
        private const string ValueName = "XccWifiClient";

        public static string ExecutablePath
        {
            get { return Assembly.GetExecutingAssembly().Location; }
        }

        public static string Command
        {
            get { return BuildCommand(false); }
        }

        public static string BuildCommand(bool highPriority)
        {
            return "\"" + ExecutablePath + "\" --startup" +
                   (highPriority ? " --high-priority" : "");
        }

        private static bool IsApprovedEnabled()
        {
            try
            {
                using (RegistryKey approved =
                    Registry.CurrentUser.OpenSubKey(ApprovedKeyPath, false))
                {
                    if (approved == null) return true;
                    byte[] flag = approved.GetValue(ValueName) as byte[];
                    if (flag != null && flag.Length > 0 && (flag[0] & 1) == 1) return false;
                    return true;
                }
            }
            catch
            {
                return true;
            }
        }

        public static bool IsEnabled()
        {
            try
            {
                if (!IsApprovedEnabled()) return false;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object value = key.GetValue(ValueName);
                    if (value == null) return false;
                    string text = value.ToString().Trim();
                    return string.Equals(text, BuildCommand(false),
                               StringComparison.OrdinalIgnoreCase) ||
                           string.Equals(text, BuildCommand(true),
                               StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsHighPriorityStartup()
        {
            try
            {
                if (!IsApprovedEnabled()) return false;
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null) return false;
                    object value = key.GetValue(ValueName);
                    if (value == null) return false;
                    return string.Equals(value.ToString().Trim(), BuildCommand(true),
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SetEnabled(bool enabled, out string error)
        {
            return SetEnabled(enabled, false, out error);
        }

        public static bool SetEnabled(bool enabled, bool highPriority, out string error)
        {
            error = "";
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKeyPath))
                {
                    if (key == null)
                    {
                        error = "无法打开开机启动注册表项";
                        return false;
                    }
                    if (enabled)
                    {
                        key.SetValue(ValueName, BuildCommand(highPriority),
                            RegistryValueKind.String);
                        // 显式写入“已启用”标记，避免 Windows 启动项被历史禁用状态拦截
                        try
                        {
                            using (RegistryKey approved =
                                Registry.CurrentUser.CreateSubKey(ApprovedKeyPath))
                            {
                                if (approved != null)
                                {
                                    approved.SetValue(ValueName,
                                        new byte[] { 2, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                                        RegistryValueKind.Binary);
                                }
                            }
                        }
                        catch
                        {
                        }
                    }
                    else
                    {
                        key.DeleteValue(ValueName, false);
                        try
                        {
                            using (RegistryKey approved =
                                Registry.CurrentUser.OpenSubKey(ApprovedKeyPath, true))
                            {
                                if (approved != null) approved.DeleteValue(ValueName, false);
                            }
                        }
                        catch
                        {
                        }
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
