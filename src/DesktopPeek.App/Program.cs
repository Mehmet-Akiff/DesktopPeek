namespace DesktopPeek.App;

internal static class AppLog
{
    private static readonly object LockObj = new();
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DesktopPeek",
        "desktoppeek.log");

    public static void Info(string message) => Write("INFO", message);
    public static void Error(string message) => Write("ERROR", message);

    private static void Write(string level, string message)
    {
        try
        {
            lock (LockObj)
            {
                var dir = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                File.AppendAllText(LogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Never crash the tray utility because of logging.
        }
    }
}

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, "DesktopPeek_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            AppLog.Info("Second instance exited (mutex already held).");
            return;
        }

        Application.ThreadException += (_, e) => AppLog.Error($"UI ThreadException: {e.Exception}");
        AppDomain.CurrentDomain.UnhandledException += (_, e) => AppLog.Error($"UnhandledException: {e.ExceptionObject}");

        AppLog.Info($"DesktopPeek starting (PID={Environment.ProcessId}).");
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
        AppLog.Info("DesktopPeek exited cleanly.");
    }
}
