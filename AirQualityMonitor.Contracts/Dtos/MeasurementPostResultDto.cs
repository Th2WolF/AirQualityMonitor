using System.Text.Json.Serialization;

namespace AirQualityMonitor.Contracts.Dtos;

public sealed class MeasurementPostResultDto
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}
