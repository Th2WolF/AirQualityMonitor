using System.Text;
using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Dtos;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class DemoToolsControl : UserControl
{
    private readonly IServiceProvider _services;
    private readonly ComboBox _devices = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 340 };
    private readonly TextBox _apiKey = new() { ReadOnly = true, Width = 310 };
    private readonly ComboBox _scenario = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220 };
    private readonly NumericUpDown _manualCo2 = new() { Minimum = 400, Maximum = 5000, Increment = 50, Value = 750, Width = 90 };
    private readonly NumericUpDown _manualTemp = new() { Minimum = -20, Maximum = 60, DecimalPlaces = 1, Increment = 0.5M, Value = 23.0M, Width = 90 };
    private readonly NumericUpDown _manualHumidity = new() { Minimum = 0, Maximum = 100, DecimalPlaces = 1, Increment = 1, Value = 42.0M, Width = 90 };
    private readonly NumericUpDown _durationMinutes = new() { Minimum = 1, Maximum = 240, Increment = 1, Value = 3, Width = 80 };
    private readonly NumericUpDown _intervalSeconds = new() { Minimum = 1, Maximum = 60, Increment = 1, Value = 2, Width = 80 };
    private readonly TextBox _log = new() { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, BackColor = Color.White, ForeColor = Color.FromArgb(25, 25, 25), Font = new Font("Consolas", 9F) };
    private readonly Label _status = new() { Dock = DockStyle.Top, Height = 30, ForeColor = Ui.TextDim, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(8, 0, 0, 0) };
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly Random _random = new();
    private int _remainingSamples;
    private int _sentSamples;
    private long _fakeUptime = 1000;

    public DemoToolsControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;

        _scenario.Items.AddRange(new object[]
        {
            "Manual values",
            "Normal stable air",
            "Rising CO₂ to warning/critical",
            "Recovery sequence",
            "Working day wave",
            "Sensor error"
        });
        _scenario.SelectedIndex = 0;
        foreach (var numeric in new[] { _manualCo2, _manualTemp, _manualHumidity, _durationMinutes, _intervalSeconds })
        {
            numeric.Margin = new Padding(2, 5, 8, 3);
        }

        _devices.SelectedIndexChanged += (_, _) => UpdateSelectedDeviceKey();

        var sendOne = Ui.ActionButton("Send one", 90);
        sendOne.Click += (_, _) => SendSingleReading();

        var start = Ui.ActionButton("Start timed", 100);
        start.Click += (_, _) => StartTimedDemo();

        var stop = Ui.ActionButton("Stop", 70);
        stop.Click += (_, _) => StopDemo("Stopped by user.");

        var copyKey = Ui.ActionButton("Copy API", 90);
        copyKey.Click += (_, _) =>
        {
            if (!string.IsNullOrWhiteSpace(_apiKey.Text))
            {
                Clipboard.SetText(_apiKey.Text);
                AppendLog("API key copied to clipboard.");
            }
        };

        var reload = Ui.ActionButton("Reload", 75);
        reload.Click += (_, _) => LoadDevices();

        var top = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 166,
            AutoSize = false,
            ColumnCount = 4,
            Padding = new Padding(8, 8, 8, 6),
            BackColor = Ui.CardBg
        };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 650));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        AddRow(top, 0, "Device", _devices, "API key", _apiKey);
        AddRow(top, 1, "Scenario", _scenario, "Duration", MakeDurationPanel());
        AddRow(top, 2, "Manual values", MakeManualPanel(), "Actions", MakeActionsPanel(sendOne, start, stop, copyKey, reload));


        _timer.Tick += (_, _) => TimerTick();

        Controls.Add(_log);
        Controls.Add(_status);
        Controls.Add(top);
        Controls.Add(Ui.Title("Demo Tools"));

        LoadDevices();
    }

    private static void AddRow(TableLayoutPanel panel, int row, string leftLabel, Control leftControl, string rightLabel, Control rightControl)
    {
        if (panel.RowCount <= row) panel.RowCount = row + 1;
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        leftControl.Dock = DockStyle.Fill;
        rightControl.Dock = DockStyle.Fill;
        leftControl.Margin = new Padding(4, 5, 8, 5);
        rightControl.Margin = new Padding(4, 5, 4, 5);
        panel.Controls.Add(MakeLabel(leftLabel), 0, row);
        panel.Controls.Add(leftControl, 1, row);
        panel.Controls.Add(MakeLabel(rightLabel), 2, row);
        panel.Controls.Add(rightControl, 3, row);
    }

    private static Label MakeLabel(string text) => new()
    {
        Text = text,
        ForeColor = Ui.Text,
        TextAlign = ContentAlignment.MiddleLeft,
        Dock = DockStyle.Fill
    };

    private Control MakeManualPanel()
    {
        var panel = InlinePanel();
        panel.Controls.Add(InlineLabel("CO₂", 48));
        panel.Controls.Add(_manualCo2);
        panel.Controls.Add(InlineLabel("Temp °C", 72));
        panel.Controls.Add(_manualTemp);
        panel.Controls.Add(InlineLabel("Humidity %", 92));
        panel.Controls.Add(_manualHumidity);
        return panel;
    }

    private Control MakeDurationPanel()
    {
        var panel = InlinePanel();
        panel.Controls.Add(InlineLabel("Minutes", 68));
        panel.Controls.Add(_durationMinutes);
        panel.Controls.Add(InlineLabel("Every", 52));
        panel.Controls.Add(_intervalSeconds);
        panel.Controls.Add(InlineLabel("sec", 36));
        return panel;
    }

    private static Control MakeActionsPanel(params Control[] controls)
    {
        var panel = InlinePanel();
        panel.Controls.AddRange(controls);
        return panel;
    }

    private static FlowLayoutPanel InlinePanel() => new()
    {
        Dock = DockStyle.Fill,
        AutoSize = false,
        WrapContents = false,
        AutoScroll = false,
        Height = 40,
        FlowDirection = FlowDirection.LeftToRight,
        Margin = Padding.Empty,
        Padding = Padding.Empty
    };

    private static Label InlineLabel(string text, int width) => new()
    {
        Text = text,
        AutoSize = false,
        Width = width,
        Height = 30,
        ForeColor = Ui.Text,
        TextAlign = ContentAlignment.MiddleLeft,
        Margin = new Padding(4, 5, 4, 0)
    };

    private void LoadDevices()
    {
        _devices.Items.Clear();
        foreach (var device in _services.GetRequiredService<IDeviceService>().GetAll().Where(d => d.IsActive))
        {
            _devices.Items.Add(new DeviceItem(device));
        }

        if (_devices.Items.Count > 0)
        {
            _devices.SelectedIndex = 0;
        }
        else
        {
            _apiKey.Clear();
            _status.Text = "No active devices found. Add a device first in Admin > Devices.";
        }
    }

    private void UpdateSelectedDeviceKey()
    {
        if (_devices.SelectedItem is not DeviceItem item)
        {
            _apiKey.Clear();
            return;
        }

        _apiKey.Text = item.Device.ApiKey;
        _status.Text = $"Selected: {item.Device.RegionName} / {item.Device.Name} ({item.Device.DeviceId})";
    }

    private void SendSingleReading()
    {
        if (_devices.SelectedItem is not DeviceItem item)
        {
            MessageBox.Show("Select a device first.", "Demo Tools");
            return;
        }

        var sample = BuildSample(item.Device, 0, singleReading: true);
        var result = _services.GetRequiredService<IMeasurementService>().Ingest(sample);
        AppendLog($"{DateTime.Now:HH:mm:ss} | one-shot | {sample.DeviceId} | CO₂ {sample.Co2Ppm} ppm | {sample.TempC:0.0}°C | {sample.HumidityRh:0.0}% | {sample.SensorStatus} | {result.Message}");
    }

    private void StartTimedDemo()
    {
        if (_devices.SelectedItem is not DeviceItem)
        {
            MessageBox.Show("Select a device first.", "Demo Tools");
            return;
        }

        _remainingSamples = Math.Max(1, (int)(_durationMinutes.Value * 60 / _intervalSeconds.Value));
        _sentSamples = 0;
        _timer.Interval = Math.Max(1, (int)_intervalSeconds.Value) * 1000;
        _timer.Start();
        AppendLog($"Started timed demo: {_scenario.Text}, duration {_durationMinutes.Value} min, every {_intervalSeconds.Value} sec, samples {_remainingSamples}.");
        TimerTick();
    }

    private void TimerTick()
    {
        if (_devices.SelectedItem is not DeviceItem item)
        {
            StopDemo("No selected device.");
            return;
        }

        if (_remainingSamples <= 0)
        {
            StopDemo("Demo completed.");
            return;
        }

        var sample = BuildSample(item.Device, _sentSamples, singleReading: false);
        var result = _services.GetRequiredService<IMeasurementService>().Ingest(sample);
        _sentSamples++;
        _remainingSamples--;
        _status.Text = $"Demo running: {_remainingSamples} samples remaining.";
        AppendLog($"{DateTime.Now:HH:mm:ss} | {_scenario.Text} | {sample.DeviceId} | CO₂ {sample.Co2Ppm} ppm | {sample.TempC:0.0}°C | {sample.HumidityRh:0.0}% | {sample.SensorStatus} | {result.Message}");

        if (_remainingSamples <= 0)
        {
            StopDemo("Demo completed.");
        }
    }

    private MeasurementPostDto BuildSample(DeviceRecord device, int step, bool singleReading)
    {
        var scenario = _scenario.SelectedItem?.ToString() ?? "Manual values";
        var co2 = (int)_manualCo2.Value;
        var temp = (double)_manualTemp.Value;
        var humidity = (double)_manualHumidity.Value;
        var status = "OK";

        switch (scenario)
        {
            case "Normal stable air":
                co2 = 720 + _random.Next(-40, 60);
                temp = 22.4 + _random.NextDouble() * 1.5;
                humidity = 39 + _random.NextDouble() * 5;
                break;

            case "Rising CO₂ to warning/critical":
                co2 = Math.Min(1850, 700 + step * 85 + _random.Next(-35, 45));
                temp = 22.8 + Math.Min(3.0, step * 0.06) + _random.NextDouble();
                humidity = 40 + Math.Min(8.0, step * 0.08) + _random.NextDouble() * 2;
                break;

            case "Recovery sequence":
                co2 = step switch
                {
                    0 => 1700,
                    1 => 1550,
                    2 => 1300,
                    3 => 1050,
                    4 => 880,
                    _ => Math.Max(720, 850 - (step - 4) * 20 + _random.Next(-20, 20))
                };
                temp = 24.5 - Math.Min(2.0, step * 0.08) + _random.NextDouble() * 0.5;
                humidity = 45 - Math.Min(6.0, step * 0.12) + _random.NextDouble();
                break;

            case "Working day wave":
                var wave = Math.Sin(step / 8.0);
                co2 = 850 + (int)(wave * 450) + _random.Next(-80, 90);
                co2 = Math.Clamp(co2, 650, 1650);
                temp = 22.5 + wave * 1.2 + _random.NextDouble() * 0.5;
                humidity = 40 + wave * 4 + _random.NextDouble();
                break;

            case "Sensor error":
                co2 = Math.Max(400, (int)_manualCo2.Value);
                temp = (double)_manualTemp.Value;
                humidity = (double)_manualHumidity.Value;
                status = "ERROR";
                break;

            case "Manual values":
            default:
                if (!singleReading)
                {
                    co2 += _random.Next(-20, 21);
                    temp += (_random.NextDouble() - 0.5) * 0.4;
                    humidity += (_random.NextDouble() - 0.5) * 1.0;
                }
                break;
        }

        co2 = Math.Clamp(co2, 400, 5000);
        temp = Math.Clamp(temp, -20, 60);
        humidity = Math.Clamp(humidity, 0, 100);
        _fakeUptime += Math.Max(1, (int)_intervalSeconds.Value);

        return new MeasurementPostDto
        {
            DeviceId = device.DeviceId,
            ApiKey = device.ApiKey,
            TimestampUtc = DateTime.UtcNow,
            Co2Ppm = co2,
            TempC = Math.Round(temp, 1),
            HumidityRh = Math.Round(humidity, 1),
            WifiRssi = -50 + _random.Next(-18, 8),
            UptimeSeconds = _fakeUptime,
            SensorStatus = status
        };
    }

    private void StopDemo(string message)
    {
        _timer.Stop();
        _status.Text = message;
        AppendLog(message);
    }

    private void AppendLog(string message)
    {
        if (_log.TextLength > 20000)
        {
            _log.Clear();
            _log.AppendText("Log trimmed.\r\n");
        }
        _log.AppendText(message + Environment.NewLine);
    }

    private sealed record DeviceItem(DeviceRecord Device)
    {
        public override string ToString() => $"{Device.RegionName} / {Device.Name} ({Device.DeviceId})";
    }
}
