using System.Text.Json;

namespace YandexWeatherTray;

internal sealed class WeatherCache
{
    private const string CacheFileName = "forecast-cache.json";
    private readonly string _cachePath = Path.Combine(AppSettings.GetAppDataDirectory(), CacheFileName);

    public CachedForecast? Load()
    {
        if (!File.Exists(_cachePath))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(_cachePath);
            return JsonSerializer.Deserialize<CachedForecast>(json);
        }
        catch
        {
            return null;
        }
    }

    public void Save(string url, IReadOnlyList<WeatherForecastDay> days)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_cachePath)!);
        var cache = new CachedForecast
        {
            Url = url,
            SavedAt = DateTimeOffset.Now,
            Days = days.ToList()
        };

        var json = JsonSerializer.Serialize(cache, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_cachePath, json);
    }
}

internal sealed class CachedForecast
{
    public string Url { get; set; } = "";
    public DateTimeOffset SavedAt { get; set; }
    public List<WeatherForecastDay> Days { get; set; } = new();

}
