using System.ComponentModel;
using System.Diagnostics;

namespace ShutdownTimer.Core
{
    internal enum ShutdownStatus { Success, NothingScheduled, AlreadyScheduled, Failed }

    internal readonly record struct ShutdownResult(ShutdownStatus Status, int ExitCode = 0);

    internal interface IShutdownService
    {
        ShutdownResult Schedule(int seconds);
        ShutdownResult Cancel();
    }

    /// <summary>Runs shutdown.exe directly and decides by exit code, so it works on any Windows language.</summary>
    internal sealed class WindowsShutdownService : IShutdownService
    {
        internal const int ErrorNoShutdownInProgress = 1116;
        internal const int ErrorShutdownIsScheduled = 1190;

        private readonly Func<string[], int> _run;

        public WindowsShutdownService() : this(RunShutdownExe) { }

        /// <param name="run">Runs shutdown.exe with the given arguments and returns its exit code.</param>
        internal WindowsShutdownService(Func<string[], int> run) => _run = run;

        public ShutdownResult Schedule(int seconds)
        {
            // Zero would switch the computer off immediately.
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seconds);
            return Execute("/s", "/t", seconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        public ShutdownResult Cancel() => Execute("/a");

        private ShutdownResult Execute(params string[] arguments)
        {
            int code;
            try
            {
                code = _run(arguments);
            }
            catch (Win32Exception ex)
            {
                code = ex.NativeErrorCode;
                return new(ShutdownStatus.Failed, code);
            }

            return new(code switch
            {
                0 => ShutdownStatus.Success,
                ErrorNoShutdownInProgress => ShutdownStatus.NothingScheduled,
                ErrorShutdownIsScheduled => ShutdownStatus.AlreadyScheduled,
                _ => ShutdownStatus.Failed,
            }, code);
        }

        private static int RunShutdownExe(string[] arguments)
        {
            var info = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "shutdown.exe"), arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var process = Process.Start(info)!;
            process.WaitForExit();
            return process.ExitCode;
        }
    }
}
