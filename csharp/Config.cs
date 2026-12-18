using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace XccWifi
{
    public class AppConfig
    {
        public string Url;
        public string Account;
        public bool RememberAccount;
        public bool RememberPassword;
        public string PasswordProtected;
        public bool AutoMonitor;
        public double MonitorIntervalMinutes;
        public bool DarkTheme;
        public bool AutoStart;
        public bool HighPriorityStartup;
        public string ServicePasswordProtected;

        public AppConfig()
        {
            Url = ConfigStore.DefaultPortalUrl;
            Account = ConfigStore.DefaultAccount;
            RememberAccount = true;
            RememberPassword = false;
            PasswordProtected = "";
            AutoMonitor = true;
            MonitorIntervalMinutes = 5.0;
            DarkTheme = false;
            AutoStart = false;
            HighPriorityStartup = false;
            ServicePasswordProtected = "";
        }
    }

    public static class ConfigStore
    {
        public const string DefaultPortalUrl =
            "http://10.10.100.141/webauth.do" +
            "?wlanuserip=172.23.22.141&wlanacname=ME60&wlanacip=10.10.3.253";
        public const string DefaultAccount = "";

        public static string ConfigDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "XCCWifiClient");
        public static string ConfigFile = Path.Combine(ConfigDir, "config.json");

        public static AppConfig Load()
        {
            AppConfig cfg = new AppConfig();
            try
            {
                if (!File.Exists(ConfigFile)) return cfg;
                string text = File.ReadAllText(ConfigFile, Encoding.UTF8);
                JavaScriptSerializer js = new JavaScriptSerializer();
                Dictionary<string, object> data = js.Deserialize<Dictionary<string, object>>(text);
                if (data == null) return cfg;

                string url = Str(data, "url", cfg.Url);
                cfg.Url = url.Trim().Length > 0 ? url : DefaultPortalUrl;

                string account = Str(data, "account", "");
                cfg.Account = account.Trim().Length > 0 ? account : DefaultAccount;

                cfg.RememberAccount = Bool(data, "remember_account", true);
                cfg.RememberPassword = Bool(data, "remember_password", false);
                cfg.PasswordProtected = Str(data, "password_protected", "");
                cfg.AutoMonitor = Bool(data, "auto_monitor", true);

                double minutes = Dbl(data, "monitor_interval_minutes", 5.0);
                if (double.IsNaN(minutes) || minutes < 0.1 || minutes > 1440.0) minutes = 5.0;
                cfg.MonitorIntervalMinutes = minutes;

                cfg.DarkTheme = Bool(data, "dark_theme", false);
                cfg.AutoStart = Bool(data, "auto_start", false);
                cfg.HighPriorityStartup = Bool(data, "high_priority_startup", false);
                cfg.ServicePasswordProtected = Str(data, "service_password_protected", "");
            }
            catch
            {
                // 配置损坏时使用默认值
            }
            return cfg;
        }

        public static void Save(AppConfig cfg)
        {
            try
            {
                if (cfg == null) return;
                Directory.CreateDirectory(ConfigDir);
                Dictionary<string, object> data = new Dictionary<string, object>();
                data["url"] = cfg.Url ?? "";
                data["account"] = cfg.Account ?? "";
                data["remember_account"] = cfg.RememberAccount;
                data["remember_password"] = cfg.RememberPassword;
                data["password_protected"] = cfg.PasswordProtected ?? "";
                data["auto_monitor"] = cfg.AutoMonitor;
                data["monitor_interval_minutes"] = cfg.MonitorIntervalMinutes;
                data["dark_theme"] = cfg.DarkTheme;
                data["auto_start"] = cfg.AutoStart;
                data["high_priority_startup"] = cfg.HighPriorityStartup;
                data["service_password_protected"] = cfg.ServicePasswordProtected ?? "";

                JavaScriptSerializer js = new JavaScriptSerializer();
                string json = js.Serialize(data);
                string tmp = ConfigFile + ".tmp";
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(ConfigFile)) File.Delete(ConfigFile);
                File.Move(tmp, ConfigFile);
            }
            catch
            {
                // 与 Python 版一致：配置保存失败不影响主流程
            }
        }

        public static string EncryptPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return "";
            byte[] plain = Encoding.UTF8.GetBytes(password);
            byte[] blob = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(blob);
        }

        public static string DecryptPassword(string token)
        {
            if (string.IsNullOrEmpty(token)) return "";
            byte[] blob;
            try
            {
                blob = Convert.FromBase64String(token);
            }
            catch (FormatException)
            {
                throw new PortalException("已保存的密码数据格式损坏");
            }
            try
            {
                byte[] plain = ProtectedData.Unprotect(blob, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(plain);
            }
            catch (CryptographicException ex)
            {
                throw new PortalException("无法解密已保存的密码（可能换了 Windows 用户）: " + ex.Message);
            }
        }

        public static string EncryptPasswordMachine(string password)
        {
            if (string.IsNullOrEmpty(password)) return "";
            byte[] plain = Encoding.UTF8.GetBytes(password);
            byte[] blob = ProtectedData.Protect(plain, null, DataProtectionScope.LocalMachine);
            return Convert.ToBase64String(blob);
        }

        public static string DecryptPasswordMachine(string token)
        {
            if (string.IsNullOrEmpty(token)) return "";
            byte[] blob;
            try
            {
                blob = Convert.FromBase64String(token);
            }
            catch (FormatException)
            {
                throw new PortalException("服务密码数据格式损坏");
            }
            try
            {
                byte[] plain = ProtectedData.Unprotect(blob, null, DataProtectionScope.LocalMachine);
                return Encoding.UTF8.GetString(plain);
            }
            catch (CryptographicException ex)
            {
                throw new PortalException("无法解密服务密码: " + ex.Message);
            }
        }

        private static string Str(Dictionary<string, object> data, string key, string def)
        {
            object v;
            if (data.TryGetValue(key, out v) && v != null)
            {
                string s = v as string;
                if (s == null) s = Convert.ToString(v, CultureInfo.InvariantCulture);
                return s ?? def;
            }
            return def;
        }

        private static bool Bool(Dictionary<string, object> data, string key, bool def)
        {
            object v;
            if (data.TryGetValue(key, out v) && v != null)
            {
                if (v is bool) return (bool)v;
                bool b;
                if (bool.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), out b)) return b;
            }
            return def;
        }

        private static double Dbl(Dictionary<string, object> data, string key, double def)
        {
            object v;
            if (data.TryGetValue(key, out v) && v != null)
            {
                if (v is double) return (double)v;
                if (v is decimal) return (double)(decimal)v;
                if (v is int) return (double)(int)v;
                double d;
                if (double.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out d)) return d;
            }
            return def;
        }
    }
}
