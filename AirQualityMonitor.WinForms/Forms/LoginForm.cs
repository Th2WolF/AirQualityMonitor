using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms.Forms;

public sealed class LoginForm : Form
{
    private readonly IServiceProvider _services;
    private readonly TextBox _username = new() { Text = "admin" };
    private readonly TextBox _password = new() { UseSystemPasswordChar = true, Text = "admin123" };
    private readonly Label _status = new() { AutoSize = false, Height = 28, ForeColor = Color.IndianRed };

    public SessionUser? SessionUser { get; private set; }

    public LoginForm(IServiceProvider services)
    {
        _services = services;
        Text = "AirQualityMonitor - Login";
        Width = 420;
        Height = 260;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 2,
            RowCount = 5
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var title = new Label
        {
            Text = "Indoor Air Quality Monitor",
            Font = new Font("Segoe UI", 14, FontStyle.Bold),
            ForeColor = Ui.Text,
            AutoSize = false,
            Height = 35,
            Dock = DockStyle.Fill
        };
        panel.Controls.Add(title, 0, 0);
        panel.SetColumnSpan(title, 2);

        AddRow(panel, 1, "Username", _username);
        AddRow(panel, 2, "Password", _password);

        var loginButton = new Button
        {
            Text = "Login",
            Height = 36,
            Dock = DockStyle.Fill,
            BackColor = Ui.Accent,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        loginButton.Click += (_, _) => TryLogin();
        panel.Controls.Add(loginButton, 1, 3);
        panel.Controls.Add(_status, 0, 4);
        panel.SetColumnSpan(_status, 2);

        Controls.Add(panel);
        AcceptButton = loginButton;
    }

    private void AddRow(TableLayoutPanel panel, int row, string label, TextBox textBox)
    {
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        panel.Controls.Add(new Label { Text = label, ForeColor = Ui.TextDim, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, row);
        textBox.Dock = DockStyle.Fill;
        panel.Controls.Add(textBox, 1, row);
    }

    private void TryLogin()
    {
        var auth = _services.GetRequiredService<IAuthService>();
        var user = auth.Login(_username.Text, _password.Text);
        if (user == null)
        {
            _status.Text = "Invalid username/password or inactive account.";
            return;
        }

        SessionUser = user;
        DialogResult = DialogResult.OK;
        Close();
    }
}
