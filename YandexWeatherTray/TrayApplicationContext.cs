namespace YandexWeatherTray;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private readonly WeatherPanelForm _panel;
    private readonly ToolStripMenuItem _startupItem;

    public TrayApplicationContext()
    {
        var settings = AppSettings.Load();
        _panel = new WeatherPanelForm(settings);

        _startupItem = new ToolStripMenuItem("Запускать вместе с Windows")
        {
            Checked = Program.StartupManager.IsInstalled(),
            CheckOnClick = true
        };
        _startupItem.CheckedChanged += (_, _) =>
        {
            if (_startupItem.Checked)
            {
                Program.StartupManager.Install();
            }
            else
            {
                Program.StartupManager.Remove();
            }
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Показать погоду", null, (_, _) => TogglePanel());
        menu.Items.Add("Обновить", null, (_, _) => _panel.ReloadWeather());
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Выход", null, (_, _) => ExitThread());

        _notifyIcon = new NotifyIcon
        {
            Icon = WeatherIconFactory.CreateIcon(),
            Text = "Погода Яндекс",
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                TogglePanel();
            }
        };
    }

    protected override void ExitThreadCore()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _panel.Dispose();
        base.ExitThreadCore();
    }

    private void TogglePanel()
    {
        if (_panel.Visible)
        {
            _panel.Hide();
            return;
        }

        _panel.ShowNearTaskbar();
    }
}
