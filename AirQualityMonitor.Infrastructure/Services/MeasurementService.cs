using System.Text.Json;
using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Dtos;
using AirQualityMonitor.Contracts.Enums;
using AirQualityMonitor.Infrastructure.Data;

namespace AirQualityMonitor.Infrastructure.Services;

public sealed class MeasurementService : IMeasurementService
{
    private readonly SqliteConnectionFactory _factory;
    private readonly IDeviceService _deviceService;
    private readonly IEventService _eventService;
    private readonly ISettingsService _settingsService;
    private readonly ISystemLogService _logService;

    public MeasurementService(
        SqliteConnectionFactory factory,
        IDeviceService deviceService,
        IEventService eventService,
        ISettingsService settingsService,
        ISystemLogService logService)
    {
        _factory = factory;
        _deviceService = deviceService;
        _eventService = eventService;
        _settingsService = settingsService;
        _logService = logService;
    }

    public MeasurementPostResultDto Ingest(MeasurementPostDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.DeviceId))
            return LogFail("unknown", "Missing device_id.");

        var device = _deviceService.FindByDeviceId(dto.DeviceId);
        if (device == null)
            return LogFail(dto.DeviceId, $"Unknown device_id '{dto.DeviceId}'. Add the device in Admin > Devices first.");

        if (!device.IsActive)
            return LogFail(dto.DeviceId, $"Device '{dto.DeviceId}' is disabled.");

        if (!string.Equals(device.ApiKey, dto.ApiKey, StringComparison.Ordinal))
            return LogFail(dto.DeviceId, "Invalid api_key.");

        var validationError = ValidateMeasurementValues(dto);
        if (validationError != null)
            return LogFail(dto.DeviceId, validationError);

        var tsUtc = (dto.TimestampUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (tsUtc > DateTime.UtcNow.AddMinutes(10))
            return LogFail(dto.DeviceId, "Timestamp cannot be more than 10 minutes in the future.");

        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO measurements(device_id, ts_utc, co2_ppm, temp_c, humidity_rh, wifi_rssi, uptime_seconds, sensor_status)
VALUES ($device_id, $ts_utc, $co2_ppm, $temp_c, $humidity_rh, $wifi_rssi, $uptime_seconds, $sensor_status);";
        command.Parameters.AddWithValue("$device_id", dto.DeviceId);
        command.Parameters.AddWithValue("$ts_utc", tsUtc.ToString("O"));
        command.Parameters.AddWithValue("$co2_ppm", dto.Co2Ppm);
        command.Parameters.AddWithValue("$temp_c", dto.TempC);
        command.Parameters.AddWithValue("$humidity_rh", dto.HumidityRh);
        command.Parameters.AddWithValue("$wifi_rssi", dto.WifiRssi);
        command.Parameters.AddWithValue("$uptime_seconds", dto.UptimeSeconds);
        command.Parameters.AddWithValue("$sensor_status", dto.SensorStatus);
        command.ExecuteNonQuery();

        _deviceService.UpdateLastSeen(dto.DeviceId, tsUtc);
        CheckSimpleRules(device, dto);
        _logService.Info("Measurement", $"Accepted {dto.DeviceId}: CO₂ {dto.Co2Ppm} ppm, {dto.TempC:0.0} °C, {dto.HumidityRh:0.0}%.");

        return new MeasurementPostResultDto { Ok = true, Message = "Measurement accepted." };
    }

    public List<MeasurementRecord> GetLatestPerDevice()
    {
        var result = new List<MeasurementRecord>();
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT m.id, m.device_id, d.name, IFNULL(r.name, ''), m.ts_utc, m.co2_ppm, m.temp_c, m.humidity_rh, m.wifi_rssi, m.uptime_seconds, m.sensor_status
FROM measurements m
JOIN (
    SELECT device_id, MAX(ts_utc) AS max_ts
    FROM measurements
    GROUP BY device_id
) latest ON latest.device_id = m.device_id AND latest.max_ts = m.ts_utc
LEFT JOIN devices d ON d.device_id = m.device_id
LEFT JOIN regions r ON r.id = d.region_id
ORDER BY r.name, d.name;";
        using var reader = command.ExecuteReader();
        while (reader.Read()) result.Add(Map(reader));
        return result;
    }

    public List<MeasurementRecord> GetRecent(int limit = 200)
    {
        var result = new List<MeasurementRecord>();
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT m.id, m.device_id, IFNULL(d.name, ''), IFNULL(r.name, ''), m.ts_utc, m.co2_ppm, m.temp_c, m.humidity_rh, m.wifi_rssi, m.uptime_seconds, m.sensor_status
FROM measurements m
LEFT JOIN devices d ON d.device_id = m.device_id
LEFT JOIN regions r ON r.id = d.region_id
ORDER BY m.ts_utc DESC
LIMIT $limit;";
        command.Parameters.AddWithValue("$limit", limit);
        using var reader = command.ExecuteReader();
        while (reader.Read()) result.Add(Map(reader));
        return result;
    }

    private void CheckSimpleRules(DeviceRecord device, MeasurementPostDto dto)
    {
        var cooldown = TimeSpan.FromMinutes(_settingsService.GetInt("co2.cooldown.minutes", 10));
        var warning = _settingsService.GetInt("co2.warning.ppm", 1000);
        var critical = _settingsService.GetInt("co2.critical.ppm", 1400);

        if (!string.Equals(dto.SensorStatus, "OK", StringComparison.OrdinalIgnoreCase))
        {
            if (!_eventService.HasRecentEvent(device.DeviceId, EventType.SensorError, cooldown))
            {
                _eventService.Add(device.DeviceId, device.RegionId, EventType.SensorError, EventSeverity.Warning,
                    "Sensor status is not OK", $"Sensor status reported as '{dto.SensorStatus}'.",
                    JsonSerializer.Serialize(dto));
            }
            return;
        }

        if (dto.Co2Ppm >= critical)
        {
            if (!_eventService.HasRecentEvent(device.DeviceId, EventType.Co2Critical, cooldown))
            {
                _eventService.Add(device.DeviceId, device.RegionId, EventType.Co2Critical, EventSeverity.Critical,
                    "Critical CO₂ level", $"CO₂ reached {dto.Co2Ppm} ppm. Ventilation is strongly recommended.",
                    JsonSerializer.Serialize(dto));
            }
        }
        else if (dto.Co2Ppm >= warning)
        {
            if (!_eventService.HasRecentEvent(device.DeviceId, EventType.Co2Warning, cooldown))
            {
                _eventService.Add(device.DeviceId, device.RegionId, EventType.Co2Warning, EventSeverity.Warning,
                    "High CO₂ level", $"CO₂ reached {dto.Co2Ppm} ppm. Ventilation is recommended.",
                    JsonSerializer.Serialize(dto));
            }
        }
        else
        {
            if (HasUnrecoveredCo2Event(device.DeviceId) && !_eventService.HasRecentEvent(device.DeviceId, EventType.Recovered, cooldown))
            {
                _eventService.Add(device.DeviceId, device.RegionId, EventType.Recovered, EventSeverity.Info,
                    "CO₂ returned to normal", $"CO₂ is back to {dto.Co2Ppm} ppm. Air quality is within the normal range.",
                    JsonSerializer.Serialize(dto));
            }
        }
    }

    private bool HasUnrecoveredCo2Event(string deviceId)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT COUNT(*)
