using AirQualityMonitor.Application.Models;

namespace AirQualityMonitor.Application.Interfaces;

public interface IAuthService
{
    SessionUser? Login(string username, string password);
}
