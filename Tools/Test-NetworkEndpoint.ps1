param(
    [Parameter(Mandatory=$true)][string]$PcIp,
    [int]$Port = 5055
)

$healthUrl = "http://$PcIp`:$Port/api/health"
Write-Host "Testing $healthUrl" -ForegroundColor Cyan
Invoke-RestMethod -Uri $healthUrl -Method Get
