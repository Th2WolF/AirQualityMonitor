using System.Net;
using System.Net.Sockets;
using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Infrastructure.Data;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class SettingsControl : UserControl
{
    private readonly IServiceProvider _services;

    private readonly NumericUpDown _warning = new() { Minimum = 400, Maximum = 5000, Increment = 50, Width = 120 };
    private readonly NumericUpDown _critical = new() { Minimum = 400, Maximum = 5000, Increment = 50, Width = 120 };
    private readonly NumericUpDown _cooldown = new() { Minimum = 1, Maximum = 240, Increment = 1, Width = 120 };
    private readonly NumericUpDown _offline = new() { Minimum = 1, Maximum = 240, Increment = 1, Width = 120 };
    private readonly NumericUpDown _refreshSeconds = new() { Minimum = 1, Maximum = 60, Increment = 1, Width = 120 };
    private readonly CheckBox _notifications = new() { Text = "Show Windows notifications for new events", AutoSize = true, ForeColor = Ui.Text, BackColor = Ui.CardBg };
    private readonly TextBox _endpoint = new() { ReadOnly = true, Width = 520, BackColor = Color.White, ForeColor = Color.FromArgb(25, 25, 25) };
    private readonly Label _status = new() { AutoSize = true, ForeColor = Ui.TextDim, Padding = new Padding(0, 8, 0, 0) };

    public SettingsControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            ColumnCount = 2,
            Padding = new Padding(8),
            BackColor = Ui.CardBg
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 260));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddRow(panel, "CO₂ warning threshold (ppm)", _warning);
        AddRow(panel, "CO₂ critical threshold (ppm)", _critical);
        AddRow(panel, "Event cooldown (minutes)", _cooldown);
        AddRow(panel, "Device offline timeout (minutes)", _offline);
        AddRow(panel, "Dashboard refresh interval (seconds)", _refreshSeconds);
        AddRow(panel, "Windows notifications", _notifications);
        AddRow(panel, "ESP32 endpoint", _endpoint);

        var save = new Button { Text = "Save settings", Width = 140, Height = 34, Margin = new Padding(0, 10, 0, 0) };
        save.Click += (_, _) => SaveSettings();

        var backupDb = new Button { Text = "Backup database", Width = 135, Height = 34, Margin = new Padding(8, 10, 0, 0) };
        backupDb.Click += (_, _) => BackupDatabase();

        var openFolder = new Button { Text = "Open data folder", Width = 130, Height = 34, Margin = new Padding(8, 10, 0, 0) };
        openFolder.Click += (_, _) => OpenDataFolder();

        var copyEndpoint = new Button { Text = "Copy endpoint", Width = 125, Height = 34, Margin = new Padding(8, 10, 0, 0) };
        copyEndpoint.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_endpoint.Text))
            {
                Clipboard.SetText(_endpoint.Text);
                _status.Text = "ESP32 endpoint copied.";
            }
        };

        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(8, 4, 8, 4) };
        actions.Controls.Add(save);
        actions.Controls.Add(backupDb);
        actions.Controls.Add(openFolder);
        actions.Controls.Add(copyEndpoint);
        actions.Controls.Add(_status);

        Controls.Add(new Panel { Dock = DockStyle.Fill, BackColor = Ui.AppBg });
        Controls.Add(actions);
        Controls.Add(panel);
        Controls.Add(Ui.Title("Settings"));

        LoadSettings();
    }

    private static void AddRow(TableLayoutPanel panel, string label, Control control)
    {
        var row = panel.RowCount++;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));

        var lbl = new Label
        {
            Text = label,
            ForeColor = Ui.Text,
            TextAlign = ContentAlignment.MiddleLeft,
            Dock = DockStyle.Fill
        };

        control.Dock = DockStyle.Left;
        control.Margin = new Padding(0, 4, 0, 4);

        panel.Controls.Add(lbl, 0, row);
        panel.Controls.Add(control, 1, row);
    }

    private void LoadSettings()
    {
        var settings = _services.GetRequiredService<ISettingsService>();
        _warning.Value = settings.GetInt("co2.warning.ppm", 1000);
        _critical.Value = settings.GetInt("co2.critical.ppm", 1400);
        _cooldown.Value = settings.GetInt("co2.cooldown.minutes", 10);
        _offline.Value = settings.GetInt("device.offline.minutes", 5);
        _refreshSeconds.Value = settings.GetInt("ui.refresh.seconds", 2);
        _notifications.Checked = settings.GetInt("notifications.enabled", 1) == 1;
        _endpoint.Text = $"http://{GetBestLocalIp()}:5055/api/device/measurement";
        _status.Text = "Current settings loaded.";
    }

    private void SaveSettings()
    {
        if (_warning.Value >= _critical.Value)
        {
            MessageBox.Show("Warning threshold must be lower than critical threshold.", "Invalid settings");
            return;
        }

        var settings = _services.GetRequiredService<ISettingsService>();
        settings.Set("co2.warning.ppm", ((int)_warning.Value).ToString());
        settings.Set("co2.critical.ppm", ((int)_critical.Value).ToString());
        settings.Set("co2.cooldown.minutes", ((int)_cooldown.Value).ToString());
        settings.Set("device.offline.minutes", ((int)_offline.Value).ToString());
        settings.Set("ui.refresh.seconds", ((int)_refreshSeconds.Value).ToString());
        settings.Set("notifications.enabled", _notifications.Checked ? "1" : "0");

        _status.Text = "Settings saved at " + DateTime.Now.ToString("HH:mm:ss");
    }

    private void BackupDatabase()
    {
        try
        {
            var factory = _services.GetRequiredService<SqliteConnectionFactory>();
            var source = factory.DatabasePath;
            if (!File.Exists(source))
            {
                MessageBox.Show("Database file was not found.", "Backup database");
                return;
            }

            var backupDir = Path.Combine(Path.GetDirectoryName(source)!, "Backups");
            Directory.CreateDirectory(backupDir);
            var target = Path.Combine(backupDir, $"air_quality_monitor_backup_{DateTime.Now:yyyyMMdd_HHmmss}.sqlite");
            File.Copy(source, target, overwrite: false);
            _status.Text = "Database backup created: " + target;
            MessageBox.Show("Database backup created:\n" + target, "Backup complete");
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Backup failed");
        }
    }

    private void OpenDataFolder()
    {
        try
        {
            var factory = _services.GetRequiredService<SqliteConnectionFactory>();
            var folder = Path.GetDirectoryName(factory.DatabasePath);
            if (string.IsNullOrWhiteSpace(folder)) return;
            Directory.CreateDirectory(folder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = folder,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "Open folder failed");
        }
    }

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
