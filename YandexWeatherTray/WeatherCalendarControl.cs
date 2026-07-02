using System.Drawing.Drawing2D;

namespace YandexWeatherTray;

internal sealed class WeatherCalendarControl : Control
{
    private static readonly string[] Weekdays =
    {
        "\u041f\u043d", "\u0412\u0442", "\u0421\u0440", "\u0427\u0442", "\u041f\u0442", "\u0421\u0431", "\u0412\u0441"
    };

    private readonly Dictionary<DateTime, WeatherForecastDay> _days = new();
    private readonly RectangleF[] _cardRects = new RectangleF[42];
    private readonly DateTime[] _cardDates = new DateTime[42];
    private readonly System.Windows.Forms.Timer _flipTimer = new();
    private DateTime _firstDate = DateTime.Today;
    private int _hoverIndex = -1;
    private float _flipProgress;

    public WeatherCalendarControl()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.FromArgb(246, 248, 251);
        Font = new Font("Segoe UI", 9F);

        _flipTimer.Interval = 15;
        _flipTimer.Tick += (_, _) => AdvanceFlipAnimation();
    }

    public void SetForecast(IReadOnlyList<WeatherForecastDay> days)
    {
        _days.Clear();
        foreach (var day in days)
        {
            _days[day.Date.Date] = day;
        }

        _firstDate = days.Count > 0 ? days[0].Date.Date : DateTime.Today;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        graphics.Clear(BackColor);

        if (_days.Count == 0)
        {
            DrawCenteredText(graphics, "\u041d\u0435\u0442 \u0434\u0430\u043d\u043d\u044b\u0445 \u043f\u0440\u043e\u0433\u043d\u043e\u0437\u0430", Font, Color.FromArgb(90, 98, 110), ClientRectangle);
            return;
        }

        const int padding = 30;
        const int columnGap = 18;
        const int rowGap = 0;
        const int headerHeight = 30;
        var startY = padding + headerHeight + 8;
        var cellWidth = (ClientSize.Width - padding * 2 - columnGap * 6) / 7;
        var cellHeight = Math.Max(108, (ClientSize.Height - startY - padding - rowGap * 5) / 6);

        using var weekdayFont = new Font("Segoe UI", 13F);
        for (var i = 0; i < Weekdays.Length; i++)
        {
            var rect = new RectangleF(padding + i * (cellWidth + columnGap), padding, cellWidth, headerHeight);
            var weekdayColor = i >= 5 ? Color.FromArgb(236, 87, 67) : Color.FromArgb(55, 61, 75);
            DrawCenteredText(graphics, Weekdays[i], weekdayFont, weekdayColor, rect);
        }

        using var separatorPen = new Pen(Color.FromArgb(226, 230, 238), 1F);
        for (var row = 1; row < 6; row++)
        {
            var y = startY + row * (cellHeight + rowGap);
            graphics.DrawLine(separatorPen, padding, y, ClientSize.Width - padding, y);
        }

        var calendarStart = _firstDate.AddDays(-(((int)_firstDate.DayOfWeek + 6) % 7));
        for (var index = 0; index < 42; index++)
        {
            var date = calendarStart.AddDays(index);
            var col = index % 7;
            var row = index / 7;
            var rect = new RectangleF(
                padding + col * (cellWidth + columnGap),
                startY + row * (cellHeight + rowGap),
                cellWidth,
                cellHeight);

            _cardRects[index] = rect;
            _cardDates[index] = date.Date;

            _days.TryGetValue(date.Date, out var day);
            DrawDay(graphics, rect, date, day, index == _hoverIndex ? _flipProgress : 0F);
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);

        if (_hoverIndex < 0)
        {
            return;
        }

        if (_hoverIndex >= _cardRects.Length || _cardRects[_hoverIndex].Contains(e.Location))
        {
            return;
        }

        _hoverIndex = -1;
        _flipTimer.Start();
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);

        var newHoverIndex = -1;
        for (var i = 0; i < _cardRects.Length; i++)
        {
            if (_cardRects[i].Contains(e.Location) && _days.ContainsKey(_cardDates[i]))
            {
                newHoverIndex = i;
                break;
            }
        }

        if (newHoverIndex < 0)
        {
            return;
        }

        _hoverIndex = _hoverIndex == newHoverIndex ? -1 : newHoverIndex;
        _flipTimer.Start();
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hoverIndex = -1;
        _flipTimer.Start();
        Invalidate();
    }

    private void AdvanceFlipAnimation()
    {
        var target = _hoverIndex >= 0 ? 1F : 0F;
        var delta = target > _flipProgress ? 0.08F : -0.08F;
        _flipProgress = Math.Clamp(_flipProgress + delta, 0F, 1F);

        if (Math.Abs(_flipProgress - target) < 0.01F)
        {
            _flipProgress = target;
            _flipTimer.Stop();
        }

        Invalidate();
    }

    private static void DrawDay(Graphics graphics, RectangleF rect, DateTime date, WeatherForecastDay? day, float flipProgress)
    {
        var drawRect = GetFlipRect(rect, flipProgress);
        var drawBack = flipProgress >= 0.5F;
        var isToday = date.Date == DateTime.Today;
        var isWeekend = date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        var hasForecast = day is not null;

        if (isToday || drawBack)
        {
            var fill = drawBack ? Color.FromArgb(244, 248, 255) : Color.FromArgb(255, 249, 225);
            using var path = RoundedRect(Inflate(drawRect, -8, -10), 10);
            using var brush = new SolidBrush(fill);
            using var pen = new Pen(isToday ? Color.FromArgb(230, 174, 0) : Color.FromArgb(222, 227, 235), isToday ? 1.6F : 1F);
            graphics.FillPath(brush, path);
            graphics.DrawPath(pen, path);
        }

        using var dateFont = new Font("Segoe UI", 10.5F);
        using var dateBrush = new SolidBrush(isWeekend ? Color.FromArgb(236, 87, 67) : Color.FromArgb(134, 141, 160));
        graphics.DrawString(date.Day.ToString(), dateFont, dateBrush, drawRect.X + 12, drawRect.Y + 20);

        if (!hasForecast || day is null)
        {
            return;
        }

        if (drawBack)
        {
            DrawMoonGlyph(graphics, drawRect.X + 22, drawRect.Y + 55, isToday);
            DrawNightTemperature(graphics, drawRect, day);
        }
        else
        {
            DrawWeatherGlyph(graphics, drawRect.X + 18, drawRect.Y + 55, day);
            DrawDayTemperature(graphics, drawRect, day);
        }
    }

    private static RectangleF GetFlipRect(RectangleF rect, float progress)
    {
        if (progress <= 0F)
        {
            return rect;
        }

        var scale = Math.Max(0.14F, Math.Abs(1F - progress * 2F));
        var width = rect.Width * scale;
        return new RectangleF(rect.X + (rect.Width - width) / 2F, rect.Y, width, rect.Height);
    }

    private static void DrawDayTemperature(Graphics graphics, RectangleF rect, WeatherForecastDay day)
    {
        using var format = new StringFormat(StringFormatFlags.NoWrap)
        {
            Trimming = StringTrimming.None,
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        var bounds = new RectangleF(rect.X + 64, rect.Y + 50, rect.Width - 68, 34);
        DrawFittedText(graphics, FormatTemp(day.DayTemperature), "Segoe UI Semibold", 15.5F, 10F, TemperatureBrush(day.DayTemperature), bounds, format);
    }

    private static void DrawNightTemperature(Graphics graphics, RectangleF rect, WeatherForecastDay day)
    {
        using var format = new StringFormat(StringFormatFlags.NoWrap)
        {
            Trimming = StringTrimming.None,
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        using var brush = new SolidBrush(Color.FromArgb(45, 67, 115));
        var bounds = new RectangleF(rect.X + 64, rect.Y + 50, rect.Width - 68, 34);
        DrawFittedText(graphics, FormatTemp(day.NightTemperature), "Segoe UI Semibold", 15.5F, 10F, brush, bounds, format);
    }

    private static Brush TemperatureBrush(int temperature)
    {
        if (temperature >= 24) return Brushes.Firebrick;
        if (temperature >= 15) return Brushes.SeaGreen;
        if (temperature >= 5) return Brushes.SteelBlue;
        return Brushes.RoyalBlue;
    }

    private static string FormatTemp(int value) => value > 0 ? $"+{value}\u00b0" : $"{value}\u00b0";

    private static void DrawWeatherGlyph(Graphics graphics, float x, float y, WeatherForecastDay day)
    {
        switch (day.WeatherKind)
        {
            case WeatherKind.Sunny:
                DrawSunGlyph(graphics, x + 1, y, 32);
                break;
            case WeatherKind.Rain:
            case WeatherKind.Storm:
                DrawRainGlyph(graphics, x, y, day.RainIntensity, day.WeatherKind == WeatherKind.Storm);
                break;
            case WeatherKind.Snow:
                DrawSnowGlyph(graphics, x, y);
                break;
            case WeatherKind.Cloudy:
                DrawCloudGlyph(graphics, x + 1, y + 6, Color.FromArgb(180, 205, 235));
                break;
            default:
                DrawPartlyCloudyGlyph(graphics, x, y, day.DayTemperature);
                break;
        }
    }

    private static void DrawPartlyCloudyGlyph(Graphics graphics, float x, float y, int temperature)
    {
        var sunColor = temperature >= 18 ? Color.FromArgb(250, 183, 44) : Color.FromArgb(255, 211, 89);
        using var sunBrush = new SolidBrush(sunColor);
        using var cloudBrush = new SolidBrush(Color.FromArgb(224, 232, 241));
        using var pen = new Pen(Color.FromArgb(190, 199, 211), 1.4F);

        graphics.FillEllipse(sunBrush, x + 1, y, 18, 18);
        graphics.FillEllipse(cloudBrush, x + 5, y + 13, 18, 10);
        graphics.FillEllipse(cloudBrush, x + 14, y + 9, 15, 15);
        graphics.FillEllipse(cloudBrush, x + 23, y + 15, 11, 8);
        graphics.DrawArc(pen, x + 5, y + 13, 18, 10, 180, 180);
        graphics.DrawArc(pen, x + 14, y + 9, 15, 15, 180, 180);
    }

    private static void DrawSunGlyph(Graphics graphics, float x, float y, float size)
    {
        using var pen = new Pen(Color.FromArgb(255, 181, 20), 2F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };
        using var brush = new SolidBrush(Color.FromArgb(255, 190, 30));

        var center = new PointF(x + size / 2F, y + size / 2F);
        for (var i = 0; i < 8; i++)
        {
            var angle = Math.PI * 2 * i / 8;
            var inner = size * 0.38F;
            var outer = size * 0.58F;
            graphics.DrawLine(
                pen,
                center.X + (float)Math.Cos(angle) * inner,
                center.Y + (float)Math.Sin(angle) * inner,
                center.X + (float)Math.Cos(angle) * outer,
                center.Y + (float)Math.Sin(angle) * outer);
        }

        graphics.FillEllipse(brush, x + size * 0.24F, y + size * 0.24F, size * 0.52F, size * 0.52F);
    }

    private static void DrawRainGlyph(Graphics graphics, float x, float y, RainIntensity intensity, bool storm)
    {
        DrawPartlyCloudyGlyph(graphics, x, y, 16);

        var drops = intensity switch
        {
            RainIntensity.Light => 1,
            RainIntensity.Heavy => 3,
            _ => 2
        };

        using var dropPen = new Pen(Color.FromArgb(82, 169, 230), 2.4F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        for (var i = 0; i < drops; i++)
        {
            var dx = x + 8 + i * 8;
            graphics.DrawLine(dropPen, dx, y + 27, dx - 3, y + 34);
        }

        if (storm)
        {
            using var boltPen = new Pen(Color.FromArgb(245, 174, 30), 2F);
            graphics.DrawLines(boltPen, new[]
            {
                new PointF(x + 23, y + 17),
                new PointF(x + 18, y + 25),
                new PointF(x + 24, y + 25),
                new PointF(x + 19, y + 34)
            });
        }
    }

    private static void DrawCloudGlyph(Graphics graphics, float x, float y, Color cloudColor)
    {
        using var cloudBrush = new SolidBrush(cloudColor);
        using var pen = new Pen(Color.FromArgb(150, 174, 202), 1.4F);

        graphics.FillEllipse(cloudBrush, x + 1, y + 11, 18, 12);
        graphics.FillEllipse(cloudBrush, x + 11, y + 4, 18, 18);
        graphics.FillEllipse(cloudBrush, x + 22, y + 12, 13, 10);
        graphics.DrawArc(pen, x + 1, y + 11, 18, 12, 180, 180);
        graphics.DrawArc(pen, x + 11, y + 4, 18, 18, 180, 180);
    }

    private static void DrawSnowGlyph(Graphics graphics, float x, float y)
    {
        DrawCloudGlyph(graphics, x, y + 1, Color.FromArgb(214, 226, 239));
        using var pen = new Pen(Color.FromArgb(120, 170, 220), 1.4F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        for (var i = 0; i < 2; i++)
        {
            var cx = x + 10 + i * 11;
            var cy = y + 30;
            graphics.DrawLine(pen, cx - 3, cy, cx + 3, cy);
            graphics.DrawLine(pen, cx, cy - 3, cx, cy + 3);
            graphics.DrawLine(pen, cx - 2, cy - 2, cx + 2, cy + 2);
            graphics.DrawLine(pen, cx - 2, cy + 2, cx + 2, cy - 2);
        }
    }

    private static void DrawMoonGlyph(Graphics graphics, float x, float y, bool isToday)
    {
        using var moonBrush = new SolidBrush(Color.FromArgb(92, 112, 162));
        using var cutoutBrush = new SolidBrush(isToday ? Color.FromArgb(255, 246, 218) : Color.FromArgb(244, 248, 255));
        using var starBrush = new SolidBrush(Color.FromArgb(236, 184, 63));

        graphics.FillEllipse(moonBrush, x, y, 26, 26);
        graphics.FillEllipse(cutoutBrush, x + 10, y - 3, 22, 30);
        graphics.FillEllipse(starBrush, x - 5, y + 2, 5, 5);
    }

    private static void DrawCenteredText(Graphics graphics, string text, Font font, Color color, RectangleF rect)
    {
        using var brush = new SolidBrush(color);
        using var format = new StringFormat
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };
        graphics.DrawString(text, font, brush, rect, format);
    }

    private static void DrawFittedText(Graphics graphics, string text, string family, float maxSize, float minSize, Brush brush, RectangleF bounds, StringFormat format)
    {
        Font? font = null;
        try
        {
            var size = maxSize;
            while (size >= minSize)
            {
                font?.Dispose();
                font = new Font(family, size);
                var measured = graphics.MeasureString(text, font, new SizeF(1000, bounds.Height), format);
                if (measured.Width <= bounds.Width)
                {
                    break;
                }

                size -= 0.5F;
            }

            graphics.DrawString(text, font!, brush, bounds, format);
        }
        finally
        {
            font?.Dispose();
        }
    }

    private static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        var diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static RectangleF Inflate(RectangleF rect, float x, float y)
    {
        rect.Inflate(x, y);
        return rect;
    }
}
