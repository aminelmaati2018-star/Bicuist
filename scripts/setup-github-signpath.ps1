#Requires -Version 5.1
# Creates public GitHub repo, pushes master, prints SignPath apply link.
# Requires: gh auth login (once)

param(
    [string]$RepoName = 'Bicuist',
    [switch]$Public
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ProjectRoot = Split-Path -Parent $PSScriptRoot
Set-Location $ProjectRoot

if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
    Write-Host 'Install GitHub CLI: winget install GitHub.cli' -ForegroundColor Red
    exit 1
}

gh auth status 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Host 'Logging in to GitHub (browser)...' -ForegroundColor Yellow
    gh auth login --hostname github.com --git-protocol https --web
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
}

$remote = git remote get-url origin 2>$null
if (-not $remote) {
    Write-Host "Creating public repo: $RepoName" -ForegroundColor Cyan
    gh repo create $RepoName --public --source=. --remote=origin --description 'Bicuist - Windows Update recovery tool (CleanupTool.exe)'
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
} else {
    Write-Host "Remote already set: $remote" -ForegroundColor Cyan
}

Write-Host 'Pushing master...' -ForegroundColor Cyan
git push -u origin master
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

$url = gh repo view --json url -q .url
Write-Host ''
Write-Host "Public repo: $url" -ForegroundColor Green
Write-Host 'Apply for free signing: https://signpath.org/' -ForegroundColor Green
Write-Host 'After SignPath approval, set GitHub secrets/vars per docs/SIGNPATH_SETUP.md' -ForegroundColor Yellow
