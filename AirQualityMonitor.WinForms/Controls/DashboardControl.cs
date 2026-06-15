using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class DashboardControl : UserControl
{
    private readonly IServiceProvider _services;
    private readonly ComboBox _regionFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220, Margin = new Padding(4, 4, 8, 4) };
    private readonly DataGridView _deviceGrid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly DataGridView _eventGrid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly Label _summary = new() { Dock = DockStyle.Top, Height = 52, ForeColor = Ui.Text, Font = new Font("Segoe UI", 10, FontStyle.Bold), TextAlign = ContentAlignment.MiddleLeft };
    private readonly SensorChartControl _selectedDeviceChart = new() { Dock = DockStyle.Fill };
    private readonly ComboBox _chartMetricFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 130, Margin = new Padding(4, 4, 8, 4) };
    private readonly ComboBox _chartPeriodFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Margin = new Padding(4, 4, 8, 4) };
    private readonly CheckBox _chartAutoRefresh = new() { Text = "Auto refresh", AutoSize = true, Height = 30, ForeColor = Ui.Text, BackColor = Ui.CardBg, Margin = new Padding(6, 7, 8, 0) };
    private readonly NumericUpDown _chartRefreshSeconds = new() { Minimum = 2, Maximum = 60, Value = 5, Width = 70, Margin = new Padding(4, 4, 4, 4) };
    private readonly Label _chartSummary = new() { Dock = DockStyle.Top, Height = 32, ForeColor = Ui.Text, BackColor = Ui.CardBg, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 2000 };
    private readonly System.Windows.Forms.Timer _chartAutoRefreshTimer = new() { Interval = 5000 };
    private bool _loadingFilter;
    private bool _refreshingGridSelection;
    private string? _selectedDeviceId;

    public DashboardControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;
        Ui.ApplyGridTheme(_deviceGrid);
        Ui.ApplyGridTheme(_eventGrid);
        Ui.ApplyEventRowColors(_eventGrid);

        _chartMetricFilter.Items.Add(new MetricFilterItem(SensorChartMetric.Co2, "CO₂"));
        _chartMetricFilter.Items.Add(new MetricFilterItem(SensorChartMetric.Temperature, "Temperature"));
        _chartMetricFilter.Items.Add(new MetricFilterItem(SensorChartMetric.Humidity, "Humidity"));
        _chartMetricFilter.SelectedIndex = 0;

        _chartPeriodFilter.Items.Add(new ChartPeriodItem(TimeSpan.FromHours(1), "Last 1h"));
        _chartPeriodFilter.Items.Add(new ChartPeriodItem(TimeSpan.FromHours(6), "Last 6h"));
        _chartPeriodFilter.Items.Add(new ChartPeriodItem(TimeSpan.FromHours(24), "Last 24h"));
        _chartPeriodFilter.Items.Add(new ChartPeriodItem(TimeSpan.FromDays(7), "Last 7d"));
        _chartPeriodFilter.SelectedIndex = 0;

        var filterPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(8, 7, 8, 5),
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Ui.CardBg
        };
        _regionFilter.SelectedIndexChanged += (_, _) =>
        {
            if (!_loadingFilter)
            {
                RefreshData();
                RefreshSelectedDeviceChart();
            }
        };
        filterPanel.Controls.Add(ToolbarLabel("Region"));
        filterPanel.Controls.Add(_regionFilter);

        var chartRefresh = Ui.ActionButton("Refresh", 86);
        chartRefresh.Click += (_, _) => RefreshSelectedDeviceChart();

        var chartToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 52,
            Padding = new Padding(8, 7, 8, 5),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Ui.CardBg
        };
        chartToolbar.Controls.Add(ToolbarLabel("Selected device", bold: true));
        chartToolbar.Controls.Add(ToolbarLabel("Metric"));
        chartToolbar.Controls.Add(_chartMetricFilter);
        chartToolbar.Controls.Add(ToolbarLabel("Period"));
        chartToolbar.Controls.Add(_chartPeriodFilter);
        chartToolbar.Controls.Add(chartRefresh);
        chartToolbar.Controls.Add(_chartAutoRefresh);
        chartToolbar.Controls.Add(ToolbarLabel("Every"));
        chartToolbar.Controls.Add(_chartRefreshSeconds);
        chartToolbar.Controls.Add(ToolbarLabel("sec"));

        _chartMetricFilter.SelectedIndexChanged += (_, _) => RefreshSelectedDeviceChart();
        _chartPeriodFilter.SelectedIndexChanged += (_, _) => RefreshSelectedDeviceChart();
        _chartAutoRefresh.CheckedChanged += (_, _) =>
        {
            _chartAutoRefreshTimer.Enabled = _chartAutoRefresh.Checked;
            if (_chartAutoRefresh.Checked) RefreshSelectedDeviceChart();
        };
        _chartRefreshSeconds.ValueChanged += (_, _) => _chartAutoRefreshTimer.Interval = (int)_chartRefreshSeconds.Value * 1000;
        _chartAutoRefreshTimer.Tick += (_, _) => RefreshSelectedDeviceChart();
        _deviceGrid.SelectionChanged += (_, _) => DeviceGridSelectionChanged();

        var chartPanel = new Panel { Dock = DockStyle.Fill, BackColor = Ui.AppBg };
        chartPanel.Controls.Add(_selectedDeviceChart);
        chartPanel.Controls.Add(_chartSummary);
        chartPanel.Controls.Add(chartToolbar);

        var bottomSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 360,
            BackColor = Ui.AppBg
        };
        bottomSplit.Panel1.Controls.Add(chartPanel);
        bottomSplit.Panel2.Controls.Add(_eventGrid);
        bottomSplit.Panel2.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Recent events",
            ForeColor = Ui.Text,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = Ui.CardBg,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        });

        var mainSplit = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 150,
            BackColor = Ui.AppBg
        };
        mainSplit.Panel1.Controls.Add(_deviceGrid);
        mainSplit.Panel1.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Device live status",
            ForeColor = Ui.Text,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = Ui.CardBg,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        });
        mainSplit.Panel2.Controls.Add(bottomSplit);
        mainSplit.SizeChanged += (_, _) =>
        {
            if (mainSplit.Height <= 0) return;
            var target = Math.Clamp((int)(mainSplit.Height * 0.22), 120, 220);
            if (target > 0 && target < mainSplit.Height - mainSplit.Panel2MinSize)
            {
                mainSplit.SplitterDistance = target;
            }
        };

        bottomSplit.SizeChanged += (_, _) =>
        {
            if (bottomSplit.Height <= 0) return;
            var target = Math.Clamp((int)(bottomSplit.Height * 0.68), 260, Math.Max(260, bottomSplit.Height - 180));
            if (target > 0 && target < bottomSplit.Height - bottomSplit.Panel2MinSize)
            {
                bottomSplit.SplitterDistance = target;
            }
        };

        Controls.Add(mainSplit);
        Controls.Add(_summary);
        Controls.Add(filterPanel);
        Controls.Add(Ui.Title("Dashboard"));

        LoadRegionFilter();
        _timer.Tick += (_, _) => RefreshData();
        _timer.Start();
        Disposed += (_, _) =>
        {
            _timer.Stop();
            _chartAutoRefreshTimer.Stop();
            _timer.Dispose();
            _chartAutoRefreshTimer.Dispose();
        };
        RefreshData();
        RefreshSelectedDeviceChart();
    }


    private static Label ToolbarLabel(string text, bool bold = false) => new()
    {
        Text = text,
        AutoSize = true,
        Height = 30,
        ForeColor = Ui.Text,
        Font = bold ? new Font("Segoe UI", 9, FontStyle.Bold) : new Font("Segoe UI", 9, FontStyle.Regular),
        TextAlign = ContentAlignment.MiddleLeft,
        Margin = new Padding(4, 8, 4, 0)
    };

    private void LoadRegionFilter()
    {
        _loadingFilter = true;
        try
        {
            _regionFilter.Items.Clear();
            _regionFilter.Items.Add(new RegionFilterItem(null, "All regions"));

            foreach (var region in _services.GetRequiredService<IRegionService>().GetAll())
            {
                _regionFilter.Items.Add(new RegionFilterItem(region.Id, region.Name));
            }

            _regionFilter.SelectedIndex = 0;
        }
        finally
        {
            _loadingFilter = false;
        }
    }

    private void RefreshData()
    {
        var settings = _services.GetRequiredService<ISettingsService>();
        var refreshSeconds = Math.Clamp(settings.GetInt("ui.refresh.seconds", 2), 1, 60);
        _timer.Interval = refreshSeconds * 1000;
        var warning = settings.GetInt("co2.warning.ppm", 1000);
        var critical = settings.GetInt("co2.critical.ppm", 1400);
        var offlineMinutes = settings.GetInt("device.offline.minutes", 5);
        var cooldownMinutes = settings.GetInt("co2.cooldown.minutes", 10);
        var offlineAfter = TimeSpan.FromMinutes(offlineMinutes);
        var cooldown = TimeSpan.FromMinutes(cooldownMinutes);
        var offlineCutoff = DateTime.UtcNow.Subtract(offlineAfter);

        var devices = _services.GetRequiredService<IDeviceService>().GetAll();
        _services.GetRequiredService<IEventService>().CheckOfflineDevices(devices, offlineAfter, cooldown);

        var latest = _services.GetRequiredService<IMeasurementService>()
            .GetLatestPerDevice()
            .GroupBy(m => m.DeviceId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(m => m.TimestampUtc).First());

        var selectedRegionId = (_regionFilter.SelectedItem as RegionFilterItem)?.RegionId;
        var filteredDevices = selectedRegionId.HasValue
            ? devices.Where(d => d.RegionId == selectedRegionId.Value).ToList()
            : devices;

        var previousSelectedDeviceId = _selectedDeviceId;

        var rows = filteredDevices.Select(d =>
        {
            latest.TryGetValue(d.DeviceId, out var measurement);
            var isOffline = !d.LastSeenUtc.HasValue || d.LastSeenUtc.Value < offlineCutoff;
            var status = GetStatus(isOffline, measurement, warning, critical);
            return new
            {
                Region = d.RegionName,
                Device = d.Name,
                d.DeviceId,
                Status = status,
                LastSeen = d.LastSeenUtc.HasValue ? d.LastSeenUtc.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "Never",
                CO2 = measurement?.Co2Ppm,
                Temp = measurement == null ? (double?)null : Math.Round(measurement.TempC, 1),
                Humidity = measurement == null ? (double?)null : Math.Round(measurement.HumidityRh, 1),
                RSSI = measurement?.WifiRssi,
                Sensor = measurement?.SensorStatus ?? "-",
                Active = d.IsActive
            };
        }).ToList();

        if (rows.Count > 0 && (string.IsNullOrWhiteSpace(_selectedDeviceId) || rows.All(r => !string.Equals(r.DeviceId, _selectedDeviceId, StringComparison.OrdinalIgnoreCase))))
        {
            _selectedDeviceId = rows[0].DeviceId;
        }
        else if (rows.Count == 0)
        {
            _selectedDeviceId = null;
        }

        var online = filteredDevices.Count(d => d.LastSeenUtc.HasValue && d.LastSeenUtc.Value >= offlineCutoff);
        var worstCo2 = rows.Where(r => r.CO2.HasValue).Select(r => r.CO2!.Value).DefaultIfEmpty(0).Max();
        var activeWarnings = rows.Count(r => r.Status == "Warning");
        var activeCritical = rows.Count(r => r.Status == "Critical");

        _summary.Text = $"Devices: {filteredDevices.Count} | Online: {online} | Offline: {filteredDevices.Count - online} | Worst CO₂: {(worstCo2 > 0 ? worstCo2 + " ppm" : "no data")} | Warning: {activeWarnings} | Critical: {activeCritical}";

        _refreshingGridSelection = true;
        try
        {
            _deviceGrid.DataSource = rows;
            Ui.ColorStatusRows(_deviceGrid);
            RestoreSelectedDeviceRow();
        }
        finally
        {
            _refreshingGridSelection = false;
        }

        if (!string.Equals(previousSelectedDeviceId, _selectedDeviceId, StringComparison.OrdinalIgnoreCase))
        {
            RefreshSelectedDeviceChart();
        }

        var recentEvents = _services.GetRequiredService<IEventService>()
            .GetRecent(100)
            .Where(e => !selectedRegionId.HasValue || e.RegionId == selectedRegionId.Value)
            .Take(25)
            .Select(e => new
            {
                Time = e.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
                Region = e.RegionName,
                e.DeviceId,
                Type = e.EventType.ToString(),
                Severity = e.Severity.ToString(),
                e.Title,
                e.Message
            })
            .ToList();
        _eventGrid.DataSource = recentEvents;
        Ui.ColorEventRows(_eventGrid);
    }

    private void DeviceGridSelectionChanged()
    {
        if (_refreshingGridSelection) return;
        if (_deviceGrid.CurrentRow == null || !_deviceGrid.Columns.Contains("DeviceId")) return;

        var deviceId = _deviceGrid.CurrentRow.Cells["DeviceId"].Value?.ToString();
        if (string.IsNullOrWhiteSpace(deviceId)) return;

        if (!string.Equals(deviceId, _selectedDeviceId, StringComparison.OrdinalIgnoreCase))
        {
            _selectedDeviceId = deviceId;
            RefreshSelectedDeviceChart();
        }
    }

    private void RestoreSelectedDeviceRow()
    {
        if (string.IsNullOrWhiteSpace(_selectedDeviceId) || !_deviceGrid.Columns.Contains("DeviceId")) return;

        foreach (DataGridViewRow row in _deviceGrid.Rows)
        {
            if (row.IsNewRow) continue;
            var deviceId = row.Cells["DeviceId"].Value?.ToString();
            if (string.Equals(deviceId, _selectedDeviceId, StringComparison.OrdinalIgnoreCase))
            {
                row.Selected = true;
                _deviceGrid.CurrentCell = row.Cells[0];
                return;
            }
        }
    }

    private void RefreshSelectedDeviceChart()
    {
        var settings = _services.GetRequiredService<ISettingsService>();
        _selectedDeviceChart.WarningThresholdPpm = settings.GetInt("co2.warning.ppm", 1000);
        _selectedDeviceChart.CriticalThresholdPpm = settings.GetInt("co2.critical.ppm", 1400);
        _selectedDeviceChart.Metric = (_chartMetricFilter.SelectedItem as MetricFilterItem)?.Metric ?? SensorChartMetric.Co2;

        if (string.IsNullOrWhiteSpace(_selectedDeviceId))
        {
            _selectedDeviceChart.SetRows([]);
            _chartSummary.Text = "Select a device above to show its live trend chart.";
            return;
        }

        var periodItem = _chartPeriodFilter.SelectedItem as ChartPeriodItem;
        var period = periodItem?.Period ?? TimeSpan.FromHours(1);
        var periodName = periodItem?.Name ?? "selected period";
        var nowUtc = DateTime.UtcNow;

        var allDeviceRows = _services.GetRequiredService<IMeasurementService>()
            .GetRecent(10000)
            .Where(m => string.Equals(m.DeviceId, _selectedDeviceId, StringComparison.OrdinalIgnoreCase))
            .OrderBy(m => m.TimestampUtc)
            .ToList();

        var device = _services.GetRequiredService<IDeviceService>()
            .GetAll()
            .FirstOrDefault(d => string.Equals(d.DeviceId, _selectedDeviceId, StringComparison.OrdinalIgnoreCase));
        var displayName = device == null ? _selectedDeviceId : $"{device.RegionName} / {device.Name} ({device.DeviceId})";

        if (allDeviceRows.Count == 0)
        {
            _selectedDeviceChart.SetRows([]);
            _chartSummary.Text = $"{displayName} | No stored measurements | Last updated: {DateTime.Now:HH:mm:ss}";
            return;
        }

        var latestStoredUtc = allDeviceRows.Last().TimestampUtc;
        var useStoredWindow = latestStoredUtc < nowUtc.Subtract(period);
        var windowEndUtc = useStoredWindow ? latestStoredUtc.AddMinutes(1) : nowUtc.AddMinutes(5);
        var windowStartUtc = windowEndUtc.Subtract(period);

        var rows = allDeviceRows
            .Where(m => m.TimestampUtc >= windowStartUtc && m.TimestampUtc <= windowEndUtc)
            .OrderBy(m => m.TimestampUtc)
            .ToList();

        _selectedDeviceChart.SetRows(rows);

        if (rows.Count == 0)
        {
            _chartSummary.Text = $"{displayName} | No measurements in {periodName} | Last stored reading: {latestStoredUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss} | Last updated: {DateTime.Now:HH:mm:ss}";
            return;
        }

        var latest = rows.Last();
        var windowNote = useStoredWindow ? $" | Showing {periodName} ending at latest stored reading" : string.Empty;
        _chartSummary.Text = $"{displayName} | {rows.Count} readings{windowNote} | Latest: {latest.Co2Ppm} ppm, {latest.TempC:0.0}°C, {latest.HumidityRh:0.0}% | Last updated: {DateTime.Now:HH:mm:ss}";
    }

    private static string GetStatus(bool isOffline, MeasurementRecord? measurement, int warning, int critical)
    {
        if (isOffline) return "Offline";
        if (measurement == null) return "Online / no data";
        if (!string.Equals(measurement.SensorStatus, "OK", StringComparison.OrdinalIgnoreCase)) return "Sensor Error";
        if (measurement.Co2Ppm >= critical) return "Critical";
        if (measurement.Co2Ppm >= warning) return "Warning";
        return "Good";
    }

    private sealed record RegionFilterItem(int? RegionId, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record MetricFilterItem(SensorChartMetric Metric, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record ChartPeriodItem(TimeSpan Period, string Name)
    {
        public override string ToString() => Name;
    }
}
