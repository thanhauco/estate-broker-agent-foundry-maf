param(
  [Parameter(Mandatory=$true)][string]$BaseUrl
)

$ErrorActionPreference = 'Stop'

Write-Host "Smoke testing: $BaseUrl"

$health = Invoke-RestMethod -Method Get -Uri "$BaseUrl/health"
if ($health.status -ne 'ok') {
  throw "Health check failed. Response: $($health | ConvertTo-Json -Depth 10)"
}
Write-Host "Health OK"

$body = @{ query = 'Find a 2-bed condo under 800k in Seattle' } | ConvertTo-Json
$response = Invoke-RestMethod -Method Post -Uri "$BaseUrl/broker" -ContentType 'application/json' -Body $body

if (-not $response.listings -or $response.listings.Count -lt 1) {
  throw "Expected at least 1 listing. Response: $($response | ConvertTo-Json -Depth 10)"
}

Write-Host "Broker response OK"
Write-Host ("Listings returned: {0}" -f $response.listings.Count)
