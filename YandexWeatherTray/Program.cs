using Microsoft.Win32;

namespace YandexWeatherTray;

internal static class Program
{
    private const string AppName = "YandexWeatherTray";

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        if (args.Any(arg => string.Equals(arg, "--install-startup", StringComparison.OrdinalIgnoreCase)))
        {
            StartupManager.Install(Application.ExecutablePath);
            return;
        }

        if (args.Any(arg => string.Equals(arg, "--remove-startup", StringComparison.OrdinalIgnoreCase)))
        {
            StartupManager.Remove();
            return;
        }

        using var app = new TrayApplicationContext();
        Application.Run(app);
    }

    internal static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static bool IsInstalled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var value = key?.GetValue(AppName) as string;
            return !string.IsNullOrWhiteSpace(value);
        }

        public static void Install(string? executablePath = null)
        {
            var exePath = executablePath;
            if (string.IsNullOrWhiteSpace(exePath))
            {
                exePath = Environment.ProcessPath;
            }

            if (string.IsNullOrWhiteSpace(exePath))
            {
                exePath = Application.ExecutablePath;
            }

            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

            key.SetValue(AppName, Quote(exePath));
        }

        public static void Remove()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            key?.DeleteValue(AppName, throwOnMissingValue: false);
        }

        private static string Quote(string value) => $"\"{value}\"";
    }
}
