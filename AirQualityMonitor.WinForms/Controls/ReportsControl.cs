using System.Globalization;
using System.Text;
using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Enums;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class ReportsControl : UserControl
{
    private readonly IServiceProvider _services;
    private readonly ComboBox _regionFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly ComboBox _deviceFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly DateTimePicker _from = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Width = 150 };
    private readonly DateTimePicker _to = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "yyyy-MM-dd HH:mm", Width = 150 };
    private readonly DataGridView _summaryGrid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly Label _summary = new() { Dock = DockStyle.Top, Height = 86, ForeColor = Ui.Text, Font = new Font("Segoe UI", 10, FontStyle.Bold), BackColor = Ui.CardBg, Padding = new Padding(8, 8, 8, 6), AutoEllipsis = false };
    private List<MeasurementRecord> _currentRows = [];
    private List<DeviceSummaryRow> _currentSummaryRows = [];
    private bool _loadingFilters;

    public ReportsControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;
        Ui.ApplyGridTheme(_grid);
        Ui.ApplyGridTheme(_summaryGrid);


        _from.Value = DateTime.Now.AddHours(-24);
        _to.Value = DateTime.Now.AddMinutes(5);

        var refresh = Ui.ActionButton("Build", 90);
        refresh.Click += (_, _) => BuildReport();

        var today = Ui.ActionButton("Today", 70);
        today.Click += (_, _) => SetTodayAndBuild();

        var lastDay = Ui.ActionButton("Last 24h", 90);
        lastDay.Click += (_, _) => SetRangeAndBuild(TimeSpan.FromHours(24));

        var exportMenu = new ContextMenuStrip();
        exportMenu.Items.Add("Readings CSV", null, (_, _) => ExportCsv());
        exportMenu.Items.Add("Summary CSV", null, (_, _) => ExportSummaryCsv());

        var export = Ui.ActionButton("Export CSV ▾", 110);
        export.Click += (_, _) => exportMenu.Show(export, new Point(0, export.Height));

        var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 62, Padding = new Padding(8, 8, 8, 6), WrapContents = true, BackColor = Ui.CardBg };
        top.Controls.Add(Label("Region", 70));
        top.Controls.Add(_regionFilter);
        top.Controls.Add(Label("Device", 70));
        top.Controls.Add(_deviceFilter);
        top.Controls.Add(Label("From", 45));
        top.Controls.Add(_from);
        top.Controls.Add(Label("To", 30));
        top.Controls.Add(_to);
        top.Controls.Add(refresh);
        top.Controls.Add(today);
        top.Controls.Add(lastDay);
        top.Controls.Add(export);

        _regionFilter.SelectedIndexChanged += (_, _) => { if (!_loadingFilters) BuildReport(); };
        _deviceFilter.SelectedIndexChanged += (_, _) => { if (!_loadingFilters) BuildReport(); };

        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 190,
            BackColor = Ui.AppBg
        };
        split.Panel1.Controls.Add(_summaryGrid);
        split.Panel1.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            Height = 28,
            Text = "Summary by device",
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
            Text = "Readings included in report",
            ForeColor = Ui.Text,
            Font = new Font("Segoe UI", 10, FontStyle.Bold),
            BackColor = Ui.CardBg,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0)
        });

        Controls.Add(split);
        Controls.Add(_summary);
        Controls.Add(top);
        Controls.Add(Ui.Title("Reports"));

        LoadFilters();
        BuildReport();
    }

    private static Label Label(string text, int width) => new()
    {
        Text = text,
        Width = width,
        Height = 26,
        ForeColor = Ui.Text,
        TextAlign = ContentAlignment.MiddleLeft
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

    private void SetTodayAndBuild()
    {
        _from.Value = DateTime.Today;
        _to.Value = DateTime.Now.AddMinutes(5);
        BuildReport();
    }

    private void SetRangeAndBuild(TimeSpan range)
    {
        _to.Value = DateTime.Now.AddMinutes(5);
        _from.Value = DateTime.Now.Subtract(range);
        BuildReport();
    }

    private void BuildReport()
    {
        var fromUtc = _from.Value.ToUniversalTime();
        var toUtc = _to.Value.ToUniversalTime();
        if (toUtc < fromUtc)
        {
            MessageBox.Show("The 'To' date must be after the 'From' date.", "Invalid period");
            return;
        }

        var selectedRegion = (_regionFilter.SelectedItem as RegionFilterItem)?.RegionName;
        var selectedDevice = (_deviceFilter.SelectedItem as DeviceFilterItem)?.DeviceId;

        var measurements = _services.GetRequiredService<IMeasurementService>().GetRecent(10000);
        _currentRows = measurements
            .Where(m => m.TimestampUtc >= fromUtc && m.TimestampUtc <= toUtc)
            .Where(m => selectedRegion == null || string.Equals(m.RegionName, selectedRegion, StringComparison.OrdinalIgnoreCase))
            .Where(m => selectedDevice == null || string.Equals(m.DeviceId, selectedDevice, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(m => m.TimestampUtc)
            .ToList();

        var settings = _services.GetRequiredService<ISettingsService>();
        var warning = settings.GetInt("co2.warning.ppm", 1000);
        var critical = settings.GetInt("co2.critical.ppm", 1400);

        var eventsInPeriod = _services.GetRequiredService<IEventService>()
            .GetRecent(10000)
            .Where(e => e.TimestampUtc >= fromUtc && e.TimestampUtc <= toUtc)
            .Where(e => selectedRegion == null || string.Equals(e.RegionName, selectedRegion, StringComparison.OrdinalIgnoreCase))
            .Where(e => selectedDevice == null || string.Equals(e.DeviceId, selectedDevice, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var warningEvents = eventsInPeriod.Count(e => e.EventType == EventType.Co2Warning);
        var criticalEvents = eventsInPeriod.Count(e => e.EventType == EventType.Co2Critical);
        var recoveredEvents = eventsInPeriod.Count(e => e.EventType == EventType.Recovered);
        var offlineEvents = eventsInPeriod.Count(e => e.EventType == EventType.DeviceOffline);

        if (_currentRows.Count == 0)
        {
            _summary.Text = $"No measurements found for the selected period.\nEvents: Warning {warningEvents} | Critical {criticalEvents} | Recovered {recoveredEvents} | Offline {offlineEvents}";
            _grid.DataSource = null;
            _summaryGrid.DataSource = null;
            _currentSummaryRows = [];
            return;
        }

        var avgCo2 = _currentRows.Average(m => m.Co2Ppm);
        var maxCo2 = _currentRows.Max(m => m.Co2Ppm);
        var avgTemp = _currentRows.Average(m => m.TempC);
        var avgHumidity = _currentRows.Average(m => m.HumidityRh);
        var minTemp = _currentRows.Min(m => m.TempC);
        var maxTemp = _currentRows.Max(m => m.TempC);
        var minHumidity = _currentRows.Min(m => m.HumidityRh);
        var maxHumidity = _currentRows.Max(m => m.HumidityRh);
        var warningRows = _currentRows.Count(m => m.Co2Ppm >= warning && m.Co2Ppm < critical);
        var criticalRows = _currentRows.Count(m => m.Co2Ppm >= critical);
        var minutesCovered = GetApproxMinutesCovered(_currentRows);

        _currentSummaryRows = _currentRows
            .GroupBy(m => new { m.RegionName, m.DeviceName, m.DeviceId })
            .Select(g => new DeviceSummaryRow
            {
                Region = g.Key.RegionName,
                Device = g.Key.DeviceName,
                DeviceId = g.Key.DeviceId,
                Rows = g.Count(),
                AvgCo2 = Math.Round(g.Average(x => x.Co2Ppm), 0),
                MaxCo2 = g.Max(x => x.Co2Ppm),
                AvgTemp = Math.Round(g.Average(x => x.TempC), 1),
                AvgHumidity = Math.Round(g.Average(x => x.HumidityRh), 1),
                WarningRows = g.Count(x => x.Co2Ppm >= warning && x.Co2Ppm < critical),
                CriticalRows = g.Count(x => x.Co2Ppm >= critical),
                FirstReading = g.Min(x => x.TimestampUtc).ToLocalTime().ToString("yyyy-MM-dd HH:mm"),
                LastReading = g.Max(x => x.TimestampUtc).ToLocalTime().ToString("yyyy-MM-dd HH:mm")
            })
            .OrderBy(r => r.Region)
            .ThenBy(r => r.Device)
            .ToList();

        _summary.Text = $"Measurements: {_currentRows.Count} | Approx. covered: {minutesCovered:0} min | CO₂ avg/max: {avgCo2:0}/{maxCo2} ppm\nTemp min/avg/max: {minTemp:0.0}/{avgTemp:0.0}/{maxTemp:0.0}°C | Humidity min/avg/max: {minHumidity:0.0}/{avgHumidity:0.0}/{maxHumidity:0.0}% | Rows W/C: {warningRows}/{criticalRows} | Events W/C/R/O: {warningEvents}/{criticalEvents}/{recoveredEvents}/{offlineEvents}";

        _summaryGrid.DataSource = _currentSummaryRows;
        _grid.DataSource = _currentRows.Select(m => new
        {
            Region = m.RegionName,
            Device = m.DeviceName,
            m.DeviceId,
            Time = m.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
            CO2 = m.Co2Ppm,
            Temp = Math.Round(m.TempC, 1),
            Humidity = Math.Round(m.HumidityRh, 1),
            RSSI = m.WifiRssi,
            m.SensorStatus
        }).ToList();
    }

    private static double GetApproxMinutesCovered(List<MeasurementRecord> rows)
    {
        if (rows.Count <= 1) return 0;
        return Math.Max(0, (rows.Max(r => r.TimestampUtc) - rows.Min(r => r.TimestampUtc)).TotalMinutes);
    }

    private void ExportCsv()
    {
        if (_currentRows.Count == 0)
        {
            MessageBox.Show("Build a report with data first.", "No data");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = "air_quality_readings_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var sb = new StringBuilder();
        sb.AppendLine("region,device_name,device_id,timestamp_local,co2_ppm,temp_c,humidity_rh,wifi_rssi,sensor_status");
        foreach (var m in _currentRows.OrderBy(m => m.TimestampUtc))
        {
            sb.AppendLine(string.Join(',',
                Csv(m.RegionName),
                Csv(m.DeviceName),
                Csv(m.DeviceId),
                Csv(m.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)),
                m.Co2Ppm.ToString(CultureInfo.InvariantCulture),
                m.TempC.ToString("0.0", CultureInfo.InvariantCulture),
                m.HumidityRh.ToString("0.0", CultureInfo.InvariantCulture),
                m.WifiRssi.ToString(CultureInfo.InvariantCulture),
                Csv(m.SensorStatus)));
        }

        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show("Readings CSV exported.", "Export complete");
    }

    private void ExportSummaryCsv()
    {
        if (_currentSummaryRows.Count == 0)
        {
            MessageBox.Show("Build a report with summary data first.", "No data");
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            FileName = "air_quality_summary_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var sb = new StringBuilder();
        sb.AppendLine("region,device_name,device_id,rows,avg_co2,max_co2,avg_temp,avg_humidity,warning_rows,critical_rows,first_reading,last_reading");
        foreach (var row in _currentSummaryRows)
        {
            sb.AppendLine(string.Join(',',
                Csv(row.Region),
                Csv(row.Device),
                Csv(row.DeviceId),
                row.Rows.ToString(CultureInfo.InvariantCulture),
                row.AvgCo2.ToString("0", CultureInfo.InvariantCulture),
                row.MaxCo2.ToString(CultureInfo.InvariantCulture),
                row.AvgTemp.ToString("0.0", CultureInfo.InvariantCulture),
                row.AvgHumidity.ToString("0.0", CultureInfo.InvariantCulture),
                row.WarningRows.ToString(CultureInfo.InvariantCulture),
                row.CriticalRows.ToString(CultureInfo.InvariantCulture),
                Csv(row.FirstReading),
                Csv(row.LastReading)));
        }

        File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
        MessageBox.Show("Summary CSV exported.", "Export complete");
    }

    private static string Csv(string value)
    {
        value ??= string.Empty;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }

    private sealed record RegionFilterItem(string? RegionName, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed record DeviceFilterItem(string? DeviceId, string Name)
    {
        public override string ToString() => Name;
    }

    private sealed class DeviceSummaryRow
    {
        public string Region { get; set; } = string.Empty;
        public string Device { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public int Rows { get; set; }
        public double AvgCo2 { get; set; }
        public int MaxCo2 { get; set; }
        public double AvgTemp { get; set; }
        public double AvgHumidity { get; set; }
        public int WarningRows { get; set; }
        public int CriticalRows { get; set; }
        public string FirstReading { get; set; } = string.Empty;
        public string LastReading { get; set; } = string.Empty;
    }
}
