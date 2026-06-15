using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;
using AirQualityMonitor.Infrastructure.Data;

namespace AirQualityMonitor.Infrastructure.Services;

public sealed class RegionService : IRegionService
{
    private readonly SqliteConnectionFactory _factory;

    public RegionService(SqliteConnectionFactory factory)
    {
        _factory = factory;
    }

    public List<RegionRecord> GetAll()
    {
        var result = new List<RegionRecord>();
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT id, name, description, created_utc FROM regions ORDER BY name;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new RegionRecord
            {
                Id = reader.GetInt32(0),
                Name = reader.GetString(1),
                Description = reader.GetString(2),
                CreatedUtc = DateTime.Parse(reader.GetString(3)).ToUniversalTime()
            });
        }
        return result;
    }

    public RegionRecord Create(string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Region name is required.");

        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = @"
INSERT INTO regions(name, description, created_utc)
VALUES ($name, $description, $created_utc);
SELECT last_insert_rowid();";
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$description", description.Trim());
        command.Parameters.AddWithValue("$created_utc", DateTime.UtcNow.ToString("O"));
        var id = Convert.ToInt32(command.ExecuteScalar());
        return GetAll().First(x => x.Id == id);
    }

    public void Update(int id, string name, string description)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Region name is required.");

        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "UPDATE regions SET name = $name, description = $description WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$description", description.Trim());
        command.ExecuteNonQuery();
    }

    public void Delete(int id)
    {
        using var connection = _factory.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM regions WHERE id = $id;";
        command.Parameters.AddWithValue("$id", id);
        command.ExecuteNonQuery();
    }
}
