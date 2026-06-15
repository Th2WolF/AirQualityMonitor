using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class RegionsControl : UserControl
{
    private readonly IServiceProvider _services;
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly TextBox _name = new() { PlaceholderText = "Region name" };
    private readonly TextBox _description = new() { PlaceholderText = "Description" };

    public RegionsControl(IServiceProvider services)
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
        _name.Width = 210;
        _name.Height = 30;
        _description.Width = 330;
        _description.Height = 30;
        var add = Ui.ActionButton("Add", 90);
        var del = Ui.ActionButton("Delete", 100);
        add.Click += (_, _) => AddRegion();
        del.Click += (_, _) => DeleteSelected();
        top.Controls.AddRange([_name, _description, add, del]);

        Controls.Add(_grid);
        Controls.Add(top);
        Controls.Add(Ui.Title("Regions"));
        RefreshData();
    }

    private void RefreshData()
    {
        _grid.DataSource = _services.GetRequiredService<IRegionService>().GetAll();
    }

    private void AddRegion()
    {
        try
        {
            _services.GetRequiredService<IRegionService>().Create(_name.Text, _description.Text);
            _name.Clear();
            _description.Clear();
            RefreshData();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Region error"); }
    }

    private void DeleteSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not AirQualityMonitor.Application.Models.RegionRecord region) return;
        if (MessageBox.Show($"Delete region '{region.Name}'?", "Confirm", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        try
        {
            _services.GetRequiredService<IRegionService>().Delete(region.Id);
            RefreshData();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Delete failed"); }
    }
}
