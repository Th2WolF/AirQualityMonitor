param(
    [string]$DeviceId = "room-01",
    [string]$ApiKey = "PASTE_DEVICE_API_KEY_HERE",
    [int]$Co2 = 850,
    [double]$Temp = 23.5,
    [double]$Humidity = 42.0,
    [datetime]$TimestampUtc = (Get-Date).ToUniversalTime(),
    [int]$WifiRssi = -55,
    [int]$UptimeSeconds = 1234,
    [string]$SensorStatus = "OK"
)

$payload = @{
    device_id = $DeviceId
    api_key = $ApiKey
    ts_utc = $TimestampUtc.ToUniversalTime().ToString("o")
    co2_ppm = $Co2
    temp_c = $Temp
    humidity_rh = $Humidity
    wifi_rssi = $WifiRssi
    uptime_seconds = $UptimeSeconds
    sensor_status = $SensorStatus
} | ConvertTo-Json

Invoke-RestMethod -Uri "http://localhost:5055/api/device/measurement" -Method POST -ContentType "application/json" -Body $payload
