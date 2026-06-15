using AirQualityMonitor.Application.Models;

namespace AirQualityMonitor.Application.Interfaces;

public interface IDeviceService
{
    List<DeviceRecord> GetAll();
    DeviceRecord? FindByDeviceId(string deviceId);
    DeviceRecord Create(string deviceId, string name, int regionId);
    void Update(int id, string deviceId, string name, int regionId, bool isActive);
    void Delete(int id);
    void UpdateLastSeen(string deviceId, DateTime timestampUtc);
}
