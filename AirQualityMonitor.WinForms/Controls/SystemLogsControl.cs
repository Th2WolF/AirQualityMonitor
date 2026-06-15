using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class SystemLogsControl : UserControl
{
    private readonly IServiceProvider _services;
    private readonly DataGridView _grid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect
    };
    private readonly Label _summary = new()
    {
        Dock = DockStyle.Top,
        Height = 34,
        ForeColor = Ui.Text,
        BackColor = Ui.CardBg,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(8, 0, 0, 0)
    };
    private readonly System.Windows.Forms.Timer _refreshTimer = new() { Interval = 3000 };

    public SystemLogsControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;
        Ui.ApplyGridTheme(_grid);

        var refresh = new Button { Text = "Refresh", Width = 90, Height = 30 };
        refresh.Click += (_, _) => RefreshLogs();

        var clear = new Button { Text = "Clear", Width = 90, Height = 30 };
        clear.Click += (_, _) =>
        {
            _services.GetRequiredService<ISystemLogService>().Clear();
            RefreshLogs();
        };

        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            Padding = new Padding(8, 6, 8, 4),
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Ui.CardBg,
            WrapContents = false
        };
        top.Controls.Add(refresh);
        top.Controls.Add(clear);

        Controls.Add(_grid);
        Controls.Add(_summary);
        Controls.Add(top);
        Controls.Add(Ui.Title("System Logs"));

        _refreshTimer.Tick += (_, _) => RefreshLogs();
        _refreshTimer.Start();
        RefreshLogs();
    }

    private void RefreshLogs()
    {
        var rows = _services.GetRequiredService<ISystemLogService>().GetRecent(500);
        _summary.Text = rows.Count == 0
            ? "No system logs yet."
            : $"Rows: {rows.Count} | Latest: {rows[0].TimestampUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss} | {rows[0].Level} | {rows[0].Source}";

        _grid.DataSource = rows.Select(l => new
        {
            Time = l.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
            l.Level,
            l.Source,
            l.Message
        }).ToList();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _refreshTimer.Stop();
            _refreshTimer.Dispose();
        }
        base.Dispose(disposing);
    }
}
