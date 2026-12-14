[CmdletBinding()]
param(
    [ValidateSet('start', 'status', 'test-editmode', 'test-playmode', 'build-windows', 'validate-assets')]
    [string]$Action = 'status',
    [string]$OutputPath
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$Unity = if ($env:UNITY_EDITOR_PATH) { $env:UNITY_EDITOR_PATH } else { 'E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe' }
$RuntimeRoot = Join-Path $ProjectRoot '.ai-tools'
$LogDir = Join-Path $RuntimeRoot 'logs'
$ResultDir = Join-Path $RuntimeRoot 'test-results'
$EditorPidFile = Join-Path $RuntimeRoot 'unity-editor.pid'

function Assert-Unity {
    if (-not (Test-Path -LiteralPath $Unity)) { throw "Unity Editor not found: $Unity" }
}

function Test-EditorOpen {
    return [bool](Get-Process Unity -ErrorAction SilentlyContinue) -or (Test-Path -LiteralPath (Join-Path $ProjectRoot 'Temp\UnityLockfile'))
}

function Invoke-Batch([string[]]$Arguments, [string]$LogName) {
    Assert-Unity
    if (Test-EditorOpen) {
        throw 'Close Unity Editor before running batch-mode tests or builds against this project.'
    }
    [System.IO.Directory]::CreateDirectory($LogDir) | Out-Null
    $log = Join-Path $LogDir $LogName
    $startArgs = @{
        FilePath = $Unity
        ArgumentList = $Arguments
        WorkingDirectory = $ProjectRoot
        WindowStyle = 'Hidden'
        RedirectStandardOutput = $log
        RedirectStandardError = ($log + '.stderr.log')
        Wait = $true
        PassThru = $true
    }
    $process = Start-Process @startArgs
    return [pscustomobject]@{ ExitCode = $process.ExitCode; Log = $log }
}

switch ($Action) {
    'start' {
        Assert-Unity
        if (Test-EditorOpen) {
            Write-Output 'Unity Editor already appears to own this project.'
            return
        }
        [System.IO.Directory]::CreateDirectory($LogDir) | Out-Null
        $log = Join-Path $LogDir 'unity-editor.log'
        $startArgs = @{
            FilePath = $Unity
            ArgumentList = @('-projectPath', $ProjectRoot, '-logFile', $log)
            WorkingDirectory = $ProjectRoot
            PassThru = $true
        }
        $process = Start-Process @startArgs
        [System.IO.File]::WriteAllText($EditorPidFile, [string]$process.Id)
        Write-Output "Started Unity Editor PID $($process.Id). Log: $log"
    }
    'status' {
        Assert-Unity
        [pscustomobject]@{
            Unity = $Unity
            EditorProcess = (Get-Process Unity -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty Id)
            ProjectLock = Test-Path -LiteralPath (Join-Path $ProjectRoot 'Temp\UnityLockfile')
            Project = $ProjectRoot
        } | Format-List
    }
    'test-editmode' {
        [System.IO.Directory]::CreateDirectory($ResultDir) | Out-Null
        $xml = Join-Path $ResultDir 'editmode-results.xml'
        $arguments = @('-batchmode', '-nographics', '-projectPath', $ProjectRoot, '-runTests', '-testPlatform', 'EditMode', '-testResults', $xml, '-logFile', (Join-Path $LogDir 'editmode.log'))
        $result = Invoke-Batch $arguments 'editmode-stdout.log'
        if ($result.ExitCode -ne 0) { throw "EditMode tests failed with exit code $($result.ExitCode). See $($result.Log)" }
        Write-Output "EditMode test process completed. Results: $xml"
    }
    'test-playmode' {
        [System.IO.Directory]::CreateDirectory($ResultDir) | Out-Null
        $xml = Join-Path $ResultDir 'playmode-results.xml'
        $arguments = @('-batchmode', '-projectPath', $ProjectRoot, '-runTests', '-testPlatform', 'PlayMode', '-testResults', $xml, '-logFile', (Join-Path $LogDir 'playmode.log'))
        $result = Invoke-Batch $arguments 'playmode-stdout.log'
        if ($result.ExitCode -ne 0) { throw "PlayMode tests failed with exit code $($result.ExitCode). See $($result.Log)" }
        Write-Output "PlayMode test process completed. Results: $xml"
    }
    'build-windows' {
        if (-not $OutputPath) { $OutputPath = Join-Path $ProjectRoot 'Builds\Windows\Hearthvale.exe' }
        $arguments = @('-batchmode', '-nographics', '-quit', '-projectPath', $ProjectRoot, '-executeMethod', 'Hearthvale.Editor.Automation.CommandLineBuild.BuildWindowsDevelopment', '-hearthvaleBuildPath', $OutputPath, '-logFile', (Join-Path $LogDir 'build-windows.log'))
        $result = Invoke-Batch $arguments 'build-windows-stdout.log'
        if ($result.ExitCode -ne 0) { throw "Windows build failed with exit code $($result.ExitCode). See $($result.Log)" }
        if (-not (Test-Path -LiteralPath $OutputPath)) { throw "Build process exited successfully but output was not found: $OutputPath" }
        Write-Output "Windows build available at $OutputPath"
    }
    'validate-assets' {
        & (Join-Path $PSScriptRoot 'check-repository.ps1') -SkipGit
    }
}
