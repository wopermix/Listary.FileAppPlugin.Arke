# Builds the plugin with the .NET Framework compiler that ships with Windows.
#
# This is the fallback for machines without the .NET SDK or Visual Studio. With either of those
# installed, `dotnet build` in Source\ is the normal path and this script is not needed.
#
#   powershell -ExecutionPolicy Bypass -File .\build.ps1
#
# The output goes to dist\Arke, ready to copy into Listary's FileAppPlugins folder.

[CmdletBinding()]
param(
    [string]$ListaryDir,
    [switch]$Install
)

$ErrorActionPreference = 'Stop'

$root = $PSScriptRoot
$srcDir = Join-Path $root 'Source\Listary.FileAppPlugin.Arke'
$outDir = Join-Path $root 'dist\Arke'

# --- references --------------------------------------------------------------
# Prefer the interface assembly from an installed Listary (identical to the NuGet package's
# lib\net48\Listary.FileAppPlugin.dll, 5632 bytes). Fall back to a local copy from the NuGet cache.
if (-not $ListaryDir) {
    $candidates = @(
        'C:\Program Files\Listary',
        'C:\Program Files (x86)\Listary',
        (Join-Path $env:LOCALAPPDATA 'Programs\Listary')
    )
    foreach ($c in $candidates) {
        if (Test-Path (Join-Path $c 'Listary.exe')) { $ListaryDir = $c; break }
    }
}

$sdk = $null
$logging = $null

if ($ListaryDir) {
    $pluginSdk = Join-Path $ListaryDir 'FileAppPlugins\Files\Listary.FileAppPlugin.dll'
    if (Test-Path $pluginSdk) { $sdk = $pluginSdk }
    if (-not $sdk) {
        $rootSdk = Join-Path $ListaryDir 'Listary.FileAppPlugin.dll'
        if (Test-Path $rootSdk) { $sdk = $rootSdk }
    }
    $loggingCandidate = Join-Path $ListaryDir 'Microsoft.Extensions.Logging.Abstractions.dll'
    if (Test-Path $loggingCandidate) { $logging = $loggingCandidate }
}

if (-not $sdk -or -not $logging) {
    throw "Listary's assemblies were not found. Pass -ListaryDir `"<path to Listary>`", or use 'dotnet build' in Source\ which restores them from NuGet."
}

$frameworkDir = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $frameworkDir 'csc.exe'
if (-not (Test-Path $compiler)) { throw "Compiler not found at $compiler." }

$webExtensions = Join-Path $frameworkDir 'System.Web.Extensions.dll'

# --- compile -----------------------------------------------------------------
if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
New-Item -ItemType Directory -Path $outDir | Out-Null

$sources = Get-ChildItem $srcDir -Filter '*.cs' | Select-Object -ExpandProperty FullName
if (-not $sources) { throw "No .cs files in $srcDir" }

$output = Join-Path $outDir 'Listary.FileAppPlugin.Arke.dll'

# /platform:anycpu keeps the assembly ILONLY. Do not use x86: that marks it 32BITREQUIRED and
# Listary then skips the plugin without any message.
$arguments = @(
    '/nologo'
    '/target:library'
    '/platform:anycpu'
    '/optimize+'
    "/out:$output"
    "/reference:$sdk"
    "/reference:$logging"
    "/reference:$webExtensions"
    '/warn:4'
) + $sources

Write-Host "Compiling..." -ForegroundColor Cyan
& $compiler @arguments
if ($LASTEXITCODE -ne 0) { throw "Compilation failed with exit code $LASTEXITCODE" }

# --- stage -------------------------------------------------------------------
Copy-Item (Join-Path $srcDir 'ListaryPluginManifest.json') $outDir
Copy-Item (Join-Path $srcDir 'Icon.png') $outDir
Copy-Item $sdk $outDir
Copy-Item $logging $outDir

# Listary's plugins ship an empty app.config beside the dll.
@"
<?xml version="1.0" encoding="utf-8" ?>
<configuration>
</configuration>
"@ | Set-Content -Path (Join-Path $outDir 'Listary.FileAppPlugin.Arke.dll.config') -Encoding UTF8

# The manifest must carry a UTF-8 BOM, like every official plugin's.
$manifestPath = Join-Path $outDir 'ListaryPluginManifest.json'
$text = (Get-Content $manifestPath -Raw).TrimStart([char]0xFEFF)
[System.IO.File]::WriteAllText($manifestPath, $text, (New-Object System.Text.UTF8Encoding($true)))

Write-Host "Built $outDir" -ForegroundColor Green

# --- install -----------------------------------------------------------------
if ($Install) {
    if (-not $ListaryDir) { throw "Listary not found; pass -ListaryDir." }
    $target = Join-Path $ListaryDir 'FileAppPlugins\Arke'

    Get-Process -Name 'Listary', 'ListaryHookHost32', 'ListaryHookHost64' -ErrorAction SilentlyContinue |
        Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 2

    if (Test-Path $target) { Remove-Item $target -Recurse -Force }
    Copy-Item $outDir $target -Recurse
    Write-Host "Installed to $target" -ForegroundColor Green

    Start-Process (Join-Path $ListaryDir 'Listary.exe')
    Write-Host "Listary restarted. Tick Arke under Options > Integration." -ForegroundColor Yellow
}
