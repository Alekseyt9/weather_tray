namespace YandexWeatherTray;

internal sealed class WeatherPanelForm : Form
{
    private readonly AppSettings _settings;
    private readonly YandexWeatherClient _client = new();
    private readonly WeatherCache _cache = new();
    private readonly WeatherCalendarControl _calendar = new();
    private readonly Label _status = new();
    private readonly Button _closeButton = new();
    private readonly Button _refreshButton = new();
    private readonly System.Windows.Forms.Timer _refreshTimer = new();
    private bool _isRefreshing;

    public WeatherPanelForm(AppSettings settings)
    {
        _settings = settings;

        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(Math.Max(_settings.Width, 1100), Math.Max(_settings.Height, 820));
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Text = "Погода на месяц";
        TopMost = true;
        BackColor = Color.FromArgb(246, 248, 251);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 52,
            BackColor = Color.FromArgb(252, 253, 255)
        };

        _status.AutoSize = true;
        _status.Font = new Font("Segoe UI", 10F);
        _status.ForeColor = Color.FromArgb(98, 107, 121);
        _status.Location = new Point(20, 16);
        _status.Text = "Загрузка данных Яндекса";

        _refreshButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _refreshButton.FlatStyle = FlatStyle.Flat;
        _refreshButton.Location = new Point(ClientSize.Width - 96, 9);
        _refreshButton.Size = new Size(34, 34);
        _refreshButton.Text = "↻";
        _refreshButton.FlatAppearance.BorderColor = Color.FromArgb(220, 226, 235);
        _refreshButton.Click += async (_, _) => await ReloadWeatherAsync();

        _closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _closeButton.FlatStyle = FlatStyle.Flat;
        _closeButton.Location = new Point(ClientSize.Width - 54, 9);
        _closeButton.Size = new Size(34, 34);
        _closeButton.Text = "×";
        _closeButton.FlatAppearance.BorderColor = Color.FromArgb(220, 226, 235);
        _closeButton.Click += (_, _) => Hide();

        header.Controls.Add(_status);
        header.Controls.Add(_refreshButton);
        header.Controls.Add(_closeButton);

        _calendar.Dock = DockStyle.Fill;
        Controls.Add(_calendar);
        Controls.Add(header);

        Deactivate += (_, _) =>
        {
            if (_settings.HideOnDeactivate)
            {
                Hide();
            }
        };

        Load += async (_, _) => await LoadInitialForecastAsync();

        _refreshTimer.Interval = (int)TimeSpan.FromHours(1).TotalMilliseconds;
        _refreshTimer.Tick += async (_, _) => await ReloadWeatherAsync(showErrors: false);
        _refreshTimer.Start();
    }

    public void ShowNearTaskbar()
    {
        var screen = Screen.FromPoint(Cursor.Position);
        var area = screen.WorkingArea;
        Location = new Point(area.Right - Width - 12, area.Bottom - Height - 12);
        Show();
        Activate();
    }

    public void ReloadWeather()
    {
        _ = ReloadWeatherAsync();
    }

    private async Task LoadInitialForecastAsync()
    {
        var cached = _cache.Load();
        if (cached is not null
            && cached.Days.Count > 0
            && cached.Days.All(day => day.WeatherIcon >= 0)
            && string.Equals(cached.Url, _settings.WeatherUrl, StringComparison.OrdinalIgnoreCase))
        {
            _calendar.SetForecast(cached.Days);
            _status.Text = $"Из кеша · обновлено {cached.SavedAt:dd.MM HH:mm}";
            return;
        }

        await ReloadWeatherAsync(showErrors: false);
    }

    private async Task ReloadWeatherAsync(bool showErrors = true)
    {
        if (_isRefreshing)
        {
            return;
        }

        _isRefreshing = true;
        _refreshButton.Enabled = false;
        _status.Text = "Обновляю прогноз";

        try
        {
            var days = await _client.LoadMonthAsync(_settings.WeatherUrl, CancellationToken.None);
            _calendar.SetForecast(days);
            _cache.Save(_settings.WeatherUrl, days);
            _status.Text = $"Яндекс Погода · {days.Count} дней · обновлено {DateTime.Now:HH:mm}";
        }
        catch (Exception ex)
        {
            _status.Text = "Не удалось загрузить прогноз";
            if (showErrors)
            {
                MessageBox.Show(this, ex.Message, "Ошибка загрузки погоды", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            _refreshButton.Enabled = true;
            _isRefreshing = false;
        }
    }
}
