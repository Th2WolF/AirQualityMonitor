using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Infrastructure.Data;
using AirQualityMonitor.Infrastructure.Http;
using AirQualityMonitor.Infrastructure.Security;
using AirQualityMonitor.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace AirQualityMonitor.Infrastructure;

public static class ServiceRegistration
{
    public static IServiceCollection AddAirQualityInfrastructure(this IServiceCollection services, string databasePath)
    {
        services.AddSingleton(new SqliteConnectionFactory(databasePath));
        services.AddSingleton<PasswordHasher>();
        services.AddSingleton<DatabaseInitializer>();

        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<IUserService, UserService>();
        services.AddSingleton<IRegionService, RegionService>();
        services.AddSingleton<IDeviceService, DeviceService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<ISystemLogService, SystemLogService>();
        services.AddSingleton<IEventService, EventService>();
        services.AddSingleton<IMeasurementService, MeasurementService>();
        services.AddSingleton<EmbeddedHttpServer>();

        return services;
    }
}
