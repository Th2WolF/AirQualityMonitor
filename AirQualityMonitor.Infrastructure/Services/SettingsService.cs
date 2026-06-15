using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Infrastructure.Data;

namespace AirQualityMonitor.Infrastructure.Services;

public sealed class SettingsService : ISettingsService
{
    private readonly SqliteConnectionFactory _factory;

    public SettingsService(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public string Get(string key, string fallbackValue)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT value FROM settings WHERE key = $key;";
        command.Parameters.AddWithValue("$key", key);
        var value = command.ExecuteScalar();
        return value?.ToString() ?? fallbackValue;
    }

    public int GetInt(string key, int fallbackValue)
    {
        return int.TryParse(Get(key, fallbackValue.ToString()), out var value) ? value : fallbackValue;
    }

    public void Set(string key, string value)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO settings(key, value) VALUES ($key, $value)
ON CONFLICT(key) DO UPDATE SET value = excluded.value;";
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }
}
