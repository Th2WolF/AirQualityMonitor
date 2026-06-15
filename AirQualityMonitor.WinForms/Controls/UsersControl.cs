using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Enums;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class UsersControl : UserControl
{
    private readonly IServiceProvider _services;
    private readonly DataGridView _grid = new() { Dock = DockStyle.Fill, ReadOnly = true, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, SelectionMode = DataGridViewSelectionMode.FullRowSelect };
    private readonly TextBox _username = new() { PlaceholderText = "Username" };
    private readonly TextBox _password = new() { PlaceholderText = "Password" };
    private readonly ComboBox _role = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };

    public UsersControl(IServiceProvider services)
    {
        _services = services;
        BackColor = Ui.AppBg;
        Ui.ApplyGridTheme(_grid);

        _password.UseSystemPasswordChar = true;
        _role.DataSource = Enum.GetValues<UserRole>();

        var top = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 50,
            Padding = new Padding(0, 8, 0, 6),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            BackColor = Ui.AppBg
        };
        _username.Width = 180;
        _username.Height = 30;
        _password.Width = 180;
        _password.Height = 30;
        _role.Width = 130;
        _role.Height = 30;
        var add = Ui.ActionButton("Add", 90);
        var disable = Ui.ActionButton("Toggle active", 125);
        add.Click += (_, _) => AddUser();
        disable.Click += (_, _) => ToggleActive();
        _grid.SelectionChanged += (_, _) => PopulateSelectedUser();
        top.Controls.AddRange([_username, _password, _role, add, disable]);

        Controls.Add(_grid);
        Controls.Add(top);
        Controls.Add(Ui.Title("Users"));
        RefreshData();
    }

    private void RefreshData()
    {
        _grid.DataSource = _services.GetRequiredService<IUserService>().GetAll();
        PopulateSelectedUser();
    }

    private void PopulateSelectedUser()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserRecord user) return;
        _username.Text = user.Username;
        _password.Clear();
        _role.SelectedItem = user.Role;
    }

    private void AddUser()
    {
        try
        {
            var role = (UserRole)_role.SelectedItem!;
            _services.GetRequiredService<IUserService>().Create(_username.Text, _password.Text, role);
            _username.Clear();
            _password.Clear();
            RefreshData();
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "User error"); }
    }

    private void ToggleActive()
    {
        if (_grid.CurrentRow?.DataBoundItem is not UserRecord user) return;
        _services.GetRequiredService<IUserService>().SetActive(user.Id, !user.IsActive);
        RefreshData();
    }
}
