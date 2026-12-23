using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace XccWifi
{
    public class ProcessResult
    {
        public int ExitCode;
        public string StdOut = "";
        public string StdErr = "";
        public bool TimedOut;
    }

    public class RecoveryResult
    {
        public string Action = "";
        public bool Success;
        public string Ssid = "";
        public string Message = "";
        public PortalResult PortalResult;
        public Dictionary<string, bool> Ping;
    }

    public static class NetworkTools
    {
        public const string WifiSsid = "XC-University";
        public const int WifiConnectRetries = 5;
        public const double DefaultMonitorInterval = 5.0;
        public static readonly string[] PingNames = new string[] { "百度", "谷歌" };
        public static readonly string[] PingHosts = new string[] { "www.baidu.com", "www.google.com" };

        public delegate Dictionary<string, bool> PingTargetsFunc(int timeoutMs);
        public delegate string GetSsidFunc();
        public delegate bool ConnectWifiFunc(string ssid, int retries, Action<string> log);
        public delegate PortalResult PortalLoginFunc(string url, string user, string pass, Action<string> log);

        public static ProcessResult RunProcess(string fileName, string arguments, int timeoutMs)
        {
            ProcessResult pr = new ProcessResult();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(fileName, arguments);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                try
                {
                    Encoding enc = Encoding.GetEncoding(936);
                    psi.StandardOutputEncoding = enc;
                    psi.StandardErrorEncoding = enc;
                }
                catch
                {
                }

                Process p = new Process();
                p.StartInfo = psi;
                StringBuilder outSb = new StringBuilder();
                StringBuilder errSb = new StringBuilder();
                p.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data != null) outSb.AppendLine(e.Data);
                };
                p.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                {
                    if (e.Data != null) errSb.AppendLine(e.Data);
                };
                if (!p.Start())
                {
                    pr.ExitCode = -1;
                    return pr;
                }
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();
                if (!p.WaitForExit(timeoutMs))
                {
                    pr.TimedOut = true;
                    try { p.Kill(); } catch { }
                    try { p.WaitForExit(1000); } catch { }
                }
                else
                {
                    p.WaitForExit();
                }
                try { pr.ExitCode = p.ExitCode; }
                catch { pr.ExitCode = -1; }
                pr.StdOut = outSb.ToString();
                pr.StdErr = errSb.ToString();
                try { p.Close(); } catch { }
            }
            catch (Exception ex)
            {
                pr.ExitCode = -1;
                pr.StdErr = ex.Message;
            }
            return pr;
        }

        public static bool PingHost(string host, int timeoutMs)
        {
            ProcessResult pr = RunProcess("ping.exe",
                "-n 1 -w " + timeoutMs + " " + host, Math.Max(3000, timeoutMs + 3000));
            return !pr.TimedOut && pr.ExitCode == 0;
        }

        private static bool IsFakeIpAddress(IPAddress address)
        {
            if (address == null) return false;
            byte[] b = address.GetAddressBytes();
            // Clash / FlClash 等 TUN 代理默认使用 198.18.0.0/15 作为 fake-ip 地址段
            return b.Length == 4 && b[0] == 198 && (b[1] == 18 || b[1] == 19);
        }

        public static bool HostUsesFakeIp(string host)
        {
            try
            {
                foreach (IPAddress address in Dns.GetHostAddresses(host))
                {
                    if (IsFakeIpAddress(address)) return true;
                }
            }
            catch
            {
            }
            return false;
        }

        private static bool HttpProbe(string host, int timeoutMs)
        {
            try
            {
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; }
                catch { }
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create("https://" + host + "/");
                request.Method = "GET";
                request.UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
                    "AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
                request.Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";
                request.Timeout = timeoutMs;
                request.ReadWriteTimeout = timeoutMs;
                request.AllowAutoRedirect = true;
                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    int code = (int)response.StatusCode;
                    return code >= 200 && code < 400;
                }
            }
            catch (WebException ex)
            {
                HttpWebResponse response = ex.Response as HttpWebResponse;
                if (response != null)
                {
                    try
                    {
                        int code = (int)response.StatusCode;
                        return code >= 200 && code < 400;
                    }
                    finally
                    {
                        try { response.Close(); } catch { }
                    }
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public static Dictionary<string, bool> PingTargets(int timeoutMs)
        {
            Dictionary<string, bool> results = new Dictionary<string, bool>();
            for (int i = 0; i < PingHosts.Length; i++)
            {
                string host = PingHosts[i];
                bool reachable;
                if (HostUsesFakeIp(host))
                {
                    // TUN 假 IP 的 ICMP 可能由本机代理直接应答，改用 HTTPS 确认上游真实可达性
                    reachable = HttpProbe(host, Math.Max(3500, timeoutMs * 2));
                }
                else
                {
                    reachable = PingHost(host, timeoutMs);
                    // ICMP 可能被防火墙拦截，ping 不通时用 HTTPS 复核
                    if (!reachable) reachable = HttpProbe(host, Math.Max(3500, timeoutMs * 2));
                }
                results[PingNames[i]] = reachable;
            }
            return results;
        }

        public static string GetCurrentSsid()
        {
            ProcessResult pr = RunProcess("netsh.exe", "wlan show interfaces", 10000);
            if (string.IsNullOrEmpty(pr.StdOut)) return "";
            Match m = Regex.Match(pr.StdOut, @"^\s*SSID\s*:\s*(.+?)\s*$",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.Trim() : "";
        }

        public static List<string> ListWifiProfiles()
        {
            List<string> profiles = new List<string>();
            ProcessResult pr = RunProcess("netsh.exe", "wlan show profiles", 10000);
            if (string.IsNullOrEmpty(pr.StdOut)) return profiles;
            string[] lines = pr.StdOut.Replace("\r\n", "\n").Split('\n');
            foreach (string line in lines)
            {
                int idx = line.LastIndexOf(':');
                if (idx < 0) continue;
                string right = line.Substring(idx + 1).Trim();
                if (right.Length > 0) profiles.Add(right);
            }
            return profiles;
        }

        private static string XmlEscape(string s)
        {
            return (s ?? "").Replace("&", "&amp;").Replace("<", "&lt;")
                .Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&apos;");
        }

        private static string BuildWifiProfileXml(string ssid)
        {
            string name = XmlEscape(ssid);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<WLANProfile xmlns=\"http://www.microsoft.com/networking/WLAN/profile/v1\">");
            sb.AppendLine("  <name>" + name + "</name>");
            sb.AppendLine("  <SSIDConfig>");
            sb.AppendLine("    <SSID><name>" + name + "</name></SSID>");
            sb.AppendLine("  </SSIDConfig>");
            sb.AppendLine("  <connectionType>ESS</connectionType>");
            sb.AppendLine("  <connectionMode>auto</connectionMode>");
            sb.AppendLine("  <MSM>");
            sb.AppendLine("    <security>");
            sb.AppendLine("      <authEncryption>");
            sb.AppendLine("        <authentication>open</authentication>");
            sb.AppendLine("        <encryption>none</encryption>");
            sb.AppendLine("        <useOneX>false</useOneX>");
            sb.AppendLine("      </authEncryption>");
            sb.AppendLine("    </security>");
            sb.AppendLine("  </MSM>");
            sb.AppendLine("</WLANProfile>");
            return sb.ToString();
        }

        public static bool EnsureWifiProfile(string ssid, Action<string> log)
        {
            Action<string> L = log ?? delegate(string s) { };
            List<string> profiles = ListWifiProfiles();
            foreach (string p in profiles)
                if (string.Equals(p, ssid, StringComparison.OrdinalIgnoreCase)) return true;

            L("未找到无线配置文件 \"" + ssid + "\"，尝试按开放网络创建...");
            string path = Path.Combine(Path.GetTempPath(), "xcc_wifi_profile.xml");
            try
            {
                File.WriteAllText(path, BuildWifiProfileXml(ssid), new UTF8Encoding(false));
                // 优先创建对所有用户可用的配置文件，便于开机服务（SYSTEM）连接；失败时回退当前用户
                ProcessResult pr = RunProcess("netsh.exe",
                    "wlan add profile filename=\"" + path + "\" user=all", 15000);
                if (pr.ExitCode != 0)
                {
                    pr = RunProcess("netsh.exe",
                        "wlan add profile filename=\"" + path + "\" user=current", 15000);
                }
                if (pr.ExitCode != 0)
                {
                    string msg = (pr.StdOut + " " + pr.StdErr).Trim();
                    L("创建无线配置文件失败: " + (msg.Length > 0 ? msg : "returncode=" + pr.ExitCode));
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                L("创建无线配置文件异常: " + ex.Message);
                return false;
            }
            finally
            {
                try { if (File.Exists(path)) File.Delete(path); }
                catch { }
            }
        }

        public static bool ConnectWifi(string ssid, int retries, double waitSeconds,
            Action<string> log)
        {
            Action<string> L = log ?? delegate(string s) { };
            if (string.Equals(GetCurrentSsid(), ssid, StringComparison.OrdinalIgnoreCase))
                return true;
            if (!EnsureWifiProfile(ssid, L))
            {
                L("未找到可用的无线配置文件，自动连接失败。");
                return false;
            }
            int total = Math.Max(1, retries);
            for (int attempt = 1; attempt <= total; attempt++)
            {
                L("尝试连接无线网络 " + ssid + "（第 " + attempt + "/" + total + " 次）...");
                ProcessResult pr = RunProcess("netsh.exe",
                    "wlan connect name=\"" + ssid + "\" ssid=\"" + ssid + "\"", 15000);
                if (pr.ExitCode != 0)
                {
                    string outMsg = (pr.StdOut + " " + pr.StdErr).Trim();
                    L("netsh 返回: " + (outMsg.Length > 0 ? outMsg : "returncode=" + pr.ExitCode));
                }
                DateTime deadline = DateTime.UtcNow.AddSeconds(Math.Max(0.5, waitSeconds));
                while (DateTime.UtcNow < deadline)
                {
                    if (string.Equals(GetCurrentSsid(), ssid, StringComparison.OrdinalIgnoreCase))
                    {
                        Thread.Sleep(2000);
                        L("已连接到无线网络 " + ssid + "。");
                        return true;
                    }
                    Thread.Sleep(1000);
                }
                L("第 " + attempt + " 次尝试尚未连接上 " + ssid + "。");
            }
            return false;
        }

        public static RecoveryResult AutoRecoverCore(
            string portalUrl, string userId, string passwd, Action<string> log,
            int connectRetries, int pingTimeoutMs,
            PingTargetsFunc pingFunc, GetSsidFunc ssidFunc,
            ConnectWifiFunc connectFunc, PortalLoginFunc loginFunc)
        {
            Action<string> L = log ?? delegate(string s) { };
            Dictionary<string, bool> ping = pingFunc(pingTimeoutMs);
            RecoveryResult result = new RecoveryResult();
            result.Ping = ping;

            bool any = false;
            foreach (KeyValuePair<string, bool> kv in ping)
                if (kv.Value) any = true;
            if (any)
            {
                result.Action = "online";
                result.Success = true;
                return result;
            }

            bool baidu;
            ping.TryGetValue("百度", out baidu);
            bool google;
            ping.TryGetValue("谷歌", out google);
            L("自动检测：百度与谷歌均不可达（百度=" + (baidu ? "通" : "不通") +
              "，谷歌=" + (google ? "通" : "不通") + "）。");

            string ssid = ssidFunc() ?? "";
            if (ssid.Length > 0 && !string.Equals(ssid, WifiSsid, StringComparison.OrdinalIgnoreCase))
            {
                L("当前连接的是其他无线网络 \"" + ssid + "\"，不自动切换，跳过。");
                result.Action = "other_network";
                result.Ssid = ssid;
                return result;
            }

            if (ssid.Length == 0)
            {
                L("当前未连接任何无线网络，尝试连接 " + WifiSsid +
                  "（最多 " + connectRetries + " 次）...");
                if (!connectFunc(WifiSsid, connectRetries, L))
                {
                    L("自动连接 " + WifiSsid + " 失败，跳过本次认证。");
                    result.Action = "connect_failed";
                    result.Ssid = "";
                    return result;
                }
                ssid = WifiSsid;
                L("已连接到 " + WifiSsid + "。");
            }
            else
            {
                L("当前已连接 " + WifiSsid + " 但无法上网，开始自动认证。");
            }

            if (string.IsNullOrEmpty((userId ?? "").Trim()) || string.IsNullOrEmpty(passwd))
            {
                L("缺少账号或密码，无法自动发送认证凭据。");
                result.Action = "no_credentials";
                result.Ssid = ssid;
                return result;
            }

            L("正在自动提交认证凭据...");
            PortalResult pr;
            try
            {
                pr = loginFunc(portalUrl, userId, passwd, L);
            }
            catch (Exception ex)
            {
                L("自动认证失败: " + ex.Message);
                result.Action = "login";
                result.Ssid = ssid;
                result.Success = false;
                result.Message = ex.Message;
                return result;
            }
            string msg = pr.Success ? (pr.Message ?? "") : (pr.Message ?? pr.Title ?? "");
            L("自动认证结果: 成功=" + (pr.Success ? "True" : "False") + " 消息=\"" + msg + "\"");
            result.Action = "login";
            result.Ssid = ssid;
            result.Success = pr.Success;
            result.PortalResult = pr;
            result.Message = msg;
            return result;
        }

        public static RecoveryResult AutoRecover(string portalUrl, string userId,
            string passwd, Action<string> log, int connectRetries, int pingTimeoutMs)
        {
            return AutoRecoverCore(portalUrl, userId, passwd, log, connectRetries,
                pingTimeoutMs, AutoPing, AutoSsid, AutoConnect, AutoLogin);
        }

        private static Dictionary<string, bool> AutoPing(int timeoutMs)
        {
            return PingTargets(timeoutMs);
        }

        private static string AutoSsid()
        {
            return GetCurrentSsid();
        }

        private static bool AutoConnect(string ssid, int retries, Action<string> log)
        {
            return ConnectWifi(ssid, retries, 6.0, log);
        }

        private static PortalResult AutoLogin(string url, string user, string pass,
            Action<string> log)
        {
            PortalClient client = new PortalClient(url);
            return client.Login(user, pass, 20, log);
        }

        public static string GetLocalIp(string portalUrlString)
        {
            string url = PortalClient.NormalizeUrl(portalUrlString);
            Uri uri = new Uri(url);
            int port = uri.IsDefaultPort
                ? (uri.Scheme == Uri.UriSchemeHttps ? 443 : 80) : uri.Port;
            try
            {
                using (Socket sock = new Socket(AddressFamily.InterNetwork,
                           SocketType.Dgram, ProtocolType.Udp))
                {
                    sock.Connect(uri.Host, port);
                    IPEndPoint ep = sock.LocalEndPoint as IPEndPoint;
                    if (ep != null) return ep.Address.ToString();
                }
            }
            catch
            {
            }
            try
            {
                IPAddress[] addrs = Dns.GetHostAddresses(Dns.GetHostName());
                foreach (IPAddress a in addrs)
                    if (a.AddressFamily == AddressFamily.InterNetwork) return a.ToString();
            }
            catch
            {
            }
            throw new PortalException("无法获取本机 IP");
        }

        public static string WithWlanUserIp(string portalUrlString, string ip)
        {
            Uri uri = new Uri(PortalClient.NormalizeUrl(portalUrlString));
            string query = uri.Query.TrimStart('?');
            string[] parts = query.Split(new char[] { '&' }, StringSplitOptions.RemoveEmptyEntries);
            List<string> outParts = new List<string>();
            bool found = false;
            foreach (string part in parts)
            {
                int eq = part.IndexOf('=');
                string key = eq >= 0 ? part.Substring(0, eq) : part;
                if (string.Equals(Uri.UnescapeDataString(key), "wlanuserip",
                        StringComparison.OrdinalIgnoreCase))
                {
                    outParts.Add("wlanuserip=" + Uri.EscapeDataString(ip));
                    found = true;
                }
                else
                {
                    outParts.Add(part);
                }
            }
            if (!found) outParts.Add("wlanuserip=" + Uri.EscapeDataString(ip));
            UriBuilder ub = new UriBuilder(uri);
            ub.Query = string.Join("&", outParts.ToArray());
            return ub.Uri.ToString();
        }
    }
}
