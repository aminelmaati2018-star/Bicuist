#Requires -Version 5.1
# Lightweight secrets scan for CI — flags likely credentials committed to source.
# Exit 0 = clean, 1 = potential secrets found.

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$ProjectRoot = Split-Path -Parent $PSScriptRoot
$failures = @()

$patterns = @(
    @{ Label = 'Private key block'; Pattern = 'BEGIN (RSA |EC |OPENSSH )?PRIVATE KEY' },
    @{ Label = 'AWS access key'; Pattern = 'AKIA[0-9A-Z]{16}' },
    @{ Label = 'GitHub PAT'; Pattern = 'ghp_[A-Za-z0-9]{20,}' },
    @{ Label = 'Slack token'; Pattern = 'xox[baprs]-[0-9A-Za-z-]{10,}' },
    @{ Label = 'Generic API key assignment'; Pattern = '(?i)(api[_-]?key|secret|password)\s*=\s*["''][^{][^"'']{8,}["'']' }
)

$scanRoots = @(
    (Join-Path $ProjectRoot 'src'),
    (Join-Path $ProjectRoot 'scripts'),
    (Join-Path $ProjectRoot '.github')
)

$excludeGlobs = @('*\bin\*', '*\obj\*', '*\release\*', '*.deps.json')

foreach ($root in $scanRoots) {
    if (-not (Test-Path $root)) { continue }
    $files = Get-ChildItem -Path $root -Recurse -File -Include *.cs,*.json,*.ps1,*.yml,*.md -ErrorAction SilentlyContinue |
        Where-Object {
            $p = $_.FullName
            -not ($excludeGlobs | Where-Object { $p -like $_ })
        }

    foreach ($file in $files) {
        $content = Get-Content $file.FullName -Raw -ErrorAction SilentlyContinue
        if (-not $content) { continue }
        foreach ($rule in $patterns) {
            if ($content -match $rule.Pattern) {
                $failures += "$($file.FullName): $($rule.Label)"
            }
        }
    }
}

# Allow documented placeholders
$failures = @($failures | Where-Object {
    $_ -notmatch 'REPLACE_WITH_PRODUCTION_PUBLIC_KEY' -and
    $_ -notmatch 'appsettings\.Development\.json'
})

if (@($failures).Count -gt 0) {
    Write-Host 'Potential secrets detected:' -ForegroundColor Red
    $failures | ForEach-Object { Write-Host "  $_" -ForegroundColor Red }
    exit 1
}

Write-Host 'Secrets scan: clean' -ForegroundColor Green
exit 0
