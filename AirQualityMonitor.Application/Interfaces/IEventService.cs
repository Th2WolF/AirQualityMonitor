using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Enums;

namespace AirQualityMonitor.Application.Interfaces;

public interface IEventService
{
    void Add(string deviceId, int? regionId, EventType eventType, EventSeverity severity, string title, string message, string dataJson = "");
    bool HasRecentEvent(string deviceId, EventType eventType, TimeSpan within);
    void CheckOfflineDevices(IEnumerable<DeviceRecord> devices, TimeSpan offlineAfter, TimeSpan cooldown);
    List<EventRecord> GetRecent(int limit = 200);
}
