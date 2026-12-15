<#
.SYNOPSIS
Stops what dev-up.ps1 started: the Vite dev server and GymMarket.Api.
#>

function Stop-Port([string] $Name, [int] $Port) {
    $owners = Get-NetTCPConnection -LocalPort $Port -State Listen -ErrorAction SilentlyContinue | Select-Object -ExpandProperty OwningProcess -Unique
    if (-not $owners) { Write-Host "   $Name (port $Port): not running"; return }
    foreach ($processId in $owners) {
        $process = Get-Process -Id $processId -ErrorAction SilentlyContinue
        if ($process) {
            Stop-Process -Id $processId -Force
            Write-Host "   $Name (port $Port): stopped $($process.ProcessName) $processId" -ForegroundColor Green
        }
    }
}

Stop-Port 'Web' 5173
Stop-Port 'GymMarket.Api' 5080
Get-Process GymMarket.Api -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
