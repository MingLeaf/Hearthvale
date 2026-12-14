[CmdletBinding()]
param(
    [switch]$Interactive,
    [switch]$SkipUnity,
    [int]$TimeoutSeconds = 240
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$McpScript = Join-Path $PSScriptRoot 'mcp-server.ps1'
$UnityScript = Join-Path $PSScriptRoot 'unity.ps1'
$VerifyScript = Join-Path $PSScriptRoot 'verify-environment.ps1'

function Write-Step([string]$Text) {
    Write-Host $Text -ForegroundColor Cyan
}

function Get-McpHealth {
    try { return Invoke-RestMethod -Uri 'http://127.0.0.1:8080/health' -TimeoutSec 3 }
    catch { return $null }
}

function Get-UnityInstanceCount {
    try {
        $result = Invoke-RestMethod -Uri 'http://127.0.0.1:8080/api/instances' -TimeoutSec 3
        return [int]$result.instances.Count
    }
    catch { return 0 }
}

try {
    Set-Location $ProjectRoot

    Write-Step '[1/3] Starting unityMCP...'
    & $McpScript start

    if (-not $SkipUnity) {
        Write-Step '[2/3] Opening Hearthvale in Unity...'
        & $UnityScript start
    }
    else {
        Write-Step '[2/3] Unity start skipped by request.'
    }

    Write-Step '[3/3] Waiting for Unity MCP connection...'
    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    $ready = $false
    while ([DateTime]::UtcNow -lt $deadline) {
        $health = Get-McpHealth
        $instanceCount = Get-UnityInstanceCount
        if ($health -and $instanceCount -gt 0) {
            $ready = $true
            break
        }
        Start-Sleep -Seconds 2
    }

    if (-not $ready) {
        throw "Unity MCP did not become ready within $TimeoutSeconds seconds. Run scripts/ai/verify-environment.ps1 and inspect .ai-tools/logs."
    }

    Write-Step 'Environment is connected.'
    & $VerifyScript
    if ($LASTEXITCODE -ne 0) {
        throw 'Environment verification failed.'
    }

    Write-Host ''
    Write-Host 'Hearthvale AI is ready.' -ForegroundColor Green
    Write-Host 'In Codex, use prompts such as: 使用 unity-feature 实现...'
    Write-Host 'Daily guide: docs/AI/DailyUsageGuide.md'
}
catch {
    Write-Host ''
    Write-Host ('START FAILED: ' + $_.Exception.Message) -ForegroundColor Red
    Write-Host 'Logs: .ai-tools/logs'
    if ($Interactive) {
        Read-Host 'Press Enter to close'
    }
    exit 1
}

if ($Interactive) {
    Read-Host 'Press Enter to close'
}
