using ShutdownTimer.Core;

namespace ShutdownTimer
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new Form1(new WindowsShutdownService(), SettingsStore.Default()));
        }
    }
}
