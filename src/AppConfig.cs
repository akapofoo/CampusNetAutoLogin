using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace CampusNet
{
    internal class AppConfig
    {
        private static readonly object SaveSync = new object();
        private static readonly string ConfigPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.json");

        public string Account = "";
        public string Password = "";
        public string Portal = "10.10.20.2";
        public int Operator = 1; // 0=校园网, 1=中国移动, 2=中国电信 (R3)
        public bool AutoStart = true;
        public bool StartMinimized = true;
        public string ProgramIndex = "jhs71M1793288244";
        public string PageIndex = "ViZvwg1793288269";
        public string LastIp = "";
        public string LastLogin = "";

        public bool HasCredentials
        {
            get
            {
                return !string.IsNullOrEmpty(Account)
                    && !string.IsNullOrEmpty(Password);
            }
        }

        public static string OperatorName(int value)
        {
            switch (value)
            {
                case 0: return "校园网";
                case 2: return "中国电信";
                default: return "中国移动";
            }
        }

        public string OperatorDisplay
        {
            get { return OperatorName(Operator); }
        }

        public static string MaskAccount(string account)
        {
            if (string.IsNullOrEmpty(account))
            {
                return "未设置";
            }
            if (account.Length >= 8)
            {
                return account.Substring(0, 3) + "****" + account.Substring(account.Length - 4);
            }
            return account;
        }

        public static AppConfig Load()
        {
            AppConfig config = new AppConfig();
            try
            {
                if (!File.Exists(ConfigPath))
                {
                    config.Save();
                    return config;
                }

                string json = File.ReadAllText(ConfigPath, Encoding.UTF8);
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                Dictionary<string, object> data =
                    serializer.Deserialize<Dictionary<string, object>>(json);
                if (data == null)
                {
                    return config;
                }

                config.Account = GetString(data, "account", config.Account);
                config.Portal = NormalizePortal(GetString(data, "portal", config.Portal));
                config.Operator = GetInt(data, "operator", config.Operator);
                config.AutoStart = GetBool(data, "auto_start", config.AutoStart);
                config.StartMinimized = GetBool(data, "start_minimized", config.StartMinimized);
                config.ProgramIndex = GetString(data, "program_index", config.ProgramIndex);
                config.PageIndex = GetString(data, "page_index", config.PageIndex);
                config.LastIp = GetString(data, "last_ip", "");
                config.LastLogin = GetString(data, "last_login", "");

                if (data.ContainsKey("password_protected"))
                {
                    config.Password = Unprotect(GetString(data, "password_protected", ""));
                }
                else if (data.ContainsKey("password"))
                {
                    config.Password = GetString(data, "password", config.Password);
                }

                if (config.Operator < 0 || config.Operator > 2)
                {
                    config.Operator = 1;
                }
            }
            catch (Exception ex)
            {
                Logger.Error("读取配置失败，使用默认配置：" + ex.Message);
            }
            return config;
        }

        public void Save()
        {
            lock (SaveSync)
            {
                try
                {
                    Dictionary<string, object> data = new Dictionary<string, object>();
                    data["version"] = 1;
                    data["account"] = Account;
                    data["portal"] = Portal;
                    data["operator"] = Operator;
                    data["auto_start"] = AutoStart;
                    data["start_minimized"] = StartMinimized;
                    data["program_index"] = ProgramIndex;
                    data["page_index"] = PageIndex;
                    data["last_ip"] = LastIp;
                    data["last_login"] = LastLogin;

                    try
                    {
                        data["password_protected"] = Protect(Password);
                    }
                    catch
                    {
                        // Fallback for unusual Windows profiles where DPAPI is unavailable.
                        data["password"] = Password;
                    }

                    JavaScriptSerializer serializer = new JavaScriptSerializer();
                    string json = serializer.Serialize(data);
                    File.WriteAllText(ConfigPath, json, new UTF8Encoding(false));
                }
                catch (Exception ex)
                {
                    Logger.Error("保存配置失败：" + ex.Message);
                }
            }
        }

        public static string NormalizePortal(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "10.10.20.2";
            }
            string portal = value.Trim();
            if (portal.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                portal = portal.Substring(7);
            }
            else if (portal.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                portal = portal.Substring(8);
            }
            int slash = portal.IndexOf('/');
            if (slash >= 0)
            {
                portal = portal.Substring(0, slash);
            }
            if (portal.Length == 0)
            {
                portal = "10.10.20.2";
            }
            return portal;
        }

        private static string Protect(string plain)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(plain ?? "");
            byte[] encrypted = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encrypted);
        }

        private static string Unprotect(string encoded)
        {
            try
            {
                byte[] encrypted = Convert.FromBase64String(encoded);
                byte[] bytes = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return "";
            }
        }

        private static string GetString(Dictionary<string, object> data, string key, string fallback)
        {
            object value;
            if (data.TryGetValue(key, out value) && value != null)
            {
                string text = Convert.ToString(value);
                return string.IsNullOrEmpty(text) ? fallback : text;
            }
            return fallback;
        }

        private static int GetInt(Dictionary<string, object> data, string key, int fallback)
        {
            object value;
            if (data.TryGetValue(key, out value) && value != null)
            {
                int parsed;
                if (int.TryParse(Convert.ToString(value), out parsed))
                {
                    return parsed;
                }
            }
            return fallback;
        }

        private static bool GetBool(Dictionary<string, object> data, string key, bool fallback)
        {
            object value;
            if (data.TryGetValue(key, out value) && value != null)
            {
                bool parsed;
                if (bool.TryParse(Convert.ToString(value), out parsed))
                {
                    return parsed;
                }
            }
            return fallback;
        }
    }

    internal static class AutoStartHelper
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "CampusNetAutoLogin";

        public static bool IsEnabled()
        {
            try
            {
                object value = Registry.GetValue(
                    @"HKEY_CURRENT_USER\" + RunKey, RunName, null);
                return value != null;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsConfigured(string exePath)
        {
            try
            {
                object value = Registry.GetValue(
                    @"HKEY_CURRENT_USER\" + RunKey, RunName, null);
                if (value == null)
                {
                    return false;
                }
                string expected = "\"" + exePath + "\" --autostart";
                return string.Equals(
                    Convert.ToString(value).Trim(),
                    expected,
                    StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        public static void Set(bool enabled, string exePath)
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("无法打开开机启动注册表项");
                }
                if (enabled)
                {
                    key.SetValue(RunName, "\"" + exePath + "\" --autostart");
                }
                else
                {
                    key.DeleteValue(RunName, false);
                }
            }
        }
    }
}
