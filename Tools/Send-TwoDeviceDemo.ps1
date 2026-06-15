param(
    [string]$DeviceId1 = "living",
    [Parameter(Mandatory=$true)][string]$ApiKey1,
    [string]$DeviceId2 = "office",
    [Parameter(Mandatory=$true)][string]$ApiKey2,
    [int]$DelaySeconds = 2
)

Write-Host "Two-device demo starting..."
Write-Host "Device 1 stays mostly normal. Device 2 rises to warning/critical and then recovers."

$steps = @(
    @{ d1 = 760;  d2 = 820;  label = "baseline" },
    @{ d1 = 780;  d2 = 1050; label = "office warning" },
    @{ d1 = 790;  d2 = 1350; label = "office high warning" },
    @{ d1 = 805;  d2 = 1800; label = "office critical" },
    @{ d1 = 775;  d2 = 1500; label = "office improving" },
    @{ d1 = 745;  d2 = 740;  label = "office recovered" }
)

$i = 0
foreach ($step in $steps) {
    $i++
    Write-Host "[$i/$($steps.Count)] $($step.label)"

    & "$PSScriptRoot\Send-MockMeasurement.ps1" -DeviceId $DeviceId1 -ApiKey $ApiKey1 -Co2 $step.d1 -Temp 23.2 -Humidity 42.0
    & "$PSScriptRoot\Send-MockMeasurement.ps1" -DeviceId $DeviceId2 -ApiKey $ApiKey2 -Co2 $step.d2 -Temp 24.5 -Humidity 45.0

    Start-Sleep -Seconds $DelaySeconds
}

Write-Host "Demo complete. Check Dashboard, Measurements, and Events."
