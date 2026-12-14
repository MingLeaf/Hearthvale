[CmdletBinding()]
param(
    [ValidateSet('start', 'stop', 'restart', 'status')]
    [string]$Action = 'status'
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$RuntimeRoot = Join-Path $ProjectRoot '.ai-tools'
$PidFile = Join-Path $RuntimeRoot 'unity-mcp.pid'
$LogDir = Join-Path $RuntimeRoot 'logs'
$Python = 'E:\SoftWare\Anaconda\python.exe'
$PythonPath = Join-Path $RuntimeRoot 'python-packages'

function Get-McpHealth {
    try {
        return Invoke-RestMethod -Uri 'http://127.0.0.1:8080/health' -TimeoutSec 3
    }
    catch {
        return $null
    }
}

function Get-TrackedProcess {
    if (-not (Test-Path -LiteralPath $PidFile)) { return $null }
    $idText = (Get-Content -LiteralPath $PidFile -Raw).Trim()
    if ($idText -notmatch '^\d+$') { return $null }
    return Get-Process -Id ([int]$idText) -ErrorAction SilentlyContinue
}

function Show-Status {
    $health = Get-McpHealth
    $process = Get-TrackedProcess
    $listener = Get-NetTCPConnection -LocalPort 8080 -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1

    [pscustomobject]@{
        Health = if ($health) { $health.status } else { 'unavailable' }
        Version = if ($health) { $health.version } else { $null }
        ProcessId = if ($process) { $process.Id } else { $null }
        Port = if ($listener) { $listener.LocalPort } else { $null }
        Url = 'http://127.0.0.1:8080/mcp'
    } | Format-List
}

function Start-Server {
    if (-not (Test-Path -LiteralPath $Python)) {
        throw "Conda Python not found: $Python. Set up the existing Conda installation first."
    }
    if (-not (Test-Path -LiteralPath $PythonPath)) {
        throw "MCP package directory not found: $PythonPath"
    }

    $health = Get-McpHealth
    if ($health) {
        Write-Output "unityMCP is already healthy (version $($health.version))."
        return
    }

    $listener = Get-NetTCPConnection -LocalPort 8080 -State Listen -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($listener) {
        throw "Port 8080 is occupied by process $($listener.OwningProcess), but it is not a healthy unityMCP server."
    }

    [System.IO.Directory]::CreateDirectory($LogDir) | Out-Null
    $env:PYTHONPATH = $PythonPath
    $env:DISABLE_TELEMETRY = '1'
    $env:UNITY_MCP_DISABLE_TELEMETRY = '1'
    $env:MCP_DISABLE_TELEMETRY = '1'
    $env:UNITY_MCP_LOG_DIR = Join-Path $LogDir 'unity-mcp'

    $stdout = Join-Path $LogDir 'unity-mcp.stdout.log'
    $stderr = Join-Path $LogDir 'unity-mcp.stderr.log'
    $startArgs = @{
        FilePath = $Python
        ArgumentList = @('-m', 'main', '--transport', 'http', '--http-host', '127.0.0.1', '--http-port', '8080', '--project-scoped-tools')
        WorkingDirectory = $ProjectRoot
        WindowStyle = 'Hidden'
        RedirectStandardOutput = $stdout
        RedirectStandardError = $stderr
        PassThru = $true
    }
    $process = Start-Process @startArgs

    [System.IO.File]::WriteAllText($PidFile, [string]$process.Id)

    $deadline = [DateTime]::UtcNow.AddSeconds(45)
    while ([DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 500
        if ($process.HasExited) { break }
        $health = Get-McpHealth
        if ($health) {
            Write-Output "Started unityMCP $($health.version) with PID $($process.Id)."
            return
        }
    }

    $tail = @()
    if (Test-Path -LiteralPath $stdout) { $tail += Get-Content -LiteralPath $stdout -Tail 20 }
    if (Test-Path -LiteralPath $stderr) { $tail += Get-Content -LiteralPath $stderr -Tail 20 }
    throw ("unityMCP did not become healthy." + [Environment]::NewLine + ($tail -join [Environment]::NewLine))
}

function Stop-Server {
    $process = Get-TrackedProcess
    if ($process) {
        Stop-Process -Id $process.Id
        $process.WaitForExit(10000) | Out-Null
        Write-Output "Stopped unityMCP PID $($process.Id)."
    }
    else {
        Write-Output 'No tracked unityMCP process is running.'
    }

    if (Test-Path -LiteralPath $PidFile) {
        Remove-Item -LiteralPath $PidFile -Force
    }

    if (Get-McpHealth) {
        Write-Output 'Port 8080 still serves a healthy unityMCP process that was not started by this script.'
    }
}

switch ($Action) {
    'start' { Start-Server }
    'stop' { Stop-Server }
    'restart' { Stop-Server; Start-Server }
    'status' { Show-Status }
}
