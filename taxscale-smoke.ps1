# Smoke test of government income-tax levers: app starts in an isolated temp dir
# (creates a fresh world.db there, real save untouched), then /api/state and
# POST /api/government are verified. Cross-platform (Windows PowerShell 5.1+ /
# pwsh 7+, Windows/Linux runners), non-zero exit code on failure (for CI).
# Log: smoke-out.txt next to the script.
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$out = Join-Path $root 'smoke-out.txt'
$lines = @()

$dll = Join-Path $root 'bin/Debug/net8.0/EconomicSimulation.dll'
if (-not (Test-Path $dll)) {
    $lines += 'EXE NOT FOUND - run dotnet build first'
    $lines | Out-File -LiteralPath $out -Encoding ascii
    exit 1
}

# Isolated working dir: the app creates its own world.db here.
$work = Join-Path ([System.IO.Path]::GetTempPath()) 'es-taxscale-smoke'
if (Test-Path $work) { Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Path $work -Force | Out-Null

$proc = $null
$failed = $false
try {
    $proc = Start-Process -FilePath 'dotnet' -ArgumentList "`"$dll`"", '--urls', 'http://localhost:5091' -WorkingDirectory $work -PassThru -WindowStyle Hidden

    $ready = $false
    for ($i = 0; $i -lt 60; $i++) {
        try { Invoke-RestMethod 'http://localhost:5091/api/state' -TimeoutSec 3 | Out-Null; $ready = $true; break }
        catch { Start-Sleep -Seconds 1 }
    }
    if (-not $ready) { throw 'APP: NOT started' }

    $s1 = Invoke-RestMethod 'http://localhost:5091/api/state' -TimeoutSec 10
    $lines += "STATE1: freeMin=$($s1.government.incomeTaxFreeMinimum) br10=$($s1.government.incomeTaxBracket10UpTo) br15=$($s1.government.incomeTaxBracket15UpTo)"
    $s2 = Invoke-RestMethod -Uri 'http://localhost:5091/api/government' -Method Post -ContentType 'application/json' -Body '{"incomeTaxFreeMinimum":0,"incomeTaxBracket10UpTo":300}' -TimeoutSec 10
    $lines += "GOV-SET: freeMin=$($s2.government.incomeTaxFreeMinimum) br10=$($s2.government.incomeTaxBracket10UpTo) br15=$($s2.government.incomeTaxBracket15UpTo)"
    if ($s2.government.incomeTaxFreeMinimum -ne 0 -or $s2.government.incomeTaxBracket10UpTo -ne 300) {
        throw 'government levers did not apply'
    }
}
catch {
    $failed = $true
    $lines += "FAILED: $($_.Exception.Message)"
}
finally {
    if ($null -ne $proc) { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 2
    Remove-Item -Recurse -Force $work -ErrorAction SilentlyContinue
    $lines += 'CLEANUP: done'
    $lines | Out-File -LiteralPath $out -Encoding ascii
}

if ($failed) { exit 1 }