Write-Host "Local IPv4 addresses that the ESP32 may use:" -ForegroundColor Cyan
Get-NetIPAddress -AddressFamily IPv4 |
    Where-Object {
        $_.IPAddress -notlike '127.*' -and
        $_.IPAddress -notlike '169.254.*' -and
        $_.PrefixOrigin -ne 'WellKnown'
    } |
    Select-Object InterfaceAlias, IPAddress |
    Format-Table -AutoSize

Write-Host "Use this format in the ESP32 firmware:" -ForegroundColor Yellow
Write-Host "http://<IPv4>:5055/api/device/measurement"
