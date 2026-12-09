# Prepares this folder for publishing to GitHub.
#
# It asks for the two things only you know (your GitHub account and your name), fills in the
# placeholders in README.md and LICENSE, and initialises the git repository.
#
#   powershell -ExecutionPolicy Bypass -File .\publish.ps1
#
# The script does NOT push anything. It prints the exact commands, so you can review the commit
# before it leaves your machine.

[CmdletBinding()]
param(
    [string]$GitHubUser,
    [string]$AuthorName,
    [string]$RepoName = 'Listary.FileAppPlugin.Arke',
    [switch]$SkipGitInit
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

if (-not $GitHubUser) {
    $GitHubUser = Read-Host 'Your GitHub username'
}
if (-not $AuthorName) {
    $AuthorName = Read-Host "Your name for the LICENSE and commits (e.g. $GitHubUser)"
}

if (-not $GitHubUser -or -not $AuthorName) { throw 'Both values are required.' }

# --- fill in the placeholders ------------------------------------------------
$readme = Join-Path $root 'README.md'
$text = Get-Content $readme -Raw
$text = $text.Replace('github.com/USER/Listary.FileAppPlugin.Arke',
                      "github.com/$GitHubUser/$RepoName")
Set-Content -Path $readme -Value $text -Encoding UTF8 -NoNewline

$license = Join-Path $root 'LICENSE'
$text = Get-Content $license -Raw
$text = $text.Replace('<YOUR NAME>', $AuthorName)
Set-Content -Path $license -Value $text -Encoding UTF8 -NoNewline

Write-Host "README.md and LICENSE updated for $GitHubUser ($AuthorName)." -ForegroundColor Green

# --- check nothing personal leaked ------------------------------------------
$patterns = @($env:USERNAME, $env:USERPROFILE)
$files = Get-ChildItem $root -Recurse -File -Include *.cs, *.ps1, *.md, *.json, *.csproj, *.yml |
         Where-Object { $_.FullName -notmatch '\\dist\\' }

$found = @()
foreach ($f in $files) {
    $content = Get-Content $f.FullName -Raw
    foreach ($p in $patterns) {
        if ($p -and $content -and $content.Contains($p)) {
            $found += "$($f.FullName)  <-  $p"
        }
    }
}

if ($found.Count -gt 0) {
    Write-Warning 'These files mention your Windows user name or profile path:'
    $found | ForEach-Object { Write-Host "  $_" -ForegroundColor Yellow }
    Write-Host 'Review them before publishing.' -ForegroundColor Yellow
} else {
    Write-Host 'No personal paths found in the sources.' -ForegroundColor Green
}

# --- git ---------------------------------------------------------------------
if (-not $SkipGitInit) {
    Push-Location $root
    try {
        if (-not (Test-Path (Join-Path $root '.git'))) {
            git init -b main | Out-Null
            Write-Host 'git repository initialised on branch main.' -ForegroundColor Green
        }

        git config user.name  $AuthorName
        git config user.email "$GitHubUser@users.noreply.github.com"

        git add -A
        git commit -m "Listary FileAppPlugin for Arke

Makes the folders Arke has open available to Listary's Quick Switch, through
Listary's FileAppPlugin SDK and Arke's documented JSON integration API." | Out-Null

        Write-Host 'Initial commit created.' -ForegroundColor Green
    }
    finally {
        Pop-Location
    }
}

# --- what to do next ---------------------------------------------------------
$url = "https://github.com/$GitHubUser/$RepoName"

Write-Host @"

Next steps
----------
1. Create an EMPTY repository on GitHub (no README, no .gitignore, no LICENSE):
     $url

2. Push this folder:
     cd $root
     git remote add origin https://github.com/$GitHubUser/$RepoName.git
     git push -u origin main

3. Create a release (Releases -> Draft a new release), tag v0.1.0, and attach
   Arke-Listary-Setup-0.1.0.exe from D:\coding\Arketolistary\.

4. Get the full commit SHA (the 40-character string on the commit page), then open a
   pull request against listary/Listary.FileAppPlugin.Repository adding to
   FileAppPlugins.json:
     { "repository": "https://github.com/$GitHubUser/$RepoName.git",
       "commitId": "<SHA>" }

See docs/PUBLISHING.md for the PR text, the Arke issue text, and the maintenance checklist.
"@ -ForegroundColor Cyan
