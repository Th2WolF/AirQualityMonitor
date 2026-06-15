using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class MeasurementsControl : UserControl
{
    private readonly IServiceProvider _services;
    private readonly ComboBox _regionFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180, Margin = new Padding(4, 4, 8, 4) };
    private readonly ComboBox _deviceFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220, Margin = new Padding(4, 4, 8, 4) };
    private readonly ComboBox _metricFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130, Margin = new Padding(4, 4, 8, 4) };
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Width = 175, Margin = new Padding(4, 4, 8, 4) };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Width = 175, Margin = new Padding(4, 4, 8, 4) };
    private readonly Label _summary = new() { Dock = DockStyle.Top, Height = 34, ForeColor = Ui.Text, BackColor = Ui.CardBg, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };
    private readonly SensorChartControl _chart = new() { Dock = DockStyle.Fill };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly CheckBox _autoRefresh = new() { Text = "Auto refresh", AutoSize = true, Height = 30, ForeColor = Ui.Text, BackColor = Ui.CardBg, Margin = new Padding(6, 7, 8, 0) };
    private readonly NumericUpDown _refreshSeconds = new() { Minimum = 2, Maximum = 60, Value = 5, Width = 70, Margin = new Padding(4, 4, 4, 4) };
    private readonly Label _lastUpdated = new() { Text = "Last updated: never", AutoSize = true, Height = 30, ForeColor = Ui.TextDim, BackColor = Ui.CardBg, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(12, 8, 4, 0) };
    private readonly System.Windows.Forms.Timer _autoRefreshTimer = new() { Interval = 5000 };
    private bool _loadingFilters;
    private bool _autoRefreshing;

    public MeasurementsControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;
        Ui.ApplyGridTheme(_grid);


        _from.Value = DateTime.Now.AddHours(-24);
        _to.Value = DateTime.Now.AddMinutes(5);

        _metricFilter.Items.Add(new MetricFilterItem(SensorChartMetric.Co2, "CO₂"));
        _metricFilter.Items.Add(new MetricFilterItem(SensorChartMetric.Temperature, "Temperature"));
        _metricFilter.Items.Add(new MetricFilterItem(SensorChartMetric.Humidity, "Humidity"));
        _metricFilter.SelectedIndex = 0;

        var refresh = Ui.ActionButton("Refresh", 90);
        refresh.Click += (_, _) => RefreshData();

        var lastHour = Ui.ActionButton("Last 1h", 80);
        lastHour.Click += (_, _) => SetRangeAndRefresh(TimeSpan.FromHours(1));

        var lastDay = Ui.ActionButton("Last 24h", 90);
        lastDay.Click += (_, _) => SetRangeAndRefresh(TimeSpan.FromHours(24));

        var lastWeek = Ui.ActionButton("Last 7d", 80);
        lastWeek.Click += (_, _) => SetRangeAndRefresh(TimeSpan.FromDays(7));

        var filters = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 104,
            Padding = new Padding(8, 6, 8, 4),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = true,
            BackColor = Ui.CardBg
        };
        filters.Controls.Add(Label("Region"));
        filters.Controls.Add(_regionFilter);
        filters.Controls.Add(Label("Device"));
        filters.Controls.Add(_deviceFilter);
        filters.Controls.Add(Label("Metric"));
        filters.Controls.Add(_metricFilter);
        filters.Controls.Add(Label("From"));
        filters.Controls.Add(_from);
        filters.Controls.Add(Label("To"));
        filters.Controls.Add(_to);
        filters.Controls.Add(refresh);
        filters.Controls.Add(lastHour);
        filters.Controls.Add(lastDay);
        filters.Controls.Add(lastWeek);
        filters.Controls.Add(_autoRefresh);
        filters.Controls.Add(Label("Every"));
        filters.Controls.Add(_refreshSeconds);
        filters.Controls.Add(Label("sec"));
        filters.Controls.Add(_lastUpdated);

        _regionFilter.SelectedIndexChanged += (_, _) => { if (!_loadingFilters) RefreshData(); };
        _deviceFilter.SelectedIndexChanged += (_, _) => { if (!_loadingFilters) RefreshData(); };
        _metricFilter.SelectedIndexChanged += (_, _) => { if (!_loadingFilters) RefreshData(); };
        _from.ValueChanged += (_, _) => { if (!_loadingFilters) RefreshData(); };
        _to.ValueChanged += (_, _) => { if (!_loadingFilters) RefreshData(); };
        _autoRefresh.CheckedChanged += (_, _) =>
        {
            _autoRefreshTimer.Enabled = _autoRefresh.Checked;
            if (_autoRefresh.Checked) RefreshData();
        };
        _refreshSeconds.ValueChanged += (_, _) => _autoRefreshTimer.Interval = (int)_refreshSeconds.Value * 1000;
        _autoRefreshTimer.Tick += (_, _) => RefreshRollingWindow();

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 280,
            BackColor = Ui.AppBg
        };
        split.Panel1.Controls.Add(_chart);
        split.Panel1.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Trend chart",
            ForeColor = Ui.Text,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = Ui.CardBg,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        });
        split.Panel2.Controls.Add(_grid);
        split.Panel2.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Measurement history",
            ForeColor = Ui.Text,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = Ui.CardBg,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        });

        Controls.Add(split);
        Controls.Add(_summary);
        Controls.Add(filters);
        Controls.Add(Ui.Title("Measurements"));

        LoadFilters();
        RefreshData();
    }

    private static Label Label(string text) => new()
    {
        Text = text,
        AutoSize = true,
        Height = 30,
        ForeColor = Ui.Text,
        TextAlign = ContentAlignment.MiddleLeft,
        Margin = new Padding(4, 8, 4, 0)
    };

    private void LoadFilters()
    {
        _loadingFilters = true;
        try
        {
            _regionFilter.Items.Clear();
            _deviceFilter.Items.Clear();
            _regionFilter.Items.Add(new RegionFilterItem(null, "All regions"));
            _deviceFilter.Items.Add(new DeviceFilterItem(null, "All devices"));

            foreach (var region in _services.GetRequiredService<IRegionService>().GetAll())
            {
                _regionFilter.Items.Add(new RegionFilterItem(region.Name, region.Name));
            }

            foreach (var device in _services.GetRequiredService<IDeviceService>().GetAll())
            {
                _deviceFilter.Items.Add(new DeviceFilterItem(device.DeviceId, $"{device.RegionName} / {device.Name} ({device.DeviceId})"));
            }

            _regionFilter.SelectedIndex = 0;
            _deviceFilter.SelectedIndex = 0;
        }
        finally
        {
            _loadingFilters = false;
        }
    }

    private void SetRangeAndRefresh(TimeSpan range)
    {
        _loadingFilters = true;
        try
        {
            _to.Value = DateTime.Now.AddMinutes(5);
            _from.Value = DateTime.Now.Subtract(range);
        }
        finally
        {
            _loadingFilters = false;
        }
        RefreshData();
    }

    private void RefreshRollingWindow()
    {
        if (!_autoRefresh.Checked || _autoRefreshing) return;

        _autoRefreshing = true;
        try
        {
            var range = _to.Value - _from.Value;
            if (range.TotalSeconds < 5) range = TimeSpan.FromHours(1);

            _loadingFilters = true;
            try
            {
                var now = DateTime.Now;
                _to.Value = now.AddMinutes(5);
                _from.Value = now.Subtract(range);
            }
            finally
            {
                _loadingFilters = false;
            }

            RefreshData();
        }
        finally
        {
            _autoRefreshing = false;
        }
    }

    private void RefreshData()
    {
        var fromUtc = _from.Value.ToUniversalTime();
        var toUtc = _to.Value.ToUniversalTime();
        if (toUtc < fromUtc)
        {
            _summary.Text = "Invalid period: To date must be after From date.";
            _lastUpdated.Text = $"Last update failed: {DateTime.Now:HH:mm:ss}";
            _grid.DataSource = null;
            _chart.SetRows([]);
            return;
        }

        var selectedRegion = (_regionFilter.SelectedItem as RegionFilterItem)?.RegionName;
        var selectedDevice = (_deviceFilter.SelectedItem as DeviceFilterItem)?.DeviceId;
        var selectedMetric = (_metricFilter.SelectedItem as MetricFilterItem)?.Metric ?? SensorChartMetric.Co2;

        var rows = _services.GetRequiredService<IMeasurementService>()
            .GetRecent(10000)
            .Where(m => m.TimestampUtc >= fromUtc && m.TimestampUtc <= toUtc)
            .Where(m => selectedRegion == null || string.Equals(m.RegionName, selectedRegion, StringComparison.OrdinalIgnoreCase))
            .Where(m => selectedDevice == null || string.Equals(m.DeviceId, selectedDevice, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(m => m.TimestampUtc)
            .ToList();

        var settings = _services.GetRequiredService<ISettingsService>();
        _chart.WarningThresholdPpm = settings.GetInt("co2.warning.ppm", 1000);
        _chart.CriticalThresholdPpm = settings.GetInt("co2.critical.ppm", 1400);
        _chart.Metric = selectedMetric;
        _chart.SetRows(rows.OrderBy(m => m.TimestampUtc));

        _lastUpdated.Text = $"Last updated: {DateTime.Now:HH:mm:ss}";

        if (rows.Count == 0)
        {
            _summary.Text = "No measurements match the selected filters.";
            _grid.DataSource = null;
            return;
        }

        var latest = rows.OrderByDescending(m => m.TimestampUtc).First();
        _summary.Text = $"Rows: {rows.Count} | Devices: {rows.Select(r => r.DeviceId).Distinct().Count()} | Latest: {latest.RegionName} / {latest.DeviceName} = {latest.Co2Ppm} ppm, {latest.TempC:0.0}°C, {latest.HumidityRh:0.0}%";

        _grid.DataSource = rows.Select(m => new
        {
            Region = m.RegionName,
            Device = m.DeviceName,
            m.DeviceId,
            Time = m.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
            CO2 = m.Co2Ppm,
            Temp = Math.Round(m.TempC, 1),
            Humidity = Math.Round(m.HumidityRh, 1),
            RSSI = m.WifiRssi,
            Uptime = m.UptimeSeconds,
            m.SensorStatus
        }).ToList();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _autoRefreshTimer.Stop();
            _autoRefreshTimer.Dispose();
        }
        base.Dispose(disposing);
    }

    private sealed record RegionFilterItem(string? RegionName, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record DeviceFilterItem(string? DeviceId, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record MetricFilterItem(SensorChartMetric Metric, string Name)
    {
        public override string ToString() => Name;
    }
}
