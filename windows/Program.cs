using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace TypingDragon
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);

            if (args.Length != 0 && args[0] == "--self-test")
                return PetChecks.Run(args.Length > 1 ? args[1] : null);

            try
            {
                bool firstInstance;
                using (var instance = new Mutex(false, @"Local\VibecodingTypingDragon", out firstInstance))
                {
                    if (firstInstance)
                    {
                        using (var window = new PetWindow())
                            Application.Run(window);
                    }
                }
                return 0;
            }
            catch (Exception exception)
            {
                MessageBox.Show("桌宠启动或运行失败。\r\n\r\n" + exception.Message,
                    "奶龙桌宠", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
    }
}
