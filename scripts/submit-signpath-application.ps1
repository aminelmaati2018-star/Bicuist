#Requires -Version 5.1
# Submits SignPath Foundation OSS application via HubSpot form API.

param(
    [string]$Email = 'aminelmaati2018@gmail.com',
    [string]$FirstName = 'Amine',
    [string]$LastName = 'El Maati',
    [string]$ProjectName = 'Bicuist',
    [string]$Website = 'https://bicuist.com',
    [string]$RepoUrl = 'https://github.com/aminelmaati2018-star/Bicuist'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$message = @"
$ProjectName (CleanupTool.exe) - free Windows Update recovery tool for Windows 10/11.
MIT licensed open source: $RepoUrl
Website download: $Website/get
CI: GitHub Actions (.github/workflows/ci.yml, release-sign.yml)
Artifact config: .signpath/artifact-configuration.xml (bootstrap + payload CleanupTool.exe)
"@

$body = @{
    fields = @(
        @{ name = 'email'; value = $Email },
        @{ name = 'firstname'; value = $FirstName },
        @{ name = 'lastname'; value = $LastName },
        @{ name = 'company'; value = $ProjectName },
        @{ name = 'website'; value = $Website },
        @{ name = 'message'; value = $message.Trim() }
    )
    context = @{
        pageUri = 'https://signpath.org/apply'
        pageName = 'SignPath Foundation Apply'
    }
} | ConvertTo-Json -Depth 5

$response = Invoke-WebRequest -Method Post `
    -Uri 'https://api.hsforms.com/submissions/v3/integration/submit/145110231/bf62807d-bb72-4e45-9bde-1f3a53ba2472' `
    -ContentType 'application/json' `
    -Body $body `
    -UseBasicParsing

Write-Host "SignPath application submitted (HTTP $($response.StatusCode))." -ForegroundColor Green
