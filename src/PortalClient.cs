using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace CampusNet
{
    internal enum LoginState
    {
        Online,
        Success,
        AlreadyOnline,
        NotLoggedIn,
        AuthFailed,
        PortalUnreachable,
        NetworkError,
        ConfigError
    }

    internal class LoginOutcome
    {
        public LoginState State;
        public string Message = "";
        public string Ip = "";
        public string Raw = "";

        public bool IsSuccess
        {
            get
            {
                return State == LoginState.Online
                    || State == LoginState.Success
                    || State == LoginState.AlreadyOnline;
            }
        }
    }

    internal class PortalClient
    {
        public const string UserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 " +
            "(KHTML, like Gecko) Chrome/156.0.0.0 Safari/537.36 Edg/156.0.0.0";

        private readonly string _portal;
        private readonly string _hostOnly;
        private readonly CookieContainer _cookies = new CookieContainer();

        public PortalClient(string portal)
        {
            _portal = AppConfig.NormalizePortal(portal);
            _hostOnly = _portal;
            int colon = _hostOnly.IndexOf(':');
            if (colon > 0)
            {
                _hostOnly = _hostOnly.Substring(0, colon);
            }
        }

        public LoginOutcome CheckAndLogin(AppConfig config)
        {
            if (!config.HasCredentials)
            {
                return new LoginOutcome
                {
                    State = LoginState.ConfigError,
                    Message = "请先在设置中填写账号和密码"
                };
            }

            LoginOutcome outcome = new LoginOutcome();
            outcome.Ip = config.LastIp;

            if (IsOnline())
            {
                outcome.State = LoginState.Online;
                outcome.Message = "网络已经连接，无需重复登录";
                return outcome;
            }

            string ip;
            if (!TryGetPortalPage(out ip))
            {
                outcome.State = LoginState.PortalUnreachable;
                outcome.Message = "没有检测到校园网登录页，请确认已连接校园网";
                return outcome;
            }

            if (string.IsNullOrEmpty(ip))
            {
                ip = GetLocalIp();
            }
            if (string.IsNullOrEmpty(ip))
            {
                outcome.State = LoginState.NetworkError;
                outcome.Message = "无法获取本机在校园网中的 IP 地址";
                return outcome;
            }
            outcome.Ip = ip;

            string programIndex = config.ProgramIndex;
            string pageIndex = config.PageIndex;
            Dictionary<string, object> pageConfig;
            if (TryGetPageConfig(ip, out pageConfig))
            {
                string program = GetString(pageConfig, "program_index");
                string page = GetString(pageConfig, "page_index");
                if (!string.IsNullOrEmpty(program))
                {
                    programIndex = program;
                }
                if (!string.IsNullOrEmpty(page))
                {
                    pageIndex = page;
                }
            }

            bool configChanged = false;
            if (config.LastIp != ip)
            {
                config.LastIp = ip;
                configChanged = true;
            }
            if (!string.IsNullOrEmpty(programIndex) && config.ProgramIndex != programIndex)
            {
                config.ProgramIndex = programIndex;
                configChanged = true;
            }
            if (!string.IsNullOrEmpty(pageIndex) && config.PageIndex != pageIndex)
            {
                config.PageIndex = pageIndex;
                configChanged = true;
            }
            if (configChanged)
            {
                config.Save();
            }

            // Dr.COM applies a short cool-down after a logout ("waitsec < 3").
            // Give the portal a moment before the first attempt so a reconnect does
            // not fail on the very first request.
            Logger.Info("等待认证服务就绪…");
            Thread.Sleep(4000);

            LoginOutcome login = DoLogin(config, ip, programIndex, pageIndex);
            login.Ip = ip;

            if (login.State == LoginState.Success || login.State == LoginState.AlreadyOnline)
            {
                Logger.Info("登录请求已发送，等待网络生效…");
                bool wasAlreadyOnline = login.State == LoginState.AlreadyOnline;
                bool online = false;
                for (int i = 0; i < 15; i++)
                {
                    Thread.Sleep(1000);
                    if (IsOnline())
                    {
                        online = true;
                        break;
                    }
                }

                if (online)
                {
                    login.State = LoginState.Success;
                    login.Message = wasAlreadyOnline
                        ? "账号已在线，网络已连接"
                        : "登录成功，网络已连接";
                }
                else if (wasAlreadyOnline)
                {
                    login.State = LoginState.NetworkError;
                    login.Message = "账号显示在线，但网络尚未恢复，稍后会自动重试";
                }
                else
                {
                    // The portal accepted the login. The data network can take a few
                    // more seconds to become usable, so do not report a failure.
                    login.State = LoginState.Success;
                    login.Message = "登录成功，网络正在生效";
                }

                config.LastLogin = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                config.LastIp = ip;
                config.Save();
            }

            return login;
        }

        public LoginOutcome CheckOnly()
        {
            if (IsOnline())
            {
                return new LoginOutcome
                {
                    State = LoginState.Online,
                    Message = "网络已经连接"
                };
            }

            string ip;
            if (TryGetPortalPage(out ip))
            {
                return new LoginOutcome
                {
                    State = LoginState.NotLoggedIn,
                    Message = "已连接校园网，但当前尚未登录",
                    Ip = ip
                };
            }

            return new LoginOutcome
            {
                State = LoginState.PortalUnreachable,
                Message = "没有检测到校园网登录页，请确认已连接校园网"
            };
        }

        public bool IsOnline()
        {
            string[] urls = { "http://www.baidu.com/", "http://www.163.com/" };
            foreach (string url in urls)
            {
                try
                {
                    HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                    request.Proxy = null;
                    request.Timeout = 3500;
                    request.ReadWriteTimeout = 3500;
                    request.UserAgent = UserAgent;
                    request.KeepAlive = false;
                    request.AllowAutoRedirect = true;

                    using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                    {
                        if ((int)response.StatusCode != 200)
                        {
                            continue;
                        }
                        string body = ReadLimited(response, 24576);
                        if (url.IndexOf("baidu", StringComparison.OrdinalIgnoreCase) >= 0
                            && body.IndexOf("baidu", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                        if (url.IndexOf("163", StringComparison.OrdinalIgnoreCase) >= 0
                            && body.IndexOf("163", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            return true;
                        }
                    }
                }
                catch
                {
                }
            }
            return false;
        }

        private bool TryGetPortalPage(out string ip)
        {
            ip = "";
            string[] paths = { "/a79.htm", "/" };
            foreach (string path in paths)
            {
                int status;
                byte[] data = HttpGet(
                    "http://" + _portal + path, 6000, null, out status);
                if (data == null || data.Length == 0 || status != 200)
                {
                    continue;
                }

                string html = DecodeSmart(data);
                string candidate = ExtractIp(html);
                if (!string.IsNullOrEmpty(candidate))
                {
                    ip = candidate;
                    return true;
                }
                if (html.IndexOf("Dr.COM", StringComparison.OrdinalIgnoreCase) >= 0
                    || html.IndexOf("v46ip", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    // The portal is reachable even if this particular page had no IP.
                    return true;
                }
            }
            return false;
        }

        private bool TryGetPageConfig(string ip, out Dictionary<string, object> pageConfig)
        {
            pageConfig = null;
            try
            {
                string encodedIp = Convert.ToBase64String(Encoding.ASCII.GetBytes(ip));
                string url = "http://" + _portal + ":803/eportal/portal/page/loadConfig"
                    + "?callback=dr1003&program_index=&wlan_vlan_id=0"
                    + "&wlan_user_ip=" + Uri.EscapeDataString(encodedIp)
                    + "&wlan_user_ipv6=&wlan_user_ssid=&wlan_user_areaid="
                    + "&wlan_ac_ip=&wlan_ap_mac=&gw_id=";

                int status;
                byte[] data = HttpGet(url, 5000, "http://" + _portal + "/a79.htm", out status);
                if (data == null || status != 200)
                {
                    return false;
                }

                Dictionary<string, object> parsed = ParseJson(DecodeSmart(data));
                if (parsed == null)
                {
                    return false;
                }
                pageConfig = parsed;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private LoginOutcome DoLogin(
            AppConfig config, string ip, string programIndex, string pageIndex)
        {
            LoginOutcome outcome = new LoginOutcome();
            try
            {
                StringBuilder query = new StringBuilder();
                Append(query, "callback", "dr1003");
                Append(query, "DDDDD", config.Account);
                Append(query, "upass", config.Password);
                Append(query, "0MKKey", "123456");
                Append(query, "R1", "0");
                Append(query, "R2", "");
                Append(query, "R3", config.Operator.ToString(CultureInfo.InvariantCulture));
                Append(query, "R6", "0");
                Append(query, "para", "00");
                Append(query, "v6ip", "");
                Append(query, "R7", "0");
                Append(query, "user_account", config.Account);
                Append(query, "user_password", config.Password);
                Append(query, "wlan_user_ip", ip);
                Append(query, "wlan_user_ipv6", "");
                Append(query, "authex_enable", "");
                Append(query, "wlan_user_mac", "000000000000");
                Append(query, "wlan_ac_name", "");
                Append(query, "jsVersion", "4.5.1");
                Append(query, "terminal_type", "1");
                Append(query, "lang", "zh-cn");
                Append(query, "user_agent", UserAgent);
                Append(query, "enable_r3", "1");
                Append(query, "mac_type", "0");
                Append(query, "rcn", "");
                Append(query, "operate", "portal_login");
                Append(query, "business_type", "1");
                Append(query, "program_index", programIndex);
                Append(query, "page_index", pageIndex);
                Append(query, "v", new Random().Next(1000, 9999).ToString(CultureInfo.InvariantCulture));

                string url = "http://" + _portal + "/drcom/login?" + query.ToString();
                LoginOutcome last = null;
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    int status;
                    byte[] data = HttpGet(
                        url, 10000, "http://" + _portal + "/a79.htm", out status);
                    if (data == null || data.Length == 0)
                    {
                        outcome.State = LoginState.NetworkError;
                        outcome.Message = "登录请求没有收到回应，请检查校园网连接";
                        return outcome;
                    }

                    last = ParseLoginResponse(DecodeSmart(data));
                    if (last.State == LoginState.AuthFailed && IsWaitSec(last.Message))
                    {
                        int seconds = ParseWaitSeconds(last.Message);
                        Logger.Info("认证服务器要求等待 " + seconds + " 秒，稍后重试");
                        Thread.Sleep(Math.Min(20, seconds + 2) * 1000);
                        continue;
                    }
                    return last;
                }

                if (last != null)
                {
                    last.State = LoginState.NetworkError;
                    last.Message = "认证服务器要求稍等，程序会自动重试";
                    return last;
                }
                outcome.State = LoginState.NetworkError;
                outcome.Message = "登录失败，请稍后重试";
                return outcome;
            }
            catch (Exception ex)
            {
                outcome.State = LoginState.NetworkError;
                outcome.Message = "登录时发生网络错误：" + ex.Message;
                return outcome;
            }
        }

        private static LoginOutcome ParseLoginResponse(string text)
        {
            LoginOutcome outcome = new LoginOutcome();
            outcome.Raw = text;
            Dictionary<string, object> json = ParseJson(text);
            if (json == null)
            {
                outcome.State = LoginState.NetworkError;
                outcome.Message = "登录接口返回了无法识别的内容";
                return outcome;
            }

            string result = GetString(json, "result");
            string msga = GetString(json, "msga");
            string msg = GetString(json, "msg");

            if (result == "1" || string.Equals(result, "ok", StringComparison.OrdinalIgnoreCase))
            {
                outcome.State = LoginState.Success;
                outcome.Message = "登录成功";
                return outcome;
            }

            if ((msga != null && msga.IndexOf("online", StringComparison.OrdinalIgnoreCase) >= 0)
                || (msg != null && msg.IndexOf("在线", StringComparison.Ordinal) >= 0))
            {
                outcome.State = LoginState.AlreadyOnline;
                outcome.Message = "账号已经在线";
                return outcome;
            }

            outcome.State = LoginState.AuthFailed;
            if (!string.IsNullOrEmpty(msga))
            {
                outcome.Message = msga;
            }
            else if (!string.IsNullOrEmpty(msg))
            {
                outcome.Message = TranslateMessageCode(msg);
            }
            else
            {
                outcome.Message = "登录失败，请检查账号、密码和运营商";
            }
            return outcome;
        }

        private static bool IsWaitSec(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return false;
            }
            string lower = message.ToLowerInvariant();
            return lower.IndexOf("waitsec", StringComparison.Ordinal) >= 0
                || lower.IndexOf("error5", StringComparison.Ordinal) >= 0;
        }

        private static int ParseWaitSeconds(string message)
        {
            int seconds = 5;
            Match match = Regex.Match(
                message ?? "", @"waitsec\s*<\s*(\d+)", RegexOptions.IgnoreCase);
            if (match.Success)
            {
                int parsed;
                if (int.TryParse(match.Groups[1].Value, out parsed))
                {
                    seconds = Math.Max(3, parsed);
                }
            }
            return seconds;
        }

        private static string TranslateMessageCode(string code)
        {
            switch (code)
            {
                case "1": return "账号已在线或登录受限";
                case "2": return "账号或密码错误";
                case "3": return "账号被锁定，请稍后再试";
                case "4": return "账号余额不足";
                case "5": return "账号已过期";
                case "6": return "运营商选择不正确";
                default: return "登录失败（代码 " + code + "）";
            }
        }

        private string GetLocalIp()
        {
            try
            {
                IPAddress portalAddress;
                if (!IPAddress.TryParse(_hostOnly, out portalAddress))
                {
                    IPAddress[] addresses = Dns.GetHostAddresses(_hostOnly);
                    portalAddress = null;
                    foreach (IPAddress address in addresses)
                    {
                        if (address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            portalAddress = address;
                            break;
                        }
                    }
                }
                if (portalAddress == null)
                {
                    return "";
                }

                using (Socket socket = new Socket(
                    AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    socket.Connect(new IPEndPoint(portalAddress, 80));
                    IPEndPoint local = socket.LocalEndPoint as IPEndPoint;
                    return local == null ? "" : local.Address.ToString();
                }
            }
            catch
            {
                return "";
            }
        }

        private static string ExtractIp(string html)
        {
            string[] patterns =
            {
                @"v46ip\s*=\s*'([^']+)'",
                @"v46ip\s*=\s*""([^""]+)""",
                @"v4ip\s*=\s*'([^']+)'",
                @"v4ip\s*=\s*""([^""]+)""",
                @"ss5\s*=\s*'([^']+)'",
                @"ss5\s*=\s*""([^""]+)"""
            };

            foreach (string pattern in patterns)
            {
                Match match = Regex.Match(html, pattern, RegexOptions.IgnoreCase);
                if (!match.Success)
                {
                    continue;
                }
                string value = match.Groups[1].Value.Trim();
                IPAddress address;
                if (!IPAddress.TryParse(value, out address))
                {
                    continue;
                }
                if (value == "0.0.0.0" || value.StartsWith("127."))
                {
                    continue;
                }
                return value;
            }
            return "";
        }

        private byte[] HttpGet(string url, int timeoutMs, string referer, out int status)
        {
            status = 0;
            try
            {
                HttpWebRequest request = (HttpWebRequest)WebRequest.Create(url);
                request.Proxy = null;
                request.Timeout = timeoutMs;
                request.ReadWriteTimeout = timeoutMs;
                request.UserAgent = UserAgent;
                request.KeepAlive = false;
                request.CookieContainer = _cookies;
                request.AutomaticDecompression =
                    DecompressionMethods.GZip | DecompressionMethods.Deflate;
                request.Headers["Accept-Language"] = "zh-CN,zh;q=0.9";
                if (!string.IsNullOrEmpty(referer))
                {
                    request.Referer = referer;
                }

                using (HttpWebResponse response = (HttpWebResponse)request.GetResponse())
                {
                    status = (int)response.StatusCode;
                    using (Stream stream = response.GetResponseStream())
                    {
                        if (stream == null)
                        {
                            return new byte[0];
                        }
                        using (MemoryStream memory = new MemoryStream())
                        {
                            byte[] buffer = new byte[8192];
                            int read;
                            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                            {
                                memory.Write(buffer, 0, read);
                            }
                            return memory.ToArray();
                        }
                    }
                }
            }
            catch (WebException ex)
            {
                if (ex.Response is HttpWebResponse)
                {
                    status = (int)((HttpWebResponse)ex.Response).StatusCode;
                }
                Logger.Warn("访问登录服务失败：" + SafeUrl(url) + "（" + ex.Message + "）");
                return null;
            }
            catch (Exception ex)
            {
                Logger.Warn("访问登录服务失败：" + SafeUrl(url) + "（" + ex.Message + "）");
                return null;
            }
        }

        private static string ReadLimited(HttpWebResponse response, int maxBytes)
        {
            using (Stream stream = response.GetResponseStream())
            {
                if (stream == null)
                {
                    return "";
                }
                using (MemoryStream memory = new MemoryStream())
                {
                    byte[] buffer = new byte[4096];
                    int total = 0;
                    int read;
                    while (total < maxBytes
                        && (read = stream.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        memory.Write(buffer, 0, read);
                        total += read;
                    }
                    return DecodeSmart(memory.ToArray());
                }
            }
        }

        private static string DecodeSmart(byte[] data)
        {
            try
            {
                UTF8Encoding strict = new UTF8Encoding(false, true);
                return strict.GetString(data);
            }
            catch
            {
                try
                {
                    return Encoding.GetEncoding(936).GetString(data);
                }
                catch
                {
                    return Encoding.UTF8.GetString(data);
                }
            }
        }

        private static Dictionary<string, object> ParseJson(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }
            int start = text.IndexOf('{');
            int end = text.LastIndexOf('}');
            if (start < 0 || end <= start)
            {
                return null;
            }
            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                return serializer.Deserialize<Dictionary<string, object>>(
                    text.Substring(start, end - start + 1));
            }
            catch
            {
                return null;
            }
        }

        private static string GetString(Dictionary<string, object> data, string key)
        {
            object value;
            if (data != null && data.TryGetValue(key, out value) && value != null)
            {
                return Convert.ToString(value);
            }
            return "";
        }

        private static void Append(StringBuilder builder, string key, string value)
        {
            builder.Append(key);
            builder.Append('=');
            builder.Append(Uri.EscapeDataString(value ?? ""));
            builder.Append('&');
        }

        private static string SafeUrl(string url)
        {
            int query = url.IndexOf('?');
            return query >= 0 ? url.Substring(0, query) : url;
        }
    }
}
