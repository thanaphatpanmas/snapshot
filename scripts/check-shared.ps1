# Fails when a file that docs/shared-code.md lists as identical differs from the sibling repository.
param([string]$Sibling)

$root = Split-Path $PSScriptRoot -Parent
if (-not $Sibling) {
    $name = if ((Split-Path $root -Leaf) -eq 'snapshot') { 'display-control' } else { 'snapshot' }
    $Sibling = Join-Path (Split-Path $root -Parent) $name
}
if (-not (Test-Path $Sibling)) { Write-Error "Sibling repository not found: $Sibling"; exit 2 }

$lines = Get-Content (Join-Path $root 'docs\shared-code.md') -Encoding UTF8
$start = [array]::IndexOf($lines, '## Files that must be identical')
$files = @()
for ($i = $start + 1; $i -lt $lines.Count -and -not $lines[$i].StartsWith('## '); $i++) {
    if ($lines[$i] -match '^\| `([^`]+)` \|') { $files += $Matches[1] }
}
if ($files.Count -eq 0) { Write-Error 'No shared files listed in docs/shared-code.md'; exit 2 }

# Git may check a file out with CRLF in one repository and LF in the other, so line endings are ignored.
function Read-Normalized([string]$path) { [IO.File]::ReadAllText($path).Replace("`r`n", "`n") }

$different = 0
foreach ($file in $files) {
    $here = Join-Path $root $file
    $there = Join-Path $Sibling $file
    if (-not (Test-Path $here) -or -not (Test-Path $there)) { Write-Host "missing    $file"; $different++; continue }
    if ((Read-Normalized $here) -cne (Read-Normalized $there)) { Write-Host "different  $file"; $different++ }
}
if ($different -gt 0) { Write-Host "$different of $($files.Count) shared files differ from $Sibling"; exit 1 }
Write-Host "All $($files.Count) shared files match $Sibling"
