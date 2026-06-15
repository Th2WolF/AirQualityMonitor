using System.Text.Json.Serialization;

namespace AirQualityMonitor.Contracts.Dtos;

public sealed class MeasurementPostDto
{
    [JsonPropertyName("device_id")]
    public string DeviceId { get; set; } = string.Empty;

    [JsonPropertyName("api_key")]
    public string ApiKey { get; set; } = string.Empty;

    [JsonPropertyName("ts_utc")]
    public DateTime? TimestampUtc { get; set; }

    [JsonPropertyName("co2_ppm")]
    public int Co2Ppm { get; set; }

    [JsonPropertyName("temp_c")]
    public double TempC { get; set; }

    [JsonPropertyName("humidity_rh")]
    public double HumidityRh { get; set; }

    [JsonPropertyName("wifi_rssi")]
    public int WifiRssi { get; set; }

    [JsonPropertyName("uptime_seconds")]
    public long UptimeSeconds { get; set; }

    [JsonPropertyName("sensor_status")]
    public string SensorStatus { get; set; } = "OK";
}
