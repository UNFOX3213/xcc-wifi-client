using System;
using System.Net;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace XccWifi
{
    public static class Program
    {
        [STAThread]
        public static void Main(string[] args)
        {
            try
            {
                string oldExe = System.Reflection.Assembly.GetExecutingAssembly().Location + ".old";
                if (System.IO.File.Exists(oldExe)) System.IO.File.Delete(oldExe);
            }
            catch
            {
            }
            bool serviceMode = false;
            bool installService = false;
            bool uninstallService = false;
            bool startup = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--startup", StringComparison.OrdinalIgnoreCase))
                        startup = true;
                    if (string.Equals(arg, "--service", StringComparison.OrdinalIgnoreCase))
                        serviceMode = true;
                    if (string.Equals(arg, "--install-service", StringComparison.OrdinalIgnoreCase))
                        installService = true;
                    if (string.Equals(arg, "--uninstall-service", StringComparison.OrdinalIgnoreCase))
                        uninstallService = true;
                }
            }
            if (serviceMode)
            {
                ServiceStartupManager.RunService();
                return;
            }
            if (installService)
            {
                string message;
                bool ok = ServiceStartupManager.InstallFromCurrentUser(out message);
                ServiceStartupManager.WriteResultFile(ok, message);
                Environment.ExitCode = ok ? 0 : 1;
                return;
            }
            if (uninstallService)
            {
                string message;
                bool ok = ServiceStartupManager.Uninstall(out message);
                ServiceStartupManager.WriteResultFile(ok, message);
                Environment.ExitCode = ok ? 0 : 1;
                return;
            }
            try
            {
                ServicePointManager.SecurityProtocol =
                    (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls;
            }
            catch
            {
            }
            try
            {
                ServicePointManager.Expect100Continue = false;
            }
            catch
            {
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "XccWifiClient_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    // 已有实例在运行（包括开机自启后隐藏到托盘的实例）：唤醒它显示主界面
                    try
                    {
                        using (EventWaitHandle existing =
                            EventWaitHandle.OpenExisting("XccWifiClient_ShowWindow"))
                        {
                            existing.Set();
                        }
                    }
                    catch
                    {
                    }
                    return;
                }
                using (EventWaitHandle showEvent = new EventWaitHandle(false,
                    EventResetMode.AutoReset, "XccWifiClient_ShowWindow"))
                {
                    Application app = new Application();
                    app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                    app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
                    {
                        try
                        {
                            MessageBox.Show("发生未处理的异常：\n" + e.Exception.Message,
                                "西昌学院校园网认证", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                        catch
                        {
                        }
                        e.Handled = true;
                    };
                    MainWindow window = new MainWindow(startup, showEvent);
                    if (!startup) window.Show();
                    app.Run();
                }
            }
        }
    }
}
