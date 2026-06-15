using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Dtos;

namespace AirQualityMonitor.Application.Interfaces;

public interface IMeasurementService
{
    MeasurementPostResultDto Ingest(MeasurementPostDto dto);
    List<MeasurementRecord> GetLatestPerDevice();
    List<MeasurementRecord> GetRecent(int limit = 200);
}
