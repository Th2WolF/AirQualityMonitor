using System.Linq;
using System.Net;
using System.Net.Sockets;
using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Enums;
using AirQualityMonitor.Infrastructure.Http;
using AirQualityMonitor.WinForms.Controls;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Forms;

public sealed class MainForm : Form
{
    private readonly IServiceProvider _services;
    private readonly SessionUser _session;
    private readonly Panel _content = new() { Dock = DockStyle.Fill, BackColor = Ui.AppBg, Padding = new Padding(12) };
    private readonly Label _serverStatus = new()
    {
        Dock = DockStyle.Bottom,
        Height = 70,
        ForeColor = Ui.TextDim,
        TextAlign = ContentAlignment.MiddleLeft,
        AutoEllipsis = false,
        Padding = new Padding(4, 0, 0, 0)
    };
    private readonly NotifyIcon _notifyIcon = new()
    {
        Text = "AirQualityMonitor",
        Icon = SystemIcons.Information,
        Visible = true
    };
    private readonly System.Windows.Forms.Timer _eventNotificationTimer = new() { Interval = 3000 };
    private long _lastNotifiedEventId;

    public MainForm(IServiceProvider services, SessionUser session)
    {
        _services = services;
        _session = session;

        Text = $"AirQualityMonitor - {_session.Username} ({_session.Role})";
        Width = 1200;
        Height = 760;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;

        var nav = new Panel { Dock = DockStyle.Left, Width = 230, BackColor = Ui.PanelBg, Padding = new Padding(8) };
        var header = new Label
        {
            Text = "AirQualityMonitor",
            Dock = DockStyle.Top,
            Height = 60,
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Ui.Text,
            TextAlign = ContentAlignment.MiddleCenter
        };
        nav.Controls.Add(_serverStatus);
        AddNav(nav, "System Logs", () => Show(new SystemLogsControl(_services)), adminOnly: true);
        AddNav(nav, "Demo Tools", () => Show(new DemoToolsControl(_services)), adminOnly: true);
        AddNav(nav, "Settings", () => Show(new SettingsControl(_services)), adminOnly: true);
        AddNav(nav, "Reports", () => Show(new ReportsControl(_services)));
        AddNav(nav, "Events", () => Show(new EventsControl(_services)));
        AddNav(nav, "Measurements", () => Show(new MeasurementsControl(_services)));
        AddNav(nav, "Users", () => Show(new UsersControl(_services)), adminOnly: true);
        AddNav(nav, "Devices", () => Show(new DevicesControl(_services)), adminOnly: true);
        AddNav(nav, "Regions", () => Show(new RegionsControl(_services)), adminOnly: true);
        AddNav(nav, "Dashboard", () => Show(new DashboardControl(_services)));
        nav.Controls.Add(header);

        Controls.Add(_content);
        Controls.Add(nav);

        Load += (_, _) =>
        {
            Log().Info("App", $"Logged in as {_session.Username} ({_session.Role}).");
            StartHttpServer();
            InitializeEventNotifications();
            Show(new DashboardControl(_services));
        };
        FormClosing += (_, _) =>
        {
            _eventNotificationTimer.Stop();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            Log().Info("App", "Application closing. HTTP server stopping.");
            _services.GetService<EmbeddedHttpServer>()?.Stop();
        };
    }

    private void AddNav(Panel nav, string text, Action action, bool adminOnly = false)
    {
        if (adminOnly && !_session.IsAdmin) return;
        var button = Ui.NavButton(text);
        button.Click += (_, _) => action();
        nav.Controls.Add(button);
    }

    private void Show(Control control)
    {
        _content.Controls.Clear();
        control.Dock = DockStyle.Fill;
        _content.Controls.Add(control);
    }

