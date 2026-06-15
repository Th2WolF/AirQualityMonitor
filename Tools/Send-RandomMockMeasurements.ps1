param(
    [string]$DeviceId = "living",
    [Parameter(Mandatory=$true)][string]$ApiKey,
    [int]$Count = 20,
    [int]$DelaySeconds = 2,
    [int]$BaseCo2 = 800
)

for ($i = 1; $i -le $Count; $i++) {
    $co2 = $BaseCo2 + (Get-Random -Minimum -120 -Maximum 650)
    $temp = [Math]::Round(22.0 + (Get-Random -Minimum 0 -Maximum 50) / 10, 1)
    $humidity = [Math]::Round(38.0 + (Get-Random -Minimum 0 -Maximum 140) / 10, 1)

    Write-Host "[$i/$Count] Sending CO2=$co2 Temp=$temp Humidity=$humidity"
    & "$PSScriptRoot\Send-MockMeasurement.ps1" -DeviceId $DeviceId -ApiKey $ApiKey -Co2 $co2 -Temp $temp -Humidity $humidity
    Start-Sleep -Seconds $DelaySeconds
}
