using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class DevicesControl : UserControl
{
    private readonly IServiceProvider _services;
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly TextBox _deviceId = new() { PlaceholderText = "device_id e.g. room-01" };
    private readonly TextBox _name = new() { PlaceholderText = "Device name" };
    private readonly ComboBox _regions = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160 };

    public DevicesControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        Ui.ApplyGridTheme(_grid);


        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(0, 8, 0, 6),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Ui.AppBg
        };
        _deviceId.Width = 220;
        _deviceId.Height = 30;
        _name.Width = 200;
        _name.Height = 30;
        _regions.Width = 220;
        _regions.Height = 30;
        var add = Ui.ActionButton("Add", 90);
        var del = Ui.ActionButton("Delete", 100);
        var copy = Ui.ActionButton("Copy API key", 120);
        add.Click += (_, _) => AddDevice();
        del.Click += (_, _) => DeleteSelected();
        copy.Click += (_, _) => CopyApiKey();
        top.Controls.AddRange([_deviceId, _name, _regions, add, del, copy]);

        Controls.Add(_grid);
        Controls.Add(top);
        Controls.Add(Ui.Title("Devices"));
        LoadRegions();
        RefreshData();
    }

    private void LoadRegions()
    {
        var regions = _services.GetRequiredService<IRegionService>().GetAll();
        _regions.DataSource = regions;
        _regions.DisplayMember = nameof(RegionRecord.Name);
        _regions.ValueMember = nameof(RegionRecord.Id);
    }

    private void RefreshData()
    {
        _grid.DataSource = _services.GetRequiredService<IDeviceService>().GetAll();
    }

    private void AddDevice()
    {
        if (_regions.SelectedItem is not RegionRecord region)
        {
            MessageBox.Show("Create a region first.");
            return;
        }

        try
        {
            _services.GetRequiredService<IDeviceService>().Create(_deviceId.Text, _name.Text, region.Id);
            _deviceId.Clear();
            _name.Clear();
            RefreshData();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Device error"); }
    }

    private void DeleteSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DeviceRecord device) return;
        if (MessageBox.Show($"Delete device '{device.Name}'?", "Confirm", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try
        {
            _services.GetRequiredService<IDeviceService>().Delete(device.Id);
            RefreshData();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Delete failed"); }
    }

    private void CopyApiKey()
    {
        if (_grid.CurrentRow?.DataBoundItem is not DeviceRecord device) return;
        Clipboard.SetText(device.ApiKey);
        MessageBox.Show("API key copied.");
    }
}