    private void StartHttpServer()
    {
        try
        {
            var server = _services.GetRequiredService<EmbeddedHttpServer>();
            server.Start("http://0.0.0.0:5055/");
            var localIp = GetBestLocalIp();
            var endpoint = $"http://{localIp}:{server.Port}/api/device/measurement";
            Log().Info("HTTP", $"Listening on port {server.Port}. ESP32 URL: {endpoint}");
        }
        catch (Exception ex)
        {
            _serverStatus.Text = "HTTP server failed: " + ex.Message;
            Log().Error("HTTP", "HTTP server failed: " + ex.Message);
        }
    }

    private void InitializeEventNotifications()
    {
        try
        {
            _lastNotifiedEventId = _services.GetRequiredService<IEventService>()
                .GetRecent(1)
                .FirstOrDefault()?.Id ?? 0;
        }
        catch
        {
            _lastNotifiedEventId = 0;
        }

        _eventNotificationTimer.Tick += (_, _) => CheckEventNotifications();
        _eventNotificationTimer.Start();
    }

    private void CheckEventNotifications()
    {
        try
        {
            var events = _services.GetRequiredService<IEventService>()
                .GetRecent(25)
                .Where(e => e.Id > _lastNotifiedEventId)
                .OrderBy(e => e.Id)
                .ToList();

            if (events.Count == 0) return;

            var latestId = events.Max(e => e.Id);
            var enabled = _services.GetRequiredService<ISettingsService>().GetInt("notifications.enabled", 1) == 1;

            if (!enabled)
            {
                _lastNotifiedEventId = latestId;
                return;
            }

            foreach (var item in events.TakeLast(5))
            {
                ShowEventNotification(item);
            }

            _lastNotifiedEventId = latestId;
        }
        catch (Exception ex)
        {
            Log().Warning("Notifications", "Notification polling failed: " + ex.Message);
        }
    }

    private void ShowEventNotification(EventRecord item)
    {
        var title = $"{item.Severity}: {item.Title}";
        var location = string.IsNullOrWhiteSpace(item.RegionName) ? item.DeviceId : $"{item.RegionName} / {item.DeviceId}";
        var text = $"{location}\n{item.Message}";

        _notifyIcon.BalloonTipTitle = title.Length > 63 ? title[..63] : title;
        _notifyIcon.BalloonTipText = text.Length > 255 ? text[..255] : text;
        _notifyIcon.BalloonTipIcon = GetBalloonIcon(item);
        _notifyIcon.ShowBalloonTip(5000);
        Log().Info("Notifications", $"Shown notification for {item.EventType} on {item.DeviceId}.");
    }

    private static ToolTipIcon GetBalloonIcon(EventRecord item)
    {
        if (item.Severity == EventSeverity.Critical || item.EventType == EventType.SensorError)
            return ToolTipIcon.Error;

        if (item.Severity == EventSeverity.Warning || item.EventType == EventType.DeviceOffline)
            return ToolTipIcon.Warning;

        return ToolTipIcon.Info;
    }

    private ISystemLogService Log() => _services.GetRequiredService<ISystemLogService>();

    private static string GetBestLocalIp()
    {
        try
        {
            var addresses = Dns.GetHostEntry(Dns.GetHostName())
                .AddressList
                .Where(a => a.AddressFamily == AddressFamily.InterNetwork)
                .Select(a => a.ToString())
                .Where(a => !a.StartsWith("127.") && !a.StartsWith("169.254."))
                .OrderBy(GetIpPreference)
                .ToList();

            return addresses.Count == 0 ? "YOUR-PC-IP" : addresses[0];
        }
        catch
        {
            return "YOUR-PC-IP";
        }
    }

    private static int GetIpPreference(string ip)
    {
        if (ip.StartsWith("192.168.")) return 0;
        if (ip.StartsWith("172."))
        {
            var parts = ip.Split('.');
            if (parts.Length > 1 && int.TryParse(parts[1], out var second) && second is >= 16 and <= 31)
                return 1;
        }
        if (ip.StartsWith("10.")) return 2;
        return 3;
    }
}
