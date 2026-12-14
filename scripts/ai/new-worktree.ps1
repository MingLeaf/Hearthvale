[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidatePattern('^[a-z0-9][a-z0-9-]*$')]
    [string]$Name,
    [string]$BaseBranch = 'main'
)

$ErrorActionPreference = 'Stop'
$ProjectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$WorktreeRoot = 'D:\codes\Unity\Hearthvale-worktrees'
$Target = Join-Path $WorktreeRoot $Name
$Branch = "codex/$Name"
$Git = (Get-Command git -ErrorAction Stop).Source

if (Test-Path -LiteralPath $Target) { throw "Worktree target already exists: $Target" }
[System.IO.Directory]::CreateDirectory($WorktreeRoot) | Out-Null

& $Git -C $ProjectRoot worktree add -b $Branch $Target $BaseBranch
if ($LASTEXITCODE -ne 0) { throw "git worktree add failed with exit code $LASTEXITCODE" }

Write-Output "Created $Branch at $Target"
Write-Output 'Each worktree needs its own Unity Library import. Open the worktree as a separate Unity process and do not share Library folders.'
