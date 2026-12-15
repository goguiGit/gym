<#
.SYNOPSIS
Starts Gym Market for local testing: GymMarket.Api and the React/Vite web.

.DESCRIPTION
Each service opens in its own console window so its log stays visible. The script waits for every piece
to answer before starting the next one and prints the URLs at the end. Re-running it is safe: pieces that
already answer are left alone.

.EXAMPLE
.\scripts\dev-up.ps1
.\scripts\dev-up.ps1 -SkipWeb                # API only
.\scripts\dev-up.ps1 -NoBrowser
.\scripts\dev-up.ps1 -TimeoutSeconds 300     # slow first start: the API creates the database
#>
[CmdletBinding()]
param(
    [switch] $SkipWeb,
    [switch] $NoBrowser,
    [int] $TimeoutSeconds = 120
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$shell = if (Get-Command pwsh -ErrorAction SilentlyContinue) { 'pwsh' } else { 'powershell' }

function Step([string] $Title) { Write-Host "`n== $Title" -ForegroundColor Cyan }

function Test-Url([string] $Url) {
    try {
        Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 3 | Out-Null
        $true
    }
    catch { $false }
}

function Wait-Url([string] $Name, [string] $Url) {
    $deadline = (Get-Date).AddSeconds($TimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        if (Test-Url $Url) { Write-Host "   ok   $Name at $Url" -ForegroundColor Green; return }
        Start-Sleep -Seconds 2
    }
    throw "$Name did not answer at $Url within $TimeoutSeconds s. Check its window."
}

function Start-Window([string] $Title, [string] $WorkingDirectory, [string] $Command) {
    $script = "`$Host.UI.RawUI.WindowTitle = '$Title'; Set-Location '$WorkingDirectory'; $Command"
    Start-Process $shell -ArgumentList '-NoExit', '-Command', $script | Out-Null
    Write-Host "   started '$Title' in a new window"
}

Step 'GymMarket.Api'
if (Test-Url 'http://localhost:5080/api/muscles') { Write-Host '   ok   already running' -ForegroundColor Green }
else {
    Start-Window 'GymMarket.Api' $root 'dotnet run --project src/GymMarket.Api'
    Wait-Url 'GymMarket.Api' 'http://localhost:5080/api/muscles'
}

if (-not $SkipWeb) {
    Step 'Web (Vite)'
    $web = Join-Path $root 'src/GymMarket.Web'
    if (Test-Url 'http://localhost:5173/') { Write-Host '   ok   already running' -ForegroundColor Green }
    else {
        if (-not (Test-Path (Join-Path $web 'node_modules'))) {
            Write-Host '   npm install (first run)...'
            Push-Location $web; npm.cmd install --no-audit --no-fund | Out-Null; Pop-Location
            if ($LASTEXITCODE -ne 0) { throw 'npm install failed; see the error above.' }
        }
        Start-Window 'GymMarket.Web' $web 'npm.cmd run dev'
        Wait-Url 'Web' 'http://localhost:5173/'
    }
    if (-not $NoBrowser) { Start-Process 'http://localhost:5173/' }
}

Write-Host ''
Write-Host 'Everything is up:' -ForegroundColor Green
Write-Host '   API     http://localhost:5080/api/muscles'
if (-not $SkipWeb) {
    Write-Host '   Web     http://localhost:5173'
    Write-Host '   Admin   http://localhost:5173/admin/login'
}
Write-Host "Stop everything with scripts\dev-down.ps1"
