# Smoke test of business mechanics: app start -> /api/state -> ticks -> /api/history.
# Cross-platform (Windows PowerShell 5.1+ / pwsh 7+, Windows/Linux runners):
# paths from $PSScriptRoot, app launched via "dotnet <dll>", cleanup by PID,
# non-zero exit code on failure (for CI). Log: biz-smoke.txt next to the script.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'biz-smoke.txt'
Remove-Item -LiteralPath $out -ErrorAction SilentlyContinue

# Best-effort cleanup of stray app instances (no-op when none).
Get-Process EconomicSimulation -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Seconds 1

$dll = Join-Path $root 'bin/Debug/net8.0/EconomicSimulation.dll'
if (-not (Test-Path $dll)) {
    Add-Content -LiteralPath $out -Value 'EXE NOT FOUND - run dotnet build first'
    exit 1
}

$env:ASPNETCORE_URLS = 'http://localhost:5099'
$proc = Start-Process -FilePath 'dotnet' -ArgumentList "`"$dll`"" -WorkingDirectory $root -PassThru -WindowStyle Hidden

$ready = $false
for ($i = 0; $i -lt 45; $i++) {
    Start-Sleep -Seconds 2
    try {
        $null = Invoke-RestMethod -Uri 'http://localhost:5099/api/state' -TimeoutSec 5
        $ready = $true
        break
    } catch { }
}

$failed = $false
try {
    if (-not $ready) { throw 'APP_NOT_READY' }

    $s = Invoke-RestMethod -Uri 'http://localhost:5099/api/state' -TimeoutSec 30
    Add-Content -LiteralPath $out -Value ("STATE OK. tick=" + $s.tick + " businesses=" + $s.businesses.Count)
    if ($s.businesses.Count -lt 1) { throw 'no businesses in /api/state' }
    $b0 = $s.businesses[0]
    Add-Content -LiteralPath $out -Value ("biz0: id=" + $b0.id + " ageTicks=" + $b0.ageTicks + " cash=" + $b0.cash)

    $null = Invoke-RestMethod -Uri 'http://localhost:5099/api/tick' -Method Post -Body '{"count":5}' -ContentType 'application/json' -TimeoutSec 60
    Start-Sleep -Seconds 1
    $s2 = Invoke-RestMethod -Uri 'http://localhost:5099/api/state' -TimeoutSec 30
    Add-Content -LiteralPath $out -Value ("AFTER TICKS: tick=" + $s2.tick + " biz0.ageTicks=" + $s2.businesses[0].ageTicks)
    if ($s2.tick -le $s.tick) { throw 'tick did not advance after POST /api/tick' }

    $h = Invoke-RestMethod -Uri 'http://localhost:5099/api/history' -TimeoutSec 30
    Add-Content -LiteralPath $out -Value ("HISTORY: count=" + $h.count)
    if ($h.count -lt 1) { throw 'history is empty' }
    $last = $h.points[$h.count - 1]
    $cashJson = $last.businessCash | ConvertTo-Json -Compress
    if ($cashJson.Length -gt 400) { $cashJson = $cashJson.Substring(0, 400) }
    Add-Content -LiteralPath $out -Value ("LAST POINT: tick=" + $last.tick + " businessCash=" + $cashJson)
}
catch {
    $failed = $true
    Add-Content -LiteralPath $out -Value ("FAILED: " + $_.Exception.Message)
}
finally {
    Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 1
}

if ($failed) { exit 1 }
Add-Content -LiteralPath $out -Value 'DONE'