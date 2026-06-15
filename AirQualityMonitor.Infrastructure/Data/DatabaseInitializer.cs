using AirQualityMonitor.Contracts.Enums;
using AirQualityMonitor.Infrastructure.Security;

namespace AirQualityMonitor.Infrastructure.Data;

public sealed class DatabaseInitializer
{
    private readonly SqliteConnectionFactory _factory;
    private readonly PasswordHasher _passwordHasher;

    public DatabaseInitializer(SqliteConnectionFactory factory, PasswordHasher passwordHasher)
    {
        _factory = factory;
        _passwordHasher = passwordHasher;
    }

    public void Initialize()
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();

        command.CommandText = @"
CREATE TABLE IF NOT EXISTS users (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    username TEXT NOT NULL UNIQUE,
    password_hash TEXT NOT NULL,
    role TEXT NOT NULL,
    is_active INTEGER NOT NULL DEFAULT 1,
    created_utc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS regions (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    name TEXT NOT NULL UNIQUE,
    description TEXT NOT NULL DEFAULT '',
    created_utc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS devices (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id TEXT NOT NULL UNIQUE,
    name TEXT NOT NULL,
    region_id INTEGER NOT NULL,
    api_key TEXT NOT NULL,
    is_active INTEGER NOT NULL DEFAULT 1,
    last_seen_utc TEXT NULL,
    created_utc TEXT NOT NULL,
    FOREIGN KEY(region_id) REFERENCES regions(id) ON DELETE RESTRICT
);

CREATE TABLE IF NOT EXISTS measurements (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id TEXT NOT NULL,
    ts_utc TEXT NOT NULL,
    co2_ppm INTEGER NOT NULL,
    temp_c REAL NOT NULL,
    humidity_rh REAL NOT NULL,
    wifi_rssi INTEGER NOT NULL,
    uptime_seconds INTEGER NOT NULL,
    sensor_status TEXT NOT NULL,
    FOREIGN KEY(device_id) REFERENCES devices(device_id) ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS idx_measurements_device_ts ON measurements(device_id, ts_utc);
CREATE INDEX IF NOT EXISTS idx_measurements_ts ON measurements(ts_utc);

CREATE TABLE IF NOT EXISTS events (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    device_id TEXT NOT NULL,
    region_id INTEGER NULL,
    ts_utc TEXT NOT NULL,
    event_type TEXT NOT NULL,
    severity TEXT NOT NULL,
    title TEXT NOT NULL,
    message TEXT NOT NULL,
    data_json TEXT NOT NULL DEFAULT '',
    FOREIGN KEY(device_id) REFERENCES devices(device_id) ON DELETE CASCADE,
    FOREIGN KEY(region_id) REFERENCES regions(id) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS idx_events_device_ts ON events(device_id, ts_utc);

CREATE TABLE IF NOT EXISTS system_logs (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    ts_utc TEXT NOT NULL,
    level TEXT NOT NULL,
    source TEXT NOT NULL,
    message TEXT NOT NULL,
    data_json TEXT NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS settings (
    key TEXT PRIMARY KEY,
    value TEXT NOT NULL
);
";
        command.ExecuteNonQuery();

        SeedDefaults(connection);
    }

    private void SeedDefaults(Microsoft.Data.Sqlite.SqliteConnection connection)
    {
        InsertSetting(connection, "co2.warning.ppm", "1000");
        InsertSetting(connection, "co2.critical.ppm", "1400");
        InsertSetting(connection, "co2.cooldown.minutes", "10");
        InsertSetting(connection, "device.offline.minutes", "5");
        InsertSetting(connection, "ui.refresh.seconds", "2");
        InsertSetting(connection, "notifications.enabled", "1");

        using var countCommand = connection.CreateCommand();
        countCommand.CommandText = "SELECT COUNT(*) FROM users WHERE username = 'admin';";
        var exists = Convert.ToInt32(countCommand.ExecuteScalar()) > 0;
        if (!exists)
        {
            using var insert = connection.CreateCommand();
            insert.CommandText = @"
INSERT INTO users(username, password_hash, role, is_active, created_utc)
VALUES ($username, $password_hash, $role, 1, $created_utc);";
            insert.Parameters.AddWithValue("$username", "admin");
            insert.Parameters.AddWithValue("$password_hash", _passwordHasher.Hash("admin123"));
            insert.Parameters.AddWithValue("$role", UserRole.Admin.ToString());
            insert.Parameters.AddWithValue("$created_utc", DateTime.UtcNow.ToString("O"));
            insert.ExecuteNonQuery();
        }
    }

    private static void InsertSetting(Microsoft.Data.Sqlite.SqliteConnection connection, string key, string value)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR IGNORE INTO settings(key, value) VALUES ($key, $value);";
        command.Parameters.AddWithValue("$key", key);
        command.Parameters.AddWithValue("$value", value);
        command.ExecuteNonQuery();
    }
}
