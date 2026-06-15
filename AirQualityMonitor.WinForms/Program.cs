using AirQualityMonitor.Infrastructure;
using AirQualityMonitor.Infrastructure.Data;
using AirQualityMonitor.WinForms.Forms;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var dataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AirQualityMonitor");
        var dbPath = Path.Combine(dataDir, "air_quality_monitor.sqlite");

        var services = new ServiceCollection();
        services.AddAirQualityInfrastructure(dbPath);
        var provider = services.BuildServiceProvider();

        provider.GetRequiredService<DatabaseInitializer>().Initialize();

        using var login = new LoginForm(provider);
        if (login.ShowDialog() == DialogResult.OK && login.SessionUser != null)
        {
            System.Windows.Forms.Application.Run(new MainForm(provider, login.SessionUser));
        }
    }
}
