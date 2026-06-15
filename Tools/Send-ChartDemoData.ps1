param(
    [Parameter(Mandatory=$true)][string]$DeviceId,
    [Parameter(Mandatory=$true)][string]$ApiKey,
    [int]$Hours = 8,
    [int]$Samples = 96,
    [int]$BaseCo2 = 760,
    [int]$PeakCo2 = 1650
)

if ($Samples -lt 2) { throw "Samples must be at least 2." }

$start = (Get-Date).ToUniversalTime().AddHours(-1 * $Hours)
$stepSeconds = [Math]::Max(1, [int](($Hours * 3600) / ($Samples - 1)))

for ($i = 0; $i -lt $Samples; $i++) {
    $t = $start.AddSeconds($i * $stepSeconds)
    $phase = $i / [Math]::Max(1, ($Samples - 1))

    # Three-part demo curve: normal -> stale/high CO2 -> ventilation/recovery.
    if ($phase -lt 0.35) {
        $co2 = $BaseCo2 + (Get-Random -Minimum -50 -Maximum 120)
    }
    elseif ($phase -lt 0.72) {
        $ramp = ($phase - 0.35) / 0.37
        $co2 = [int]($BaseCo2 + (($PeakCo2 - $BaseCo2) * $ramp) + (Get-Random -Minimum -60 -Maximum 90))
    }
    else {
        $rampDown = ($phase - 0.72) / 0.28
        $co2 = [int]($PeakCo2 - (($PeakCo2 - 720) * $rampDown) + (Get-Random -Minimum -50 -Maximum 70))
    }

    $temp = [Math]::Round(22.0 + (2.2 * [Math]::Sin($phase * [Math]::PI)) + (Get-Random -Minimum -15 -Maximum 15) / 10, 1)
    $humidity = [Math]::Round(40.0 + (4.0 * [Math]::Sin(($phase + 0.15) * [Math]::PI)) + (Get-Random -Minimum -12 -Maximum 12) / 10, 1)
    $rssi = Get-Random -Minimum -68 -Maximum -45
    $uptime = 1000 + ($i * $stepSeconds)

    Write-Host "[$($i + 1)/$Samples] $($t.ToString('u')) CO2=$co2 Temp=$temp Humidity=$humidity"
    & "$PSScriptRoot\Send-MockMeasurement.ps1" -DeviceId $DeviceId -ApiKey $ApiKey -Co2 $co2 -Temp $temp -Humidity $humidity -TimestampUtc $t -WifiRssi $rssi -UptimeSeconds $uptime
}
