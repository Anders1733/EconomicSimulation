# GOD architecture validator (Gravity-Oriented Development).
# Rules (Constraints as Enablers):
#   1. GRAVITY  - dependencies flow only toward the Nucleus; orbits never
#                 depend on each other horizontally.
#   2. MITOSIS  - no .cs file in Nucleus/Orbits may exceed the mass threshold
#                 (400 lines); split it into partials/modules instead.
#   3. FTAGS    - every feature manifold (tools/ftags.json) must be complete:
#                 all listed files exist and optional markers are present.
# Exempt: Program.cs (composition root) and EconomicSimulation.Tests (the
# observability harness may reference everything).
# ASCII-only on purpose: PowerShell 5.1 misreads UTF-8-without-BOM scripts.
# Exit code: 0 = compliant, 1 = violations found.

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$violations = @()

function Get-Zone([string]$path) {
    if ($path -like '*\Nucleus\*')                  { return 'NUCLEUS' }
    if ($path -like '*\Orbits\Persistence\*')       { return 'PERSISTENCE' }
    if ($path -like '*\Orbits\Visualization\*')     { return 'VISUALIZATION' }
    if ($path -like '*\Orbits\Semantic\*')          { return 'SEMANTIC' }
    return $null
}

function Get-ZoneOfNamespace([string]$ns) {
    if ($ns -like 'EconomicSimulation.Nucleus*')                { return 'NUCLEUS' }
    if ($ns -like 'EconomicSimulation.Orbits.Persistence*')     { return 'PERSISTENCE' }
    if ($ns -like 'EconomicSimulation.Orbits.Visualization*')   { return 'VISUALIZATION' }
    if ($ns -like 'EconomicSimulation.Orbits.Semantic*')        { return 'SEMANTIC' }
    return $null
}

# ---------- Rule 1: gravity ----------
$codeFiles = Get-ChildItem "$root\Nucleus", "$root\Orbits" -Recurse -Filter *.cs -File
foreach ($f in $codeFiles) {
    $zone = Get-Zone $f.FullName
    foreach ($line in Get-Content $f.FullName) {
        if ($line -match '^using\s+(EconomicSimulation\.[A-Za-z0-9_.]+)\s*;') {
            $targetZone = Get-ZoneOfNamespace $Matches[1]
            if ($null -eq $targetZone) { continue }        # external namespace
            if ($targetZone -eq $zone) { continue }        # same zone - fine
            if ($zone -eq 'NUCLEUS') {
                $violations += "GRAVITY: $($f.Name) - nucleus depends on orbit '$($Matches[1])' (only Nucleus.* allowed)"
            } elseif ($zone -eq 'PERSISTENCE' -and ($targetZone -eq 'VISUALIZATION' -or $targetZone -eq 'SEMANTIC')) {
                $violations += "GRAVITY: $($f.Name) - horizontal orbit dependency on '$($Matches[1])'"
            } elseif ($zone -eq 'VISUALIZATION' -and ($targetZone -eq 'PERSISTENCE' -or $targetZone -eq 'SEMANTIC')) {
                $violations += "GRAVITY: $($f.Name) - horizontal orbit dependency on '$($Matches[1])'"
            } elseif ($zone -eq 'SEMANTIC' -and ($targetZone -eq 'PERSISTENCE' -or $targetZone -eq 'VISUALIZATION')) {
                $violations += "GRAVITY: $($f.Name) - horizontal orbit dependency on '$($Matches[1])'"
            }
        }
    }
}

# ---------- Rule 2: mitosis ----------
$MitosisThreshold = 400
foreach ($f in $codeFiles) {
    $lc = (Get-Content $f.FullName).Count
    if ($lc -gt $MitosisThreshold) {
        $rel = $f.FullName.Replace($root, '')
        $violations += "MITOSIS: $rel has $lc lines (threshold $MitosisThreshold) - split the module into partials"
    }
}

# ---------- Rule 3: F-Tags ----------
$manifestPath = "$root\tools\ftags.json"
if (Test-Path $manifestPath) {
    $manifest = Get-Content $manifestPath -Raw | ConvertFrom-Json
    foreach ($feature in $manifest.features.PSObject.Properties) {
        $name = $feature.Name
        $def = $feature.Value
        foreach ($file in $def.files) {
            $full = Join-Path $root $file
            if (-not (Test-Path $full)) {
                $violations += "FTAG: feature '$name' manifold incomplete - missing file '$file'"
            }
        }
        if ($null -ne $def.markers) {
            foreach ($marker in $def.markers.PSObject.Properties) {
                $fileFull = Join-Path $root $marker.Name
                if (-not (Test-Path $fileFull)) {
                    $violations += "FTAG: feature '$name' - marker file missing '$($marker.Name)'"
                } elseif ((Get-Content $fileFull -Raw) -notmatch $marker.Value) {
                    $violations += "FTAG: feature '$name' - file '$($marker.Name)' lacks marker '$($marker.Value)'"
                }
            }
        }
    }
} else {
    $violations += "FTAG: manifest tools/ftags.json not found"
}

# ---------- Report ----------
if ($violations.Count -eq 0) {
    Write-Host 'GOD check PASSED: gravity rules, mitosis threshold, F-tag manifolds - all compliant.'
    exit 0
}
Write-Host "GOD check FAILED - $($violations.Count) violation(s):"
foreach ($v in $violations) { Write-Host "  - $v" }
exit 1