using System;
using System.Threading;
using System.Windows.Forms;

namespace CampusNet
{
    internal static class Program
    {
        public const string AppTitle = "校园网自动登录";
        public const int WM_SHOWME = 0x8001; // WM_APP + 1

#if CLEAN_BUILD
        private const string MutexName = @"Local\CampusNetAutoLogin_Clean";
#else
        private const string MutexName = @"Local\CampusNetAutoLogin";
#endif

        [STAThread]
        private static void Main(string[] args)
        {
            Logger.Init(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.log"));
            Logger.Info("进程启动，参数：" + string.Join(" ", args));

            bool autostart = false;
            foreach (string a in args)
            {
                if (string.Equals(a, "--autostart", StringComparison.OrdinalIgnoreCase))
                {
                    autostart = true;
                }
            }

            bool created;
            using (Mutex mutex = new Mutex(true, MutexName, out created))
            {
                Logger.Info("单实例检查：" + (created ? "首个实例" : "已有实例在运行"));
                if (!created)
                {
                    IntPtr existing = Native.FindWindow(null, AppTitle);
                    if (existing != IntPtr.Zero)
                    {
                        Native.PostMessage(existing, WM_SHOWME, IntPtr.Zero, IntPtr.Zero);
                    }
                    return;
                }

                try
                {
                    Native.SetProcessDPIAware();
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);

                    AppConfig config = AppConfig.Load();
                    Logger.Info("配置已加载，准备显示界面");
                    Application.Run(new MainForm(config, autostart));
                    Logger.Info("界面已退出");
                }
                catch (Exception ex)
                {
                    Logger.Error("启动失败：" + ex);
                    MessageBox.Show(
                        "程序启动失败：\n" + ex.Message,
                        AppTitle,
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                finally
                {
                    try
                    {
                        mutex.ReleaseMutex();
                    }
                    catch
                    {
                    }
                }
            }
        }
    }
}
