using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Contracts.Enums;
using AirQualityMonitor.Infrastructure.Data;
using AirQualityMonitor.Infrastructure.Security;

namespace AirQualityMonitor.Infrastructure.Services;

public sealed class AuthService : IAuthService
{
    private readonly SqliteConnectionFactory _factory;
    private readonly PasswordHasher _passwordHasher;

    public AuthService(SqliteConnectionFactory factory, PasswordHasher passwordHasher)
    {
        _factory = factory;
        _passwordHasher = passwordHasher;
    }

    public SessionUser? Login(string username, string password)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
SELECT id, username, password_hash, role, is_active
FROM users
WHERE username = $username;";
        command.Parameters.AddWithValue("$username", username.Trim());

        using var reader = command.ExecuteReader();
        if (!reader.Read()) return null;

        var isActive = reader.GetInt32(4) == 1;
        if (!isActive) return null;

        var hash = reader.GetString(2);
        if (!_passwordHasher.Verify(password, hash)) return null;

        return new SessionUser
        {
            Id = reader.GetInt32(0),
            Username = reader.GetString(1),
            Role = Enum.Parse<UserRole>(reader.GetString(3))
        };
    }
}
