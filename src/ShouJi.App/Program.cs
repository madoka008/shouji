using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace ShouJi.App
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            LaunchOptions options;
            try
            {
                options = LaunchOptions.Parse(args);
                Directory.CreateDirectory(options.DataDirectory);
                AppLog.Init(options.DataDirectory);
            }
            catch (Exception ex)
            {
                MessageBox.Show("随手记无法启动：\n" + ex.Message, "随手记",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 2;
            }

            InstanceIdentity identity = InstanceIdentity.Create(options.DataDirectory);
            Mutex mutex = null;
            bool createdNew = false;
            try
            {
                mutex = new Mutex(true, identity.MutexName, out createdNew);
            }
            catch (Exception ex)
            {
                AppLog.Error("创建单实例互斥量失败", ex);
                MessageBox.Show("随手记无法确认是否已有实例在运行：\n" + ex.Message, "随手记",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 3;
            }

            if (!createdNew)
            {
                mutex.Dispose();
                return SignalExistingInstance(options, identity);
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += OnThreadException;
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

                using (ShouJiApplicationContext context =
                       new ShouJiApplicationContext(options, identity))
                {
                    Application.Run(context);
                }
                return 0;
            }
            catch (Exception ex)
            {
                AppLog.Error("启动失败", ex);
                MessageBox.Show("随手记启动失败：\n" + ex.Message
                                + "\n\n数据目录：" + options.DataDirectory
                                + "\n详细信息写在该目录的 app.log 中。",
                    "随手记", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
            finally
            {
                try { mutex.ReleaseMutex(); } catch { }
                mutex.Dispose();
            }
        }

        private static int SignalExistingInstance(LaunchOptions options, InstanceIdentity identity)
        {
            if (options.Background && !options.Capture)
                return 0;

            string eventName = options.Capture ? identity.ShowCaptureEventName : identity.ShowMainEventName;
            for (int attempt = 0; attempt < 60; attempt++)
            {
                try
                {
                    using (EventWaitHandle handle = EventWaitHandle.OpenExisting(eventName))
                    {
                        handle.Set();
                        return 0;
                    }
                }
                catch (WaitHandleCannotBeOpenedException)
                {
                    Thread.Sleep(40);
                }
                catch (Exception ex)
                {
                    AppLog.Error("唤醒已运行的随手记失败", ex);
                    break;
                }
            }

            MessageBox.Show("随手记已经在运行，但未能唤醒窗口。\n请从系统托盘里的随手记图标打开它。",
                "随手记", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 4;
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            AppLog.Error("UI 线程异常", e.Exception);
            try
            {
                MessageBox.Show("随手记刚刚遇到一个错误：\n" + e.Exception.Message
                                + "\n\n记录已经自动保存。详细信息已写入数据目录的 app.log。",
                    "随手记", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch
            {
            }
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            AppLog.Error("未处理的异常", e.ExceptionObject as Exception);
        }
    }
}
