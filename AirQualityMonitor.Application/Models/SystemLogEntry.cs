namespace AirQualityMonitor.Application.Models;

public sealed class SystemLogEntry
{
    public DateTime TimestampUtc { get; init; } = DateTime.UtcNow;
    public string Level { get; init; } = "Info";
    public string Source { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}
