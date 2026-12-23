using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace XccWifi
{
    public static class ServiceStartupManager
    {
        public const string ServiceName = "XccWifiClientSvc";
        public const string DisplayName = "XccWifiClient High Priority Startup";

        private const string MachineRegistryPath = @"Software\XccWifiClient";
        private const string ConfigPathValueName = "ServiceConfigPath";

        public static string ResultFile
        {
            get { return Path.Combine(ConfigStore.ConfigDir, "service_result.txt"); }
        }

        private static string LogFile
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "XCCWifiClient", "service.log");
            }
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool IsInstalled()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Services\" + ServiceName, false))
                {
                    return key != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool HasWlanDependency()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Services\" + ServiceName, false))
                {
                    if (key == null) return false;
                    object value = key.GetValue("DependOnService");
                    string[] deps = value as string[];
                    if (deps != null)
                    {
                        foreach (string dep in deps)
                        {
                            if (string.Equals(dep, "WlanSvc", StringComparison.OrdinalIgnoreCase))
                                return true;
                        }
                    }
                    string single = value as string;
                    if (single != null)
                    {
                        return single.IndexOf("WlanSvc", StringComparison.OrdinalIgnoreCase) >= 0;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static bool IsWlanServiceRunning()
        {
            try
            {
                using (ServiceController controller = new ServiceController("WlanSvc"))
                {
                    return controller.Status == ServiceControllerStatus.Running;
                }
            }
            catch
            {
                return false;
            }
        }

        public static string GetRegisteredConfigPath()
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(MachineRegistryPath, false))
                {
                    if (key == null) return "";
                    object value = key.GetValue(ConfigPathValueName);
                    return value == null ? "" : value.ToString();
                }
            }
            catch
            {
                return "";
            }
        }

        public static void WriteResultFile(bool ok, string message)
        {
            try
            {
                Directory.CreateDirectory(ConfigStore.ConfigDir);
                File.WriteAllText(ResultFile, (ok ? "OK: " : "ERROR: ") + (message ?? ""),
                    new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static void RunService()
        {
            ServiceBase.Run(new XccWifiService());
        }

        public static bool InstallFromCurrentUser(out string message)
        {
            message = "";
            if (!IsAdministrator())
            {
                message = "需要管理员权限";
                return false;
            }
            try
            {
                AppConfig cfg = ConfigStore.Load();
                if (string.IsNullOrEmpty(cfg.Account) ||
                    string.IsNullOrEmpty(cfg.PasswordProtected))
                {
                    message = "缺少已保存的账号或密码。请先在客户端填写账号、勾选“记住密码”并成功登录一次。";
                    return false;
                }
                string password;
                try
                {
                    password = ConfigStore.DecryptPassword(cfg.PasswordProtected);
                }
                catch (Exception ex)
                {
                    message = "无法读取当前用户保存的密码: " + ex.Message;
                    return false;
                }
                cfg.ServicePasswordProtected = ConfigStore.EncryptPasswordMachine(password);
                cfg.HighPriorityStartup = true;
                ConfigStore.Save(cfg);

                try
                {
                    using (RegistryKey key = Registry.LocalMachine.CreateSubKey(MachineRegistryPath))
                    {
                        if (key == null)
                        {
                            message = "无法写入服务配置注册表";
                            CleanupMachinePassword();
                            return false;
                        }
                        key.SetValue(ConfigPathValueName, ConfigStore.ConfigFile,
                            RegistryValueKind.String);
                    }
                }
                catch (Exception ex)
                {
                    message = "写入服务配置路径失败: " + ex.Message;
                    CleanupMachinePassword();
                    return false;
                }

                string exe = Assembly.GetExecutingAssembly().Location;
                RunSc("stop " + ServiceName);
                Thread.Sleep(600);
                RunSc("delete " + ServiceName);
                for (int i = 0; i < 25 && IsInstalled(); i++) Thread.Sleep(200);
                TryDeleteOldExecutable();

                string createArgs = "create " + ServiceName + " binPath= " +
                    "\"\\\"" + exe + "\\\" --service\"" +
                    " start= auto depend= WlanSvc DisplayName= \"" + DisplayName + "\"";
                ScResult created = RunSc(createArgs);
                if (created.ExitCode != 0)
                {
                    message = "创建服务失败: " + created.Output;
                    CleanupMachinePassword();
                    return false;
                }
                RunSc("description " + ServiceName +
                    " \"XccWifiClient high-priority startup service: automatic portal login at boot / lock screen.\"");
                RunSc("failure " + ServiceName +
                    " reset= 86400 actions= restart/5000/restart/5000/restart/5000");

                ScResult started = RunSc("start " + ServiceName);
                if (started.ExitCode != 0 && started.ExitCode != 1056)
                {
                    message = "启动服务失败: " + started.Output;
                    RunSc("delete " + ServiceName);
                    CleanupMachinePassword();
                    return false;
                }
                message = "高优先级自启服务已安装并启动。";
                return true;
            }
            catch (Exception ex)
            {
                message = "安装服务异常: " + ex.Message;
                return false;
            }
        }

        public static bool Uninstall(out string message)
        {
            message = "";
            if (!IsAdministrator())
            {
                message = "需要管理员权限";
                return false;
            }
            try
            {
                RunSc("stop " + ServiceName);
                Thread.Sleep(700);
                ScResult deleted = RunSc("delete " + ServiceName);
                for (int i = 0; i < 20 && IsInstalled(); i++) Thread.Sleep(250);
                if (IsInstalled())
                {
                    message = "删除服务失败: " + deleted.Output;
                    return false;
                }
                try
                {
                    using (RegistryKey key = Registry.LocalMachine.OpenSubKey(MachineRegistryPath, true))
                    {
                        if (key != null) key.DeleteValue(ConfigPathValueName, false);
                    }
                }
                catch
                {
                }
                CleanupMachinePassword();
                message = "高优先级自启服务已卸载。";
                return true;
            }
            catch (Exception ex)
            {
                message = "卸载服务异常: " + ex.Message;
                return false;
            }
        }

        private static void CleanupMachinePassword()
        {
            try
            {
                AppConfig cfg = ConfigStore.Load();
                cfg.ServicePasswordProtected = "";
                cfg.HighPriorityStartup = false;
                ConfigStore.Save(cfg);
            }
            catch
            {
            }
        }

        private static void TryDeleteOldExecutable()
        {
            try
            {
                string old = Assembly.GetExecutingAssembly().Location + ".old";
                if (!File.Exists(old)) return;
                for (int i = 0; i < 20; i++)
                {
                    try
                    {
                        File.Delete(old);
                        return;
                    }
                    catch
                    {
                        Thread.Sleep(300);
                    }
                }
            }
            catch
            {
            }
        }

        private class ScResult
        {
            public int ExitCode;
            public string Output = "";
        }

        private static ScResult RunSc(string arguments)
        {
            ScResult result = new ScResult();
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("sc.exe", arguments);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    if (p == null)
                    {
                        result.ExitCode = -1;
                        return result;
                    }
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit();
                    result.ExitCode = p.ExitCode;
                    result.Output = (stdout + " " + stderr).Trim();
                }
            }
            catch (Exception ex)
            {
                result.ExitCode = -1;
                result.Output = ex.Message;
            }
            return result;
        }

        public static void ServiceLog(string message)
        {
            try
            {
                string path = LogFile;
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                if (File.Exists(path) && new FileInfo(path).Length > 2 * 1024 * 1024)
                    File.WriteAllText(path, "");
                File.AppendAllText(path,
                    "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " +
                    (message ?? "") + Environment.NewLine, new UTF8Encoding(false));
            }
            catch
            {
            }
        }

        public static string MaskAccount(string account)
        {
            account = (account ?? "").Trim();
            if (account.Length == 0) return "";
            if (account.Length <= 2) return new string('*', account.Length);
            if (account.Length <= 4)
                return account.Substring(0, 1) + new string('*', account.Length - 1);
            return account.Substring(0, 2) +
                   new string('*', account.Length - 4) +
                   account.Substring(account.Length - 2);
        }

        public static string Redact(string text, string account)
        {
            if (string.IsNullOrEmpty(text)) return "";
            account = (account ?? "").Trim();
            if (account.Length >= 2)
                text = text.Replace(account, MaskAccount(account));
            return text;
        }
    }

    public class XccWifiService : ServiceBase
    {
        private Thread _worker;
        private volatile bool _stopping;

        public XccWifiService()
        {
            ServiceName = ServiceStartupManager.ServiceName;
            CanStop = true;
            CanPauseAndContinue = false;
            AutoLog = false;
        }

        protected override void OnStart(string[] args)
        {
            _stopping = false;
            _worker = new Thread(WorkerLoop);
            _worker.IsBackground = true;
            _worker.Start();
        }

        protected override void OnStop()
        {
            _stopping = true;
            try { if (_worker != null) _worker.Join(5000); }
            catch { }
        }

        private void WorkerLoop()
        {
            ServiceStartupManager.ServiceLog("高优先级服务已启动。");
            DateTime nextRun = DateTime.MinValue;
            DateTime wlanWaitStart = DateTime.UtcNow;
            bool wlanWaitLogged = false;
            while (!_stopping)
            {
                try
                {
                    string configPath = ServiceStartupManager.GetRegisteredConfigPath();
                    if (!string.IsNullOrEmpty(configPath))
                    {
                        ConfigStore.ConfigFile = configPath;
                        string dir = Path.GetDirectoryName(configPath);
                        if (!string.IsNullOrEmpty(dir)) ConfigStore.ConfigDir = dir;
                    }
                    AppConfig cfg = ConfigStore.Load();
                    if (cfg != null && cfg.AutoMonitor &&
                        !string.IsNullOrEmpty(cfg.Account) &&
                        !string.IsNullOrEmpty(cfg.ServicePasswordProtected))
                    {
                        double interval = Math.Max(0.1, cfg.MonitorIntervalMinutes) * 60.0;
                        if (!ServiceStartupManager.IsWlanServiceRunning() &&
                            (DateTime.UtcNow - wlanWaitStart).TotalSeconds < 60.0)
                        {
                            if (!wlanWaitLogged)
                            {
                                ServiceStartupManager.ServiceLog(
                                    "等待 WLAN AutoConfig (WlanSvc) 服务就绪...");
                                wlanWaitLogged = true;
                            }
                            nextRun = DateTime.UtcNow;
                        }
                        else if (DateTime.UtcNow >= nextRun)
                        {
                            string password = "";
                            try
                            {
                                password = ConfigStore.DecryptPasswordMachine(
                                    cfg.ServicePasswordProtected);
                            }
                            catch (Exception ex)
                            {
                                ServiceStartupManager.ServiceLog("无法解密服务密码: " + ex.Message);
                            }
                            if (password.Length > 0)
                            {
                                string account = cfg.Account.Trim();
                                ServiceStartupManager.ServiceLog(
                                    "开始锁屏/后台自动检测（账号 " +
                                    ServiceStartupManager.MaskAccount(account) + "）。");
                                RecoveryResult result = NetworkTools.AutoRecover(
                                    cfg.Url, account, password,
                                    delegate(string msg)
                                    {
                                        ServiceStartupManager.ServiceLog(
                                            ServiceStartupManager.Redact(msg, account));
                                    },
                                    NetworkTools.WifiConnectRetries, 1500);
                                if (result != null && (result.Action == "online" || result.Success))
                                {
                                    nextRun = DateTime.UtcNow.AddSeconds(interval);
                                }
                                else
                                {
                                    // 开机初期网络可能尚未就绪，失败后最多 60 秒重试一次
                                    nextRun = DateTime.UtcNow.AddSeconds(Math.Min(interval, 60.0));
                                }
                            }
                            else
                            {
                                nextRun = DateTime.UtcNow.AddSeconds(Math.Min(interval, 60.0));
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    ServiceStartupManager.ServiceLog("服务循环异常: " + ex.Message);
                }
                SleepStop(1000);
            }
            ServiceStartupManager.ServiceLog("高优先级服务已停止。");
        }

        private void SleepStop(int milliseconds)
        {
            int waited = 0;
            while (waited < milliseconds && !_stopping)
            {
                int slice = Math.Min(100, milliseconds - waited);
                Thread.Sleep(slice);
                waited += slice;
            }
        }
    }
}
