using AirQualityMonitor.Application.Models;

namespace AirQualityMonitor.Application.Interfaces;

public interface IRegionService
{
    List<RegionRecord> GetAll();
    RegionRecord Create(string name, string description);
    void Update(int id, string name, string description);
    void Delete(int id);
}
