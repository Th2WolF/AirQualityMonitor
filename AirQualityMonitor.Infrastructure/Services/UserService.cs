using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Enums;
using AirQualityMonitor.Infrastructure.Data;
using AirQualityMonitor.Infrastructure.Security;

namespace AirQualityMonitor.Infrastructure.Services;

public sealed class UserService : IUserService
{
    private readonly SqliteConnectionFactory _factory;
    private readonly PasswordHasher _passwordHasher;

    public UserService(SqliteConnectionFactory factory, PasswordHasher passwordHasher)
    {
        _factory = factory;
        _passwordHasher = passwordHasher;
    }

    public List<UserRecord> GetAll()
    {
        var result = new List<UserRecord>();
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, username, role, is_active, created_utc FROM users ORDER BY username;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new UserRecord
            {
                Id = reader.GetInt32(0),
                Username = reader.GetString(1),
                Role = Enum.Parse<UserRole>(reader.GetString(2)),
                IsActive = reader.GetInt32(3) == 1,
                CreatedUtc = DateTime.Parse(reader.GetString(4)).ToUniversalTime()
            });
        }
        return result;
    }

    public UserRecord Create(string username, string password, UserRole role)
    {
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("Username is required.");
        if (string.IsNullOrWhiteSpace(password)) throw new ArgumentException("Password is required.");

        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO users(username, password_hash, role, is_active, created_utc)
VALUES ($username, $password_hash, $role, 1, $created_utc);
SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("$username", username.Trim());
        command.Parameters.AddWithValue("$password_hash", _passwordHasher.Hash(password));
        command.Parameters.AddWithValue("$role", role.ToString());
        command.Parameters.AddWithValue("$created_utc", DateTime.UtcNow.ToString("O"));
        var id = Convert.ToInt32(command.ExecuteScalar());

        return GetAll().First(x => x.Id == id);
    }

    public void SetActive(int userId, bool isActive)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE users SET is_active = $is_active WHERE id = $id;";
        command.Parameters.AddWithValue("$is_active", isActive ? 1 : 0);
        command.Parameters.AddWithValue("$id", userId);
        command.ExecuteNonQuery();
    }
}
