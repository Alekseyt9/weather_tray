using System.Net;
using System.Text.RegularExpressions;

namespace YandexWeatherTray;

internal sealed class YandexWeatherClient
{
    private static readonly HttpClient HttpClient = new()
    {
        Timeout = TimeSpan.FromSeconds(20)
    };

    private static readonly Regex ForecastRegex = new(
        @"(?<day>\d{1,2}) (?<month>января|февраля|марта|апреля|мая|июня|июля|августа|сентября|октября|ноября|декабря), (?<weekday>[а-яё]+)\. утром, (?<dayTemp>[−\-+]?\d+)°; ночью, (?<nightTemp>[−\-+]?\d+)°;.*?Ощущается как (?<feels>[−\-+]?\d+)°; Давление (?<pressure>\d+) .*?; Влажность (?<humidity>\d+)%; Скорость ветра (?<wind>[\d,]+) .*?, (?<windDirection>[^;]+);",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);

    private static readonly Regex HiddenForecastRegex = new(
        @"<p class=""A11Y_visuallyHidden__y0sw0 visuallyHidden"">(?<hidden>.*?)</p>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);

    private static readonly Regex WeatherIconRegex = new(
        @"style=""--icon:(?<icon>\d+)""",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Dictionary<string, int> MonthNumbers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["января"] = 1,
        ["февраля"] = 2,
        ["марта"] = 3,
        ["апреля"] = 4,
        ["мая"] = 5,
        ["июня"] = 6,
        ["июля"] = 7,
        ["августа"] = 8,
        ["сентября"] = 9,
        ["октября"] = 10,
        ["ноября"] = 11,
        ["декабря"] = 12
    };

    public async Task<IReadOnlyList<WeatherForecastDay>> LoadMonthAsync(string url, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        request.Headers.AcceptLanguage.ParseAdd("ru-RU,ru;q=0.9,en;q=0.8");

        using var response = await HttpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var html = await response.Content.ReadAsStringAsync(cancellationToken);
        return Parse(html);
    }

    private static IReadOnlyList<WeatherForecastDay> Parse(string html)
    {
        var decodedHtml = WebUtility.HtmlDecode(html);
        var result = ParseHiddenForecasts(decodedHtml);
        if (result.Count == 0)
        {
            result = ParsePlainTextFallback(decodedHtml);
        }

        return result
            .GroupBy(day => day.Date)
            .Select(group => group.First())
            .OrderBy(day => day.Date)
            .Take(42)
            .ToArray();
    }

    private static List<WeatherForecastDay> ParseHiddenForecasts(string html)
    {
        var result = new List<WeatherForecastDay>();
        var currentYear = DateTime.Today.Year;
        int? previousMonth = null;

        foreach (Match hiddenMatch in HiddenForecastRegex.Matches(html))
        {
            var hidden = WebUtility.HtmlDecode(StripTags(hiddenMatch.Groups["hidden"].Value));
            var match = ForecastRegex.Match(hidden);
            if (!match.Success)
            {
                continue;
            }

            var month = MonthNumbers[match.Groups["month"].Value];
            if (previousMonth.HasValue && month < previousMonth.Value)
            {
                currentYear++;
            }

            previousMonth = month;
            var icon = FindNearestIcon(html, hiddenMatch.Index);

            result.Add(CreateDay(match, currentYear, month, icon));
        }

        return result;
    }

    private static List<WeatherForecastDay> ParsePlainTextFallback(string html)
    {
        var text = StripTags(Regex.Replace(html, "<script.*?</script>|<style.*?</style>", " ", RegexOptions.IgnoreCase | RegexOptions.Singleline));
        var matches = ForecastRegex.Matches(text);
        var result = new List<WeatherForecastDay>();
        var currentYear = DateTime.Today.Year;
        int? previousMonth = null;

        foreach (Match match in matches)
        {
            var month = MonthNumbers[match.Groups["month"].Value];
            if (previousMonth.HasValue && month < previousMonth.Value)
            {
                currentYear++;
            }

            previousMonth = month;
            result.Add(CreateDay(match, currentYear, month, -1));
        }

        return result;
    }

    private static WeatherForecastDay CreateDay(Match match, int year, int month, int icon)
    {
        var classification = ClassifyIcon(icon);
        return new WeatherForecastDay
        {
            Date = new DateTime(year, month, ParseInt(match.Groups["day"].Value)),
            Weekday = match.Groups["weekday"].Value,
            DayTemperature = ParseInt(match.Groups["dayTemp"].Value),
            NightTemperature = ParseInt(match.Groups["nightTemp"].Value),
            FeelsLike = ParseInt(match.Groups["feels"].Value),
            Pressure = ParseInt(match.Groups["pressure"].Value),
            Humidity = ParseInt(match.Groups["humidity"].Value),
            WindSpeed = match.Groups["wind"].Value,
            WindDirection = match.Groups["windDirection"].Value.Trim(),
            WeatherIcon = icon,
            WeatherKind = classification.Kind,
            RainIntensity = classification.Rain
        };
    }

    private static int FindNearestIcon(string html, int endIndex)
    {
        var start = Math.Max(0, endIndex - 10000);
        var snippet = html.Substring(start, endIndex - start);
        var matches = WeatherIconRegex.Matches(snippet);
        if (matches.Count == 0)
        {
            return -1;
        }

        return int.TryParse(matches[^1].Groups["icon"].Value, out var icon) ? icon : -1;
    }

    private static (WeatherKind Kind, RainIntensity Rain) ClassifyIcon(int icon)
    {
        return icon switch
        {
            5 or 6 or 7 or 8 or 9 or 10 or 11 or 12 => (WeatherKind.Rain, RainIntensity.Medium),
            13 or 14 or 15 or 16 => (WeatherKind.Rain, RainIntensity.Heavy),
            17 or 18 or 19 => (WeatherKind.Storm, RainIntensity.Heavy),
            20 or 21 or 22 => (WeatherKind.Snow, RainIntensity.None),
            23 or 24 or 25 => (WeatherKind.PartlyCloudy, RainIntensity.None),
            26 or 27 or 28 => (WeatherKind.Sunny, RainIntensity.None),
            0 => (WeatherKind.PartlyCloudy, RainIntensity.None),
            1 => (WeatherKind.Rain, RainIntensity.Medium),
            2 or 3 or 4 => (WeatherKind.Cloudy, RainIntensity.None),
            _ => (WeatherKind.PartlyCloudy, RainIntensity.None)
        };
    }

    private static string StripTags(string value)
    {
        value = Regex.Replace(value, "<[^>]+>", " ");
        return Regex.Replace(value, @"\s+", " ");
    }

    private static int ParseInt(string value)
    {
        value = value.Replace('−', '-').Replace("+", "");
        return int.Parse(value);
    }
}
