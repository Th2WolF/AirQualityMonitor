using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Infrastructure.Data;

namespace AirQualityMonitor.Infrastructure.Services;

public sealed class DeviceService : IDeviceService
{
    private readonly SqliteConnectionFactory _factory;

    public DeviceService(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public List<DeviceRecord> GetAll()
    {
        var result = new List<DeviceRecord>();
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT d.id, d.device_id, d.name, d.region_id, IFNULL(r.name, ''), d.api_key, d.is_active, d.last_seen_utc, d.created_utc
FROM devices d
LEFT JOIN regions r ON r.id = d.region_id
ORDER BY r.name, d.name;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(Map(reader));
        }
        return result;
    }

    public DeviceRecord? FindByDeviceId(string deviceId)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT d.id, d.device_id, d.name, d.region_id, IFNULL(r.name, ''), d.api_key, d.is_active, d.last_seen_utc, d.created_utc
FROM devices d
LEFT JOIN regions r ON r.id = d.region_id
WHERE d.device_id = $device_id;";
        command.Parameters.AddWithValue("$device_id", deviceId);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public DeviceRecord Create(string deviceId, string name, int regionId)
    {
        if (string.IsNullOrWhiteSpace(deviceId)) throw new ArgumentException("Device ID is required.");
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Device name is required.");

        var apiKey = Guid.NewGuid().ToString("N");
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO devices(device_id, name, region_id, api_key, is_active, created_utc)
VALUES ($device_id, $name, $region_id, $api_key, 1, $created_utc);
SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("$device_id", deviceId.Trim());
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$region_id", regionId);
        command.Parameters.AddWithValue("$api_key", apiKey);
        command.Parameters.AddWithValue("$created_utc", DateTime.UtcNow.ToString("O"));
        var id = Convert.ToInt32(command.ExecuteScalar());
        return GetAll().First(x => x.Id == id);
    }

    public void Update(int id, string deviceId, string name, int regionId, bool isActive)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
UPDATE devices
SET device_id = $device_id,
    name = $name,
    region_id = $region_id,
    is_active = $is_active
WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$device_id", deviceId.Trim());
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$region_id", regionId);
        command.Parameters.AddWithValue("$is_active", isActive ? 1 : 0);
        command.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM devices WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }

    public void UpdateLastSeen(string deviceId, DateTime timestampUtc)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE devices SET last_seen_utc = $last_seen_utc WHERE device_id = $device_id;";
        command.Parameters.AddWithValue("$last_seen_utc", timestampUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$device_id", deviceId);
        command.ExecuteNonQuery();
    }

    private static DeviceRecord Map(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        return new DeviceRecord
        {
            Id = reader.GetInt32(0),
            DeviceId = reader.GetString(1),
            Name = reader.GetString(2),
            RegionId = reader.GetInt32(3),
            RegionName = reader.GetString(4),
            ApiKey = reader.GetString(5),
            IsActive = reader.GetInt32(6) == 1,
            LastSeenUtc = reader.IsDBNull(7) ? null : DateTime.Parse(reader.GetString(7)).ToUniversalTime(),
            CreatedUtc = DateTime.Parse(reader.GetString(8)).ToUniversalTime()
        };
    }
}
