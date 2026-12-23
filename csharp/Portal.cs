using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace XccWifi
{
    public class PortalException : Exception
    {
        public PortalException(string message) : base(message) { }
        public PortalException(string message, Exception inner) : base(message, inner) { }
    }

    public class PortalResult
    {
        public bool Success;
        public string Title = "";
        public string Message = "";
        public string Act = "";
        public string Account = "";
        public string Ip = "";
        public string Acip = "";
        public string Raw = "";
    }

    public static class HtmlTools
    {
        private static readonly Regex AttrRe = new Regex(
            @"([\w:-]+)(?:\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+)))?",
            RegexOptions.Compiled);
        private static readonly Regex InputRe = new Regex(
            @"<input\b[^>]*>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex FormRe = new Regex(
            @"<form\b([^>]*)>([\s\S]*?)</form>", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly HashSet<string> IgnoreTooltips = new HashSet<string>
        {
            "正在认证中,请稍后!",
            "慢点儿,你点得太快啦!",
            "正在认证中，请稍后!"
        };

        public static Dictionary<string, string> ParseAttrs(string tag)
        {
            Dictionary<string, string> attrs =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in AttrRe.Matches(tag ?? ""))
            {
                string key = m.Groups[1].Value.ToLowerInvariant();
                string val;
                if (m.Groups[2].Success) val = m.Groups[2].Value;
                else if (m.Groups[3].Success) val = m.Groups[3].Value;
                else if (m.Groups[4].Success) val = m.Groups[4].Value;
                else val = null;
                if (val != null) val = WebUtility.HtmlDecode(val);
                attrs[key] = val;
            }
            return attrs;
        }

        public static string StripTags(string fragment)
        {
            if (fragment == null) return "";
            string s = Regex.Replace(fragment, @"<script[\s\S]*?</script>", " ",
                RegexOptions.IgnoreCase);
            s = Regex.Replace(s, @"<style[\s\S]*?</style>", " ", RegexOptions.IgnoreCase);
            s = Regex.Replace(s, "<[^>]+>", " ");
            s = WebUtility.HtmlDecode(s);
            s = s.Replace("\u00a0", " ");
            return Regex.Replace(s, @"\s+", " ").Trim();
        }

        private static void AddInput(Dictionary<string, string> fields,
            Dictionary<string, string> a, bool fallbackAll)
        {
            if (a.ContainsKey("disabled")) return;
            string name;
            if (!a.TryGetValue("name", out name) || string.IsNullOrEmpty(name)) return;
            string typ = "text";
            string t;
            if (a.TryGetValue("type", out t) && t != null) typ = t.Trim().ToLowerInvariant();
            if (typ == "submit" || typ == "button" || typ == "reset" ||
                typ == "image" || typ == "file") return;
            if ((typ == "checkbox" || typ == "radio"))
            {
                if (fallbackAll || !a.ContainsKey("checked")) return;
            }
            string val;
            if (!a.TryGetValue("value", out val) || val == null)
                val = (typ == "checkbox" || typ == "radio") ? "on" : "";
            fields[name] = val;
        }

        private static Dictionary<string, string> CollectForm(string html, string formId)
        {
            Dictionary<string, string> fields = new Dictionary<string, string>();
            foreach (Match fm in FormRe.Matches(html ?? ""))
            {
                Dictionary<string, string> fa = ParseAttrs("<form " + fm.Groups[1].Value + ">");
                string id;
                if (!fa.TryGetValue("id", out id) || string.IsNullOrEmpty(id)) continue;
                if (!string.Equals(id, formId, StringComparison.OrdinalIgnoreCase)) continue;
                foreach (Match im in InputRe.Matches(fm.Groups[2].Value))
                    AddInput(fields, ParseAttrs(im.Value), false);
                return fields;
            }
            return fields;
        }

        public static Dictionary<string, string> CollectEnabledFields(string html)
        {
            Dictionary<string, string> fields = CollectForm(html, "goLoginForm");
            if (fields.Count > 0) return fields;
            fields = new Dictionary<string, string>();
            foreach (Match m in InputRe.Matches(html ?? ""))
                AddInput(fields, ParseAttrs(m.Value), true);
            return fields;
        }

        public static Dictionary<string, string> ExtractIdValues(string html)
        {
            Dictionary<string, string> result =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in InputRe.Matches(html ?? ""))
            {
                Dictionary<string, string> a = ParseAttrs(m.Value);
                string id;
                if (!a.TryGetValue("id", out id) || string.IsNullOrEmpty(id)) continue;
                string val;
                if (!a.TryGetValue("value", out val) || val == null) val = "";
                result[id] = val;
            }
            return result;
        }

        private static string Get(Dictionary<string, string> d, string key)
        {
            string v;
            return d.TryGetValue(key, out v) && v != null ? v.Trim() : "";
        }

        public static PortalResult ParseResult(string html)
        {
            html = html ?? "";
            Dictionary<string, string> hidden = ExtractIdValues(html);
            string text = StripTags(html);
            string act = Get(hidden, "act");
            string err = Get(hidden, "errMessage");

            string account = Get(hidden, "connUserId");
            if (account.Length == 0) account = Get(hidden, "wispr_userId");
            if (account.Length == 0) account = Get(hidden, "userId");
            string ip = Get(hidden, "wlanuserip");
            string acip = Get(hidden, "wlanacip");

            string title = "";
            Match m = Regex.Match(html,
                @"class\s*=\s*[""'][^""']*succ-text[^""']*[""'][^>]*>([\s\S]*?)<",
                RegexOptions.IgnoreCase);
            if (m.Success) title = StripTags(m.Groups[1].Value);

            string message = err;
            if (message.Length == 0)
            {
                m = Regex.Match(html,
                    @"class\s*=\s*[""'][^""']*common2[^""']*[""'][^>]*>([\s\S]*?)</",
                    RegexOptions.IgnoreCase);
                if (m.Success) message = StripTags(m.Groups[1].Value);
            }
            if (message.Length == 0)
            {
                m = Regex.Match(html, @"var\s+s\s*=\s*'([^']*)'");
                if (m.Success && Regex.IsMatch(m.Groups[1].Value, "<span",
                        RegexOptions.IgnoreCase))
                    message = StripTags(m.Groups[1].Value);
            }
            if (message.Length == 0)
            {
                foreach (Match tm in Regex.Matches(html, @"\$\.tooltip\(\s*'([^']+)'"))
                {
                    string cand = WebUtility.HtmlDecode(tm.Groups[1].Value).Trim();
                    if (cand.Length > 0 && !IgnoreTooltips.Contains(cand) &&
                        !cand.StartsWith("正在认证", StringComparison.Ordinal))
                    {
                        message = cand;
                        break;
                    }
                }
            }

            bool success =
                act.ToUpperInvariant() == "LOGINSUCC" ||
                text.Contains("您已成功登录") ||
                text.Contains("成功登录校园网") ||
                (text.Contains("已在线") && text.Contains("请勿重复认证"));
            if (title.Length == 0)
            {
                if (text.Contains("成功登录")) title = "您已成功登录校园网!";
                else if (success && message.Length > 0) title = "认证成功";
                else title = "认证失败";
            }

            PortalResult result = new PortalResult();
            result.Success = success;
            result.Title = title;
            result.Message = message;
            result.Act = act;
            result.Account = account;
            result.Ip = ip;
            result.Acip = acip;
            result.Raw = html;
            return result;
        }
    }

    public class PortalClient
    {
        public const string UserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

        public string Url;
        private CookieContainer _cookies;
        private string _lastPage = "";
        private string _lastQuery = "";
        private PortalResult _lastResult;

        public PortalClient(string portalUrl)
        {
            Url = NormalizeUrl(portalUrl);
            _cookies = new CookieContainer();
            _lastQuery = new Uri(Url).Query.TrimStart('?');
        }

        public static string NormalizeUrl(string url)
        {
            url = (url ?? "").Trim();
            if (url.Length == 0) throw new PortalException("请填写门户地址");
            if (url.IndexOf("://", StringComparison.Ordinal) < 0) url = "http://" + url;
            Uri uri;
            if (!Uri.TryCreate(url, UriKind.Absolute, out uri) || string.IsNullOrEmpty(uri.Host))
                throw new PortalException("门户地址格式不正确");
            return url;
        }

        public void SetUrl(string portalUrl)
        {
            string url = NormalizeUrl(portalUrl);
            if (string.Equals(url, Url, StringComparison.Ordinal)) return;
            Url = url;
            _cookies = new CookieContainer();
            _lastPage = "";
            _lastResult = null;
            _lastQuery = new Uri(Url).Query.TrimStart('?');
        }

        public bool HasAuthSession()
        {
            if (string.IsNullOrEmpty(_lastPage)) return false;
            Dictionary<string, string> hidden = HtmlTools.ExtractIdValues(_lastPage);
            string act;
            if (!hidden.TryGetValue("act", out act) || act == null) return false;
            return act.Trim().ToUpperInvariant() == "LOGINSUCC";
        }

        public PortalResult Login(string userId, string passwd, int timeoutSeconds,
            Action<string> log)
        {
            Action<string> L = log ?? delegate(string s) { };
            string url = NormalizeUrl(Url);
            userId = (userId ?? "").Trim().ToLowerInvariant();
            passwd = passwd ?? "";
            if (userId.Length == 0) throw new PortalException("请填写账号");
            if (passwd.Length == 0) throw new PortalException("请填写密码");

            L("正在打开认证页面并获取会话...");
            string page = HttpGet(url, timeoutSeconds);
            Dictionary<string, string> hidden = HtmlTools.ExtractIdValues(page);
            string act;
            if (hidden.TryGetValue("act", out act) && act != null &&
                act.Trim().ToUpperInvariant() == "LOGINSUCC")
                L("检测到该设备当前已处于在线状态");

            Dictionary<string, string> fields = HtmlTools.CollectEnabledFields(page);
            fields["userId"] = userId;
            fields["passwd"] = passwd;
            fields["isRemind"] = "1";
            if (!fields.ContainsKey("pageid")) fields["pageid"] = "5";
            if (!fields.ContainsKey("auth_type")) fields["auth_type"] = "0";

            CookieCollection cookies = _cookies.GetCookies(new Uri(url));
            if (cookies.Count > 0)
            {
                List<string> names = new List<string>();
                foreach (Cookie c in cookies) names.Add(c.Name);
                L("已获取会话 Cookie: " + string.Join(", ", names.ToArray()));
            }

            L("正在提交账号认证...");
            string resp = HttpPost(url, fields, timeoutSeconds);
            PortalResult result = HtmlTools.ParseResult(resp);
            _lastPage = resp;
            _lastResult = result;
            _lastQuery = new Uri(url).Query.TrimStart('?');
            return result;
        }

        public PortalResult Logout(string userId, int timeoutSeconds, Action<string> log)
        {
            Action<string> L = log ?? delegate(string s) { };
            string url = NormalizeUrl(Url);
            if (!HasAuthSession())
            {
                L("当前客户端会话尚未认证，无法注销（需要先登录建立会话）");
                PortalResult fail = new PortalResult();
                fail.Success = false;
                fail.Title = "无法注销";
                fail.Message = "当前客户端会话尚未认证，请先登录（或先执行一次认证）后再注销";
                return fail;
            }

            Dictionary<string, string> hidden = HtmlTools.ExtractIdValues(_lastPage);
            Dictionary<string, string> fields = HtmlTools.CollectEnabledFields(_lastPage);
            string uid = (userId ?? "").Trim();
            string v;
            if (uid.Length == 0 && fields.TryGetValue("userId", out v)) uid = (v ?? "").Trim();
            if (uid.Length == 0 && hidden.TryGetValue("userId", out v)) uid = (v ?? "").Trim();
            if (uid.Length == 0 && hidden.TryGetValue("connUserId", out v)) uid = (v ?? "").Trim();
            if (uid.Length == 0 && hidden.TryGetValue("wispr_userId", out v)) uid = (v ?? "").Trim();
            fields["userId"] = uid;
            fields["other1"] = "disconn";

            Uri baseUri = new Uri(url);
            List<string> candidates = new List<string>();
            string qBrowser;
            if (hidden.TryGetValue("urlParameter", out qBrowser) && !string.IsNullOrEmpty(qBrowser))
                candidates.Add(qBrowser);
            else if (!string.IsNullOrEmpty(_lastQuery))
                candidates.Add(_lastQuery);

            string wlanIp;
            if (hidden.TryGetValue("wlanuserip", out wlanIp) && !string.IsNullOrEmpty(wlanIp))
            {
                string acname;
                string acip;
                if (!hidden.TryGetValue("wlanacname", out acname) || acname == null) acname = "";
                if (!hidden.TryGetValue("wlanacip", out acip) || acip == null) acip = "";
                Dictionary<string, string> qp = new Dictionary<string, string>();
                qp["wlanuserip"] = wlanIp;
                qp["wlanacname"] = acname;
                qp["wlanacip"] = acip;
                string qNorm = UrlEncode(qp);
                if (!candidates.Contains(qNorm)) candidates.Add(qNorm);
            }

            PortalResult lastResult = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                string logoutUrl = baseUri.Scheme + "://" + baseUri.Authority +
                                   "/webdisconn.do?" + candidates[i];
                L("正在提交注销请求... (方案 " + (i + 1) + "/" + candidates.Count + ")");
                string resp = HttpPost(logoutUrl, fields, timeoutSeconds);
                PortalResult result = HtmlTools.ParseResult(resp);
                string text = HtmlTools.StripTags(resp);
                bool success = result.Success ||
                    (text.Contains("成功") &&
                     (text.Contains("下线") || text.Contains("注销") || text.Contains("离线")));
                result.Success = success;
                if (success && string.IsNullOrEmpty(result.Message))
                    result.Message = "已提交注销请求";
                if (success)
                {
                    _lastPage = "";
                    _lastResult = result;
                    return result;
                }
                lastResult = result;
                string msg = result.Message ?? "";
                if (!msg.Contains("非法下线")) break;
            }
            if (lastResult == null)
            {
                lastResult = new PortalResult();
                lastResult.Success = false;
                lastResult.Title = "注销失败";
                lastResult.Message = "注销失败";
            }
            return lastResult;
        }

        public static string UrlEncode(Dictionary<string, string> fields)
        {
            StringBuilder sb = new StringBuilder();
            foreach (KeyValuePair<string, string> kv in fields)
            {
                if (sb.Length > 0) sb.Append('&');
                sb.Append(Uri.EscapeDataString(kv.Key ?? ""));
                sb.Append('=');
                sb.Append(Uri.EscapeDataString(kv.Value ?? "").Replace("%20", "+"));
            }
            return sb.ToString();
        }

        private static string DecodeBytes(byte[] data, string contentType)
        {
            if (data == null) return "";
            List<string> candidates = new List<string>();
            if (!string.IsNullOrEmpty(contentType))
            {
                Match m = Regex.Match(contentType, @"charset\s*=\s*([\w-]+)",
                    RegexOptions.IgnoreCase);
                if (m.Success) candidates.Add(m.Groups[1].Value);
            }
            string head = Encoding.ASCII.GetString(data, 0, Math.Min(4096, data.Length));
            Match mm = Regex.Match(head, @"charset\s*=\s*[""']?([\w-]+)",
                RegexOptions.IgnoreCase);
            if (mm.Success) candidates.Add(mm.Groups[1].Value);
            candidates.Add("utf-8");
            candidates.Add("gb18030");
            foreach (string name in candidates)
            {
                try
                {
                    Encoding enc = Encoding.GetEncoding(name,
                        EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback);
                    return enc.GetString(data);
                }
                catch
                {
                }
            }
            return Encoding.UTF8.GetString(data);
        }

        private string HttpGet(string url, int timeoutSeconds)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "GET";
                req.Proxy = null;
                req.KeepAlive = false;
                req.ServicePoint.Expect100Continue = false;
                req.UserAgent = UserAgent;
                req.Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";
                req.Headers["Accept-Language"] = "zh-CN,zh;q=0.9,en;q=0.6";
                req.CookieContainer = _cookies;
                req.Timeout = timeoutSeconds * 1000;
                req.ReadWriteTimeout = timeoutSeconds * 1000;
                req.AllowAutoRedirect = true;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    if (s != null) s.CopyTo(ms);
                    return DecodeBytes(ms.ToArray(), resp.ContentType);
                }
            }
            catch (WebException ex)
            {
                string body = ReadErrorBody(ex);
                if (body != null) return body;
                throw new PortalException("无法连接门户服务器: " + ex.Message, ex);
            }
            catch (PortalException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new PortalException("请求失败: " + ex.Message, ex);
            }
        }

        private string HttpPost(string url, Dictionary<string, string> fields, int timeoutSeconds)
        {
            byte[] bodyBytes = Encoding.UTF8.GetBytes(UrlEncode(fields));
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
                req.Method = "POST";
                req.Proxy = null;
                req.KeepAlive = false;
                req.ServicePoint.Expect100Continue = false;
                req.UserAgent = UserAgent;
                req.Accept = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";
                req.Headers["Accept-Language"] = "zh-CN,zh;q=0.9,en;q=0.6";
                req.ContentType = "application/x-www-form-urlencoded";
                req.Referer = url;
                Uri u = new Uri(url);
                req.Headers["Origin"] = u.Scheme + "://" + u.Authority;
                req.ContentLength = bodyBytes.Length;
                req.CookieContainer = _cookies;
                req.Timeout = timeoutSeconds * 1000;
                req.ReadWriteTimeout = timeoutSeconds * 1000;
                using (Stream rs = req.GetRequestStream())
                {
                    rs.Write(bodyBytes, 0, bodyBytes.Length);
                }
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (Stream s = resp.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    if (s != null) s.CopyTo(ms);
                    return DecodeBytes(ms.ToArray(), resp.ContentType);
                }
            }
            catch (WebException ex)
            {
                string body = ReadErrorBody(ex);
                if (body != null) return body;
                throw new PortalException("无法连接门户服务器: " + ex.Message, ex);
            }
            catch (PortalException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new PortalException("请求失败: " + ex.Message, ex);
            }
        }

        private static string ReadErrorBody(WebException ex)
        {
            HttpWebResponse resp = ex.Response as HttpWebResponse;
            if (resp == null) return null;
            string contentType = resp.ContentType;
            byte[] body = null;
            try
            {
                using (Stream s = resp.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    if (s != null) s.CopyTo(ms);
                    body = ms.ToArray();
                }
            }
            catch
            {
            }
            finally
            {
                try { resp.Close(); } catch { }
            }
            if (body != null && body.Length > 0) return DecodeBytes(body, contentType);
            return null;
        }
    }
}
