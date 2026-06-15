using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class EventsControl : UserControl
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

    public EventsControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;

        Ui.ApplyGridTheme(_grid);
        Ui.ApplyEventRowColors(_grid);

        var refresh = new Button { Text = "Refresh", Width = 90, Height = 30 };
        refresh.Click += (_, _) => RefreshData();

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

        Controls.Add(_grid);
        Controls.Add(_summary);
        Controls.Add(top);
        Controls.Add(Ui.Title("Events"));
        RefreshData();
    }

    private void RefreshData()
    {
        var events = _services.GetRequiredService<IEventService>().GetRecent(300);
        _summary.Text = events.Count == 0
            ? "No events yet."
            : $"Rows: {events.Count} | Latest: {events[0].TimestampUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss} | {events[0].Severity} | {events[0].Title}";

        _grid.DataSource = events.Select(e => new
        {
            Time = e.TimestampUtc.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss"),
            Region = e.RegionName,
            e.DeviceId,
            Type = e.EventType.ToString(),
            Severity = e.Severity.ToString(),
            e.Title,
            e.Message
        }).ToList();
        Ui.ColorEventRows(_grid);
    }
}
