using AirQualityMonitor.Contracts.Enums;

namespace AirQualityMonitor.Application.Models;

public sealed class UserRecord
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedUtc { get; set; }
}
