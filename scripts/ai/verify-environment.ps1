[CmdletBinding()]
param()

$ErrorActionPreference = 'Continue'
$ProjectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$checks = [System.Collections.Generic.List[object]]::new()

function Add-Check([string]$Name, [bool]$Pass, [string]$Detail) {
    $checks.Add([pscustomobject]@{ Check = $Name; Result = if ($Pass) { 'PASS' } else { 'FAIL' }; Detail = $Detail })
}

$Unity = if ($env:UNITY_EDITOR_PATH) { $env:UNITY_EDITOR_PATH } else { 'E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe' }
$CondaPython = 'E:\SoftWare\Anaconda\python.exe'
$Manifest = Join-Path $ProjectRoot 'Packages\manifest.json'
$Lock = Join-Path $ProjectRoot 'Packages\packages-lock.json'
$McpPackageDir = Join-Path $ProjectRoot '.ai-tools\python-packages'
$SkillsRoot = Join-Path $ProjectRoot '.agents\skills'
$Skills = @(Get-ChildItem -LiteralPath $SkillsRoot -Directory -ErrorAction SilentlyContinue | Where-Object { Test-Path -LiteralPath (Join-Path $_.FullName 'SKILL.md') })

Add-Check 'Unity Editor' (Test-Path -LiteralPath $Unity) $Unity
Add-Check 'Existing Conda Python' (Test-Path -LiteralPath $CondaPython) $CondaPython
Add-Check 'MCP package cache (D:)' (Test-Path -LiteralPath $McpPackageDir) $McpPackageDir
Add-Check 'Project Skills' ($Skills.Count -ge 14) "$($Skills.Count) discovered"
Add-Check 'UPM manifest pin' ([bool]((Get-Content -LiteralPath $Manifest -Raw) -match 'com\.coplaydev\.unity-mcp')) 'com.coplaydev.unity-mcp'
Add-Check 'UPM lock resolved' ((Test-Path -LiteralPath $Lock) -and [bool]((Get-Content -LiteralPath $Lock -Raw) -match 'com\.coplaydev\.unity-mcp')) 'Packages/packages-lock.json'

try {
    $health = Invoke-RestMethod -Uri 'http://127.0.0.1:8080/health' -TimeoutSec 3
    Add-Check 'unityMCP health' ($health.status -eq 'healthy' -and $health.version -eq '10.3.0') ($health | ConvertTo-Json -Compress)
}
catch {
    Add-Check 'unityMCP health' $false $_.Exception.Message
}

try {
    $mcpList = (& codex mcp list 2>&1 | Out-String)
    Add-Check 'Codex MCP registration' ($mcpList -match 'unityMCP\s+http://127\.0\.0\.1:8080/mcp') 'global unityMCP entry'
}
catch {
    Add-Check 'Codex MCP registration' $false $_.Exception.Message
}

Add-Check 'Unity Editor process' ([bool](Get-Process Unity -ErrorAction SilentlyContinue)) 'interactive Editor connected to project'
Add-Check 'Unity project lock' (Test-Path -LiteralPath (Join-Path $ProjectRoot 'Temp\UnityLockfile')) 'Temp/UnityLockfile'

$checks | Format-Table -AutoSize
$failed = @($checks | Where-Object { $_.Result -eq 'FAIL' }).Count
if ($failed -gt 0) { exit 1 }
