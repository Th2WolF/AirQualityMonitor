namespace AirQualityMonitor.Application.Models;

public sealed class DeviceRecord
{
    public int Id { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int RegionId { get; set; }
    public string RegionName { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime? LastSeenUtc { get; set; }
    public DateTime CreatedUtc { get; set; }
}
