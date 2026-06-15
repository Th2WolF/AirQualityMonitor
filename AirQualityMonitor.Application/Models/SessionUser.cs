using AirQualityMonitor.Contracts.Enums;

namespace AirQualityMonitor.Application.Models;

public sealed class SessionUser
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public UserRole Role { get; set; }

    public bool IsAdmin => Role == UserRole.Admin;
}
