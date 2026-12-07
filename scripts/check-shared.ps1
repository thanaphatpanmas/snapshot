param(
    [string]$Sibling,
    [string]$Snapshot,
    [string]$DisplayControl,
    [string]$ScriptTray
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$parent = Split-Path $root -Parent
$name = Split-Path $root -Leaf

if ($Sibling) {
    if ($name -eq 'snapshot') { $DisplayControl = $Sibling }
    else { $Snapshot = $Sibling }
}

if (-not $Snapshot) { $Snapshot = Join-Path $parent 'snapshot' }
if (-not $DisplayControl) { $DisplayControl = Join-Path $parent 'display-control' }
if (-not $ScriptTray) { $ScriptTray = Join-Path $parent 'script-tray' }

foreach ($repo in @($Snapshot, $DisplayControl, $ScriptTray)) {
    if (-not (Test-Path -LiteralPath $repo -PathType Container)) {
        throw "Repository not found: $repo"
    }
}

$lines = Get-Content -LiteralPath (Join-Path $root 'docs/shared-code.md') -Encoding UTF8
$groups = @{
    '## Files shared by all three apps' = @($DisplayControl, $ScriptTray)
    '## Files shared by Snapshot and Display Control' = @($DisplayControl)
}

function Read-Normalized([string]$path) {
    [IO.File]::ReadAllText($path).Replace("`r`n", "`n")
}

$different = 0
$compared = 0
foreach ($heading in $groups.Keys) {
    $start = [array]::IndexOf($lines, $heading)
    if ($start -lt 0) { throw "Shared files section is missing: $heading" }

    $files = @(
        for ($i = $start + 1; $i -lt $lines.Count -and -not $lines[$i].StartsWith('## '); $i++) {
            if ($lines[$i] -match '^\| `([^`]+)` \|') { $Matches[1] }
        }
    )
    if ($files.Count -eq 0) { throw "No shared files listed under: $heading" }

    foreach ($file in $files) {
        $source = Join-Path $Snapshot $file
        foreach ($targetRepo in $groups[$heading]) {
            $target = Join-Path $targetRepo $file
            $compared++
            if (-not (Test-Path -LiteralPath $source -PathType Leaf) -or -not (Test-Path -LiteralPath $target -PathType Leaf)) {
                Write-Host "missing    $source or $target"
                $different++
            }
            elseif ((Read-Normalized $source) -cne (Read-Normalized $target)) {
                Write-Host "different  $target"
                $different++
            }
        }
    }
}
if ($different -gt 0) {
    Write-Host "$different of $compared shared-file comparisons differ"
    exit 1
}
Write-Host "All $compared shared-file comparisons match"
