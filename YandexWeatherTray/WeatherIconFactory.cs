using System.Drawing.Drawing2D;

namespace YandexWeatherTray;

internal static class WeatherIconFactory
{
    public static Icon CreateIcon()
    {
        using var bitmap = new Bitmap(32, 32);
        using var graphics = Graphics.FromImage(bitmap);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.Clear(Color.Transparent);

        using var sunBrush = new SolidBrush(Color.FromArgb(255, 191, 0));
        using var cloudBrush = new SolidBrush(Color.White);
        using var outlinePen = new Pen(Color.FromArgb(80, 80, 80), 2);

        graphics.FillEllipse(sunBrush, 4, 3, 16, 16);
        graphics.FillEllipse(cloudBrush, 9, 14, 11, 9);
        graphics.FillEllipse(cloudBrush, 16, 11, 12, 12);
        graphics.FillEllipse(cloudBrush, 4, 17, 20, 9);
        graphics.DrawArc(outlinePen, 9, 14, 11, 9, 180, 180);
        graphics.DrawArc(outlinePen, 16, 11, 12, 12, 180, 180);
        graphics.DrawLine(outlinePen, 6, 25, 27, 25);

        var handle = bitmap.GetHicon();
        return Icon.FromHandle(handle);
    }
}
