# Pushes this repository to GitHub and publishes release v0.1.0.
#
#   powershell -ExecutionPolicy Bypass -File .\push-to-github.ps1
#
# You will be asked for a GitHub Personal Access Token (fine-grained, with
# "Contents: Read and write" on this one repository). The token is kept in memory for this run
# only: it is not written to disk, not stored in the git config, and not echoed back.
#
# The push uses a one-shot credential helper so the token never lands in the remote URL or in
# .git/config.

[CmdletBinding()]
param(
    [string]$Owner      = 'wopermix',
    [string]$Repo       = 'Listary.FileAppPlugin.Arke',
    [string]$Tag        = 'v0.1.0',
    [string]$AssetsDir  = 'D:\coding'
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host "Repository: https://github.com/$Owner/$Repo" -ForegroundColor Cyan

# --- token -------------------------------------------------------------------
$secure = Read-Host -Prompt 'GitHub Personal Access Token (input is hidden)' -AsSecureString
$bstr   = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
try {
    $token = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
}
finally {
    [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
}

if (-not $token) { throw 'No token given.' }

$headers = @{
    Authorization          = "Bearer $token"
    Accept                 = 'application/vnd.github+json'
    'X-GitHub-Api-Version' = '2022-11-28'
}

# --- verify the token before doing anything ----------------------------------
Write-Host "`nChecking the token..." -ForegroundColor Cyan
try {
    $me = Invoke-RestMethod -Uri 'https://api.github.com/user' -Headers $headers -Method Get
    Write-Host "Authenticated as $($me.login)." -ForegroundColor Green
}
catch {
    throw "The token was rejected: $($_.Exception.Message)"
}

# --- push --------------------------------------------------------------------
Write-Host "`nPushing main..." -ForegroundColor Cyan
Push-Location $root
try {
    $remote = "https://github.com/$Owner/$Repo.git"
    git remote remove origin 2>$null
    git remote add origin $remote

    # Feed the token through stdin to git's credential helper so it is never part of the URL.
    $cred = "protocol=https`nhost=github.com`nusername=$Owner`npassword=$token`n`n"
    $cred | git -c credential.helper= credential approve
    $cred | git -c credential.helper= credential fill | Out-Null

    git -c credential.helper="!f() { echo protocol=https; echo host=github.com; echo username=$Owner; echo password=$token; }; f" push -u origin main

    if ($LASTEXITCODE -ne 0) { throw "git push failed with exit code $LASTEXITCODE" }
    Write-Host 'Pushed.' -ForegroundColor Green
}
finally {
    Pop-Location
}

# --- tag ---------------------------------------------------------------------
Write-Host "`nCreating tag $Tag..." -ForegroundColor Cyan
Push-Location $root
try {
    git tag -f $Tag
    git -c credential.helper="!f() { echo protocol=https; echo host=github.com; echo username=$Owner; echo password=$token; }; f" push -f origin $Tag
    if ($LASTEXITCODE -ne 0) { throw "Pushing the tag failed with exit code $LASTEXITCODE" }
}
finally {
    Pop-Location
}

# --- release -----------------------------------------------------------------
Write-Host "`nCreating release $Tag..." -ForegroundColor Cyan

$body = @{
    tag_name         = $Tag
    target_commitish = 'main'
    name             = 'Arke plugin for Listary 0.1.0'
    draft            = $false
    prerelease       = $false
    body             = @'
Makes the folders Arke has open available to Listary's Quick Switch, so a Save As / Open dialog
can jump straight to the folder you were just browsing.

### Install

Download `Arke-Listary-Setup-0.1.0.exe`, run it, click **安装**.

Then tick **Arke** under Listary **Options → Integration** and restart Listary completely
(tray icon → Exit, then start it again). That last step is required once; later updates keep
the setting.

### Requirements

- Windows 10 or 11
- Listary 6 or later
- Arke 0.9 or later

### Notes

- Verified with Notepad and with WPS Writer / Spreadsheet Save As dialogs.
- `Arke-Listary-Plugin-0.1.0.zip` holds the plugin folder itself, for a manual install.
- The plugin talks to Arke only through Arke's documented JSON interface; Arke needs no patches.
'@
} | ConvertTo-Json

$release = Invoke-RestMethod -Uri "https://api.github.com/repos/$Owner/$Repo/releases" `
    -Headers $headers -Method Post -Body $body -ContentType 'application/json'

Write-Host "Release created: $($release.html_url)" -ForegroundColor Green

# --- assets ------------------------------------------------------------------
$toUpload = @(
    (Join-Path $AssetsDir 'Arketolistary\Arke-Listary-Setup-0.1.0.exe'),
    (Join-Path $AssetsDir 'Arke-Listary-Plugin-0.1.0.zip')
)

foreach ($file in $toUpload) {
    if (-not (Test-Path $file)) {
        Write-Warning "Asset not found, skipped: $file"
        continue
    }

    $name = Split-Path $file -Leaf
    Write-Host "Uploading $name..." -ForegroundColor Cyan

    $uploadUrl = ($release.upload_url -replace '\{.*\}', '') + "?name=$name"
    $bytes = [System.IO.File]::ReadAllBytes($file)

    $result = Invoke-RestMethod -Uri $uploadUrl -Headers $headers -Method Post `
        -Body $bytes -ContentType 'application/octet-stream'

    Write-Host "  uploaded: $($result.browser_download_url)" -ForegroundColor Green
}

Write-Host @"

Done.
  Repository : https://github.com/$Owner/$Repo
  Release    : $($release.html_url)

Next: submit to listary/Listary.FileAppPlugin.Repository (see docs/PUBLISHING.md).
Your pinned commit id is:
"@ -ForegroundColor Cyan

Push-Location $root
try { git rev-parse HEAD } finally { Pop-Location }
