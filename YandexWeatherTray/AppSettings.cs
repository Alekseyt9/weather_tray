using System.Text.Json;

namespace YandexWeatherTray;

internal sealed class AppSettings
{
    private const string SettingsFileName = "settings.json";

    public string WeatherUrl { get; set; } = "https://yandex.ru/pogoda/ru/moscow/month";
    public int Width { get; set; } = 1100;
    public int Height { get; set; } = 820;
    public bool HideOnDeactivate { get; set; } = true;

    public static AppSettings Load()
    {
        var path = GetSettingsPath();
        if (!File.Exists(path))
        {
            var defaults = new AppSettings();
            defaults.Save(path);
            return defaults;
        }

        try
        {
            var json = File.ReadAllText(path);
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    private void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(path, json);
    }

    private static string GetSettingsPath()
    {
        return Path.Combine(GetAppDataDirectory(), SettingsFileName);
    }

    public static string GetAppDataDirectory()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        return Path.Combine(appData, "YandexWeatherTray");
    }
}
