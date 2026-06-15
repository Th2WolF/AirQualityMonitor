namespace AirQualityMonitor.Application.Interfaces;

public interface ISettingsService
{
    string Get(string key, string fallbackValue);
    int GetInt(string key, int fallbackValue);
    void Set(string key, string value);
}
