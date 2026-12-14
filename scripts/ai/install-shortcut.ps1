[CmdletBinding()]
param(
    [string]$ShortcutName = 'Hearthvale AI'
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$StartScript = Join-Path $PSScriptRoot 'start.ps1'
$Desktop = [Environment]::GetFolderPath('Desktop')
$ShortcutPath = Join-Path $Desktop ($ShortcutName + '.lnk')
$PowerShell = Join-Path $env:SystemRoot 'System32\WindowsPowerShell\v1.0\powershell.exe'
$UnityIcon = 'E:\SoftWare\Unity Hub\Editor\2022.3.62f3c1\Editor\Unity.exe'

if (-not (Test-Path -LiteralPath $StartScript)) { throw "Start script not found: $StartScript" }
if (-not (Test-Path -LiteralPath $Desktop)) { throw "Desktop folder not found: $Desktop" }

$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($ShortcutPath)
$shortcut.TargetPath = $PowerShell
$shortcut.Arguments = '-NoProfile -ExecutionPolicy Bypass -File "' + $StartScript + '" -Interactive'
$shortcut.WorkingDirectory = $ProjectRoot
$shortcut.Description = 'Start Hearthvale unityMCP and Unity Editor'
if (Test-Path -LiteralPath $UnityIcon) { $shortcut.IconLocation = $UnityIcon + ',0' }
$shortcut.Save()

Write-Output "Created shortcut: $ShortcutPath"
