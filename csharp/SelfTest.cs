using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace XccWifi
{
    public static class SelfTest
    {
        private static int _failed = 0;
        private class Counters
        {
            public int Connects;
            public int Logins;
            public int LastRetries;
        }

        private static void Check(bool ok, string name)
        {
            Console.WriteLine((ok ? "PASS" : "FAIL") + " - " + name);
            if (!ok) _failed++;
        }

        public static int Main(string[] args)
        {
            try { Console.OutputEncoding = Encoding.UTF8; }
            catch { }

            TestHtml(args.Length > 0 ? args[0] : "");
            TestDpapi();
            TestConfig();
            TestRecovery();
            TestWlanUrl();

            Console.WriteLine(_failed == 0 ? "SELFTEST: PASS" : "SELFTEST: FAIL (" + _failed + ")");
            return _failed == 0 ? 0 : 1;
        }

        private static void TestHtml(string samplePath)
        {
            if (string.IsNullOrEmpty(samplePath) || !File.Exists(samplePath))
            {
                Check(false, "HTML sample exists: " + samplePath);
                return;
            }
            string page = File.ReadAllText(samplePath, Encoding.UTF8);
            Dictionary<string, string> fields = HtmlTools.CollectEnabledFields(page);
            PortalResult res = HtmlTools.ParseResult(page);
            Check(fields.ContainsKey("userId") && fields.ContainsKey("other1"),
                "form fields collected");
            Check(res.Success, "parse success");
            Check(res.Message.Contains("此IP已在线请勿重复认证"), "parse message");
            Check(res.Account == "2023000000", "parse account");
            Check(res.Act == "LOGINSUCC", "parse act");
        }

        private static void TestDpapi()
        {
            string password = "P@ssw0rd-\u6d4b\u8bd5-123";
            string token = ConfigStore.EncryptPassword(password);
            Check(!string.IsNullOrEmpty(token) && token != password && !token.Contains(password),
                "DPAPI token does not contain plaintext");
            Check(ConfigStore.DecryptPassword(token) == password, "DPAPI roundtrip");
            bool badRejected = false;
            try { ConfigStore.DecryptPassword("not-base64!!"); }
            catch (PortalException) { badRejected = true; }
            Check(badRejected, "DPAPI rejects malformed token");
            bool tamperRejected = false;
            try { ConfigStore.DecryptPassword(token.Substring(0, token.Length - 8) + "AAAAAAAA"); }
            catch (Exception) { tamperRejected = true; }
            Check(tamperRejected, "DPAPI rejects tampered token");
            Check(ConfigStore.EncryptPassword("") == "", "DPAPI empty password");
        }

        private static void TestConfig()
        {
            string oldDir = ConfigStore.ConfigDir;
            string oldFile = ConfigStore.ConfigFile;
            string tmp = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                "selftest_data_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            ConfigStore.ConfigDir = tmp;
            ConfigStore.ConfigFile = Path.Combine(tmp, "config.json");
            try
            {
                string password = "config-\u5bc6\u7801-123";
                string token = ConfigStore.EncryptPassword(password);
                AppConfig cfg = new AppConfig();
                cfg.Url = "http://10.10.100.141/webauth.do?wlanuserip=1.2.3.4";
                cfg.Account = "2023000000";
                cfg.RememberAccount = true;
                cfg.RememberPassword = true;
                cfg.PasswordProtected = token;
                cfg.AutoMonitor = true;
                cfg.MonitorIntervalMinutes = 1.5;
                cfg.DarkTheme = true;
                ConfigStore.Save(cfg);
                string raw = File.ReadAllText(ConfigStore.ConfigFile, Encoding.UTF8);
                Check(!raw.Contains(password), "config has no plaintext password");
                Check(raw.Contains("password_protected"), "config has password_protected");
                AppConfig loaded = ConfigStore.Load();
                Check(loaded.Account == cfg.Account, "config account roundtrip");
                Check(loaded.MonitorIntervalMinutes == 1.5, "config interval roundtrip");
                Check(loaded.AutoMonitor && loaded.DarkTheme && loaded.RememberPassword,
                    "config flags roundtrip");
                Check(ConfigStore.DecryptPassword(loaded.PasswordProtected) == password,
                    "config password roundtrip");
            }
            finally
            {
                ConfigStore.ConfigDir = oldDir;
                ConfigStore.ConfigFile = oldFile;
                try { Directory.Delete(tmp, true); } catch { }
            }
        }

        private static void TestRecovery()
        {
            Counters c = new Counters();
            RecoveryResult r = RunRecovery(true, "", true, "u", "pw", 5, c);
            Check(r.Action == "online" && c.Connects == 0 && c.Logins == 0, "recovery online");

            c = new Counters();
            r = RunRecovery(false, "XC-University", true, "u", "pw", 5, c);
            Check(r.Action == "login" && r.Success && c.Connects == 0 && c.Logins == 1,
                "recovery login on XC-University");

            c = new Counters();
            r = RunRecovery(false, "", true, "u", "pw", 3, c);
            Check(r.Action == "login" && r.Success && c.Connects == 1 && c.Logins == 1 &&
                c.LastRetries == 3 && r.Ssid == "XC-University", "recovery connect then login");

            c = new Counters();
            r = RunRecovery(false, "", false, "u", "pw", 5, c);
            Check(r.Action == "connect_failed" && c.Logins == 0 && c.LastRetries == 5,
                "recovery connect failure");

            c = new Counters();
            r = RunRecovery(false, "OtherWiFi", true, "u", "pw", 5, c);
            Check(r.Action == "other_network" && c.Connects == 0 && c.Logins == 0,
                "recovery other network skipped");

            c = new Counters();
            r = RunRecovery(false, "XC-University", true, "u", "", 5, c);
            Check(r.Action == "no_credentials" && c.Logins == 0, "recovery no credentials");
        }

        private static RecoveryResult RunRecovery(bool baiduOk, string ssid,
            bool connectOk, string user, string pass, int retries, Counters c)
        {
            return NetworkTools.AutoRecoverCore(
                "http://portal/webauth.do", user, pass, delegate(string s) { },
                retries, 1000,
                delegate(int timeoutMs)
                {
                    Dictionary<string, bool> ping = new Dictionary<string, bool>();
                    ping["百度"] = baiduOk;
                    ping["谷歌"] = false;
                    return ping;
                },
                delegate { return ssid; },
                delegate(string wifiSsid, int r, Action<string> log)
                {
                    c.Connects++;
                    c.LastRetries = r;
                    return connectOk;
                },
                delegate(string url, string uid, string pwd, Action<string> log)
                {
                    c.Logins++;
                    PortalResult p = new PortalResult();
                    p.Success = true;
                    p.Message = "ok";
                    p.Title = "ok";
                    return p;
                });
        }

        private static void TestWlanUrl()
        {
            string url = "http://10.10.100.141/webauth.do?wlanuserip=1.1.1.1&wlanacname=ME60&wlanacip=10.10.3.253";
            string changed = NetworkTools.WithWlanUserIp(url, "2.2.2.2");
            Check(changed.Contains("wlanuserip=2.2.2.2") && !changed.Contains("wlanuserip=1.1.1.1"),
                "replace wlanuserip");
            string added = NetworkTools.WithWlanUserIp("http://10.10.100.141/webauth.do?wlanacname=ME60", "3.3.3.3");
            Check(added.Contains("wlanuserip=3.3.3.3"), "append wlanuserip");
        }
    }
}
