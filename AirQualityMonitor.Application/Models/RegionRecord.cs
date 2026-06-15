namespace AirQualityMonitor.Application.Models;

public sealed class RegionRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedUtc { get; set; }
}
