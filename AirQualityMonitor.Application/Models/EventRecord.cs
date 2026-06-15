using AirQualityMonitor.Contracts.Enums;

namespace AirQualityMonitor.Application.Models;

public sealed class EventRecord
{
    public long Id { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public int? RegionId { get; set; }
    public string RegionName { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public EventType EventType { get; set; }
    public EventSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string DataJson { get; set; } = string.Empty;
}
