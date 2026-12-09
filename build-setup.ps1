# Builds the single-file installer (Arke-Listary-Setup.exe).
#
# The plugin files are embedded in the executable as resources, so the result is one file the
# user can double-click. Needs only the .NET Framework 4.8 compiler that ships with Windows.
#
#   powershell -ExecutionPolicy Bypass -File .\build-setup.ps1

[CmdletBinding()]
param(
    [string]$Version = '0.1.0'
)

$ErrorActionPreference = 'Stop'

$projDir  = $PSScriptRoot
$srcFile  = Join-Path $projDir 'installer\Setup.cs'
$payload  = Join-Path $projDir 'plugin'
$outDir   = Join-Path $projDir 'dist'

$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $frameworkDir 'csc.exe'
if (-not (Test-Path $compiler)) {
    throw "Compiler not found at $compiler. .NET Framework 4.8 is required."
}

if (-not (Test-Path $srcFile)) { throw "Source not found: $srcFile" }
if (-not (Test-Path $payload)) { throw "Payload folder not found: $payload" }

# Every file in plugin\ becomes an embedded resource named ArkeListarySetup.payload.<name>.
$payloadFiles = Get-ChildItem $payload -File
if (-not $payloadFiles) { throw "No files in $payload" }

if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
New-Item -ItemType Directory -Path $outDir | Out-Null

$output = Join-Path $outDir "Arke-Listary-Setup-$Version.exe"

$arguments = @(
    '/nologo'
    '/target:winexe'          # a double-click must not flash a console window
    '/platform:anycpu'
    '/optimize+'
    "/out:$output"
    '/reference:System.dll'
    '/reference:System.Drawing.dll'
    '/reference:System.Windows.Forms.dll'
    '/warn:4'
)

foreach ($f in $payloadFiles) {
    $arguments += "/resource:$($f.FullName),ArkeListarySetup.payload.$($f.Name)"
}

$arguments += $srcFile

Write-Host "Embedding $($payloadFiles.Count) files:" -ForegroundColor Cyan
$payloadFiles | ForEach-Object { Write-Host "  $($_.Name)" }

Write-Host "`nCompiling..." -ForegroundColor Cyan
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }
if (-not (Test-Path $output)) { throw "Compiler reported success but $output is missing." }

$size = (Get-Item $output).Length
Write-Host "`nBuilt $output ($size bytes)" -ForegroundColor Green

# ---- verify the resources really are inside --------------------------------
$bytes = [System.IO.File]::ReadAllBytes($output)
$text  = [System.Text.Encoding]::ASCII.GetString($bytes)
$missing = @()
foreach ($f in $payloadFiles) {
    if ($text.IndexOf("ArkeListarySetup.payload.$($f.Name)", [StringComparison]::Ordinal) -lt 0) {
        $missing += $f.Name
    }
}
if ($missing.Count -gt 0) {
    Write-Warning "These resource names were not found in the exe: $($missing -join ', ')"
} else {
    Write-Host "All $($payloadFiles.Count) resources embedded." -ForegroundColor Green
}

Write-Host "`nShare this single file: $output" -ForegroundColor Yellow
