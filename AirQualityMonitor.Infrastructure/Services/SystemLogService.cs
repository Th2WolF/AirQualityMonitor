using AirQualityMonitor.Application.Interfaces;
using AirQualityMonitor.Application.Models;

namespace AirQualityMonitor.Infrastructure.Services;

public sealed class SystemLogService : ISystemLogService
{
    private readonly object _sync = new();
    private readonly List<SystemLogEntry> _entries = new();
    private const int MaxEntries = 1000;

    public void Info(string source, string message) => Add("Info", source, message);
    public void Warning(string source, string message) => Add("Warning", source, message);
    public void Error(string source, string message) => Add("Error", source, message);

    public List<SystemLogEntry> GetRecent(int limit = 300)
    {
        lock (_sync)
        {
            return _entries
                .OrderByDescending(e => e.TimestampUtc)
                .Take(Math.Max(1, limit))
                .ToList();
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _entries.Clear();
        }
    }

    private void Add(string level, string source, string message)
    {
        lock (_sync)
        {
            _entries.Add(new SystemLogEntry
            {
                TimestampUtc = DateTime.UtcNow,
                Level = level,
                Source = source,
                Message = message
            });

            if (_entries.Count > MaxEntries)
            {
                _entries.RemoveRange(0, _entries.Count - MaxEntries);
            }
        }
    }
}
