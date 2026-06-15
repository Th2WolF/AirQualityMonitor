using AirQualityMonitor.Application.Models;

namespace AirQualityMonitor.Application.Interfaces;

public interface ISystemLogService
{
    void Info(string source, string message);
    void Warning(string source, string message);
    void Error(string source, string message);
    List<SystemLogEntry> GetRecent(int limit = 300);
    void Clear();
}
