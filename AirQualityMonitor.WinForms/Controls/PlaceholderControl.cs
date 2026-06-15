using AirQualityMonitor.WinForms.Theme;

namespace AirQualityMonitor.WinForms.Controls;

public sealed class PlaceholderControl : UserControl
{
    public PlaceholderControl(string title, string message)
    {
        BackColor = Ui.AppBg;
        ForeColor = Ui.Text;

        var label = new Label
        {
            Dock = DockStyle.Fill,
            Text = title + Environment.NewLine + Environment.NewLine + message,
            ForeColor = Ui.Text,
            Font = new Font("Segoe UI", 12),
            TextAlign = ContentAlignment.MiddleCenter
        };
        Controls.Add(label);
    }
}
