namespace AirQualityMonitor.Application.Models;

public sealed class MeasurementRecord
{
    public long Id { get; set; }
    public string DeviceId { get; set; } = string.Empty;
    public string DeviceName { get; set; } = string.Empty;
    public string RegionName { get; set; } = string.Empty;
    public DateTime TimestampUtc { get; set; }
    public int Co2Ppm { get; set; }
    public double TempC { get; set; }
    public double HumidityRh { get; set; }
    public int WifiRssi { get; set; }
    public long UptimeSeconds { get; set; }
    public string SensorStatus { get; set; } = string.Empty;
}
