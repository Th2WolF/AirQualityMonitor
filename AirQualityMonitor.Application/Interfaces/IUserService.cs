using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Enums;

namespace AirQualityMonitor.Application.Interfaces;

public interface IUserService
{
    List<UserRecord> GetAll();
    UserRecord Create(string username, string password, UserRole role);
    void SetActive(int userId, bool isActive);
}