FROM events
WHERE device_id = $device_id
  AND event_type IN ($warning, $critical)
  AND ts_utc > IFNULL((
      SELECT MAX(ts_utc)
      FROM events
      WHERE device_id = $device_id
        AND event_type = $recovered
  ), '0001-01-01T00:00:00.0000000Z');";
        command.Parameters.AddWithValue("$device_id", deviceId);
        command.Parameters.AddWithValue("$warning", EventType.Co2Warning.ToString());
        command.Parameters.AddWithValue("$critical", EventType.Co2Critical.ToString());
        command.Parameters.AddWithValue("$recovered", EventType.Recovered.ToString());
        return Convert.ToInt32(command.ExecuteScalar()) > 0;
    }

    private static string? ValidateMeasurementValues(MeasurementPostDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.ApiKey)) return "Missing api_key.";
        if (string.IsNullOrWhiteSpace(dto.SensorStatus)) return "Missing sensor_status.";
        if (dto.Co2Ppm is < 0 or > 10000) return "CO₂ value is outside the accepted range (0-10000 ppm).";
        if (dto.TempC is < -40 or > 80) return "Temperature is outside the accepted range (-40 to 80 °C).";
        if (dto.HumidityRh is < 0 or > 100) return "Humidity is outside the accepted range (0-100%).";
        if (dto.WifiRssi is < -127 or > 0) return "Wi-Fi RSSI is outside the accepted range (-127 to 0 dBm).";
        if (dto.UptimeSeconds < 0) return "Uptime cannot be negative.";
        return null;
    }

    private MeasurementPostResultDto LogFail(string deviceId, string message)
    {
        _logService.Warning("Measurement", $"Rejected {deviceId}: {message}");
        return new MeasurementPostResultDto { Ok = false, Message = message };
    }

    private static MeasurementPostResultDto Fail(string message) => new() { Ok = false, Message = message };

    private static MeasurementRecord Map(Microsoft.Data.Sqlite.SqliteDataReader reader)
    {
        return new MeasurementRecord
        {
            Id = reader.GetInt64(0),
            DeviceId = reader.GetString(1),
            DeviceName = reader.GetString(2),
            RegionName = reader.GetString(3),
            TimestampUtc = DateTime.Parse(reader.GetString(4)).ToUniversalTime(),
            Co2Ppm = reader.GetInt32(5),
            TempC = reader.GetDouble(6),
            HumidityRh = reader.GetDouble(7),
            WifiRssi = reader.GetInt32(8),
            UptimeSeconds = reader.GetInt64(9),
            SensorStatus = reader.GetString(10)
        };
    }
}
