using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Enums;
using AirQualityMonitor.Infrastructure.Data;

namespace AirQualityMonitor.Infrastructure.Services;

public sealed class EventService : IEventService
{
    private readonly SqliteConnectionFactory _factory;

    public EventService(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public void Add(string deviceId, int? regionId, EventType eventType, EventSeverity severity, string title, string message, string dataJson = "")
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO events(device_id, region_id, ts_utc, event_type, severity, title, message, data_json)
VALUES ($device_id, $region_id, $ts_utc, $event_type, $severity, $title, $message, $data_json);";
        command.Parameters.AddWithValue("$device_id", deviceId);
        command.Parameters.AddWithValue("$region_id", regionId.HasValue ? regionId.Value : (object)DBNull.Value);
        command.Parameters.AddWithValue("$ts_utc", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$event_type", eventType.ToString());
        command.Parameters.AddWithValue("$severity", severity.ToString());
        command.Parameters.AddWithValue("$title", title);
        command.Parameters.AddWithValue("$message", message);
        command.Parameters.AddWithValue("$data_json", dataJson);
        command.ExecuteNonQuery();
    }

    public bool HasRecentEvent(string deviceId, EventType eventType, TimeSpan within)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT COUNT(*)
FROM events
WHERE device_id = $device_id
  AND event_type = $event_type
  AND ts_utc >= $cutoff;";
        command.Parameters.AddWithValue("$device_id", deviceId);
        command.Parameters.AddWithValue("$event_type", eventType.ToString());
        command.Parameters.AddWithValue("$cutoff", DateTime.UtcNow.Subtract(within).ToString("O"));
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    public void CheckOfflineDevices(IEnumerable<DeviceRecord> devices, TimeSpan offlineAfter, TimeSpan cooldown)
    {
        var cutoff = DateTime.UtcNow.Subtract(offlineAfter);

        foreach (var device in devices.Where(d => d.IsActive))
        {
            if (!device.LastSeenUtc.HasValue) continue;
            if (device.LastSeenUtc.Value >= cutoff) continue;
            if (HasRecentEvent(device.DeviceId, EventType.DeviceOffline, cooldown)) continue;

            Add(
                device.DeviceId,
                device.RegionId,
                EventType.DeviceOffline,
                EventSeverity.Warning,
                "Device offline",
                $"Device '{device.Name}' has not sent data since {device.LastSeenUtc.Value.ToLocalTime():yyyy-MM-dd HH:mm:ss}.");
        }
    }

    public List<EventRecord> GetRecent(int limit = 200)
    {
        var result = new List<EventRecord>();
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT e.id, e.device_id, e.region_id, IFNULL(r.name, ''), e.ts_utc, e.event_type, e.severity, e.title, e.message, e.data_json
FROM events e
LEFT JOIN regions r ON r.id = e.region_id
ORDER BY e.ts_utc DESC
LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new EventRecord
            {
                Id = reader.GetInt64(0),
                DeviceId = reader.GetString(1),
                RegionId = reader.IsDBNull(2) ? null : reader.GetInt32(2),
                RegionName = reader.GetString(3),
                TimestampUtc = DateTime.Parse(reader.GetString(4)).ToUniversalTime(),
                EventType = Enum.Parse<EventType>(reader.GetString(5)),
                Severity = Enum.Parse<EventSeverity>(reader.GetString(6)),
                Title = reader.GetString(7),
                Message = reader.GetString(8),
                DataJson = reader.GetString(9)
            });
        }
        return result;
    }
}
