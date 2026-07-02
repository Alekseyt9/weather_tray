namespace YandexWeatherTray;

internal sealed class WeatherForecastDay
{
    public DateTime Date { get; init; }
    public string Weekday { get; init; } = "";
    public int DayTemperature { get; init; }
    public int NightTemperature { get; init; }
    public int FeelsLike { get; init; }
    public int Pressure { get; init; }
    public int Humidity { get; init; }
    public string WindSpeed { get; init; } = "";
    public string WindDirection { get; init; } = "";
    public int WeatherIcon { get; init; } = -1;
    public WeatherKind WeatherKind { get; init; } = WeatherKind.PartlyCloudy;
    public RainIntensity RainIntensity { get; init; } = RainIntensity.None;
}

internal enum WeatherKind
{
    Sunny,
    PartlyCloudy,
    Cloudy,
    Rain,
    Storm,
    Snow
}

internal enum RainIntensity
{
    None,
    Light,
    Medium,
    Heavy
}
