[CmdletBinding()]
param([switch]$SkipGit)

$ErrorActionPreference = 'Stop'
$ProjectRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$AssetsRoot = Join-Path $ProjectRoot 'Assets'
$missingMeta = [System.Collections.Generic.List[string]]::new()

$ignoredNames = @('.DS_Store', 'Thumbs.db')
Get-ChildItem -LiteralPath $AssetsRoot -Recurse -Force | Where-Object {
    $_.Name -notlike '*.meta' -and $_.Name -notin $ignoredNames -and $_.Name -notlike '.*.swp'
} | ForEach-Object {
    $meta = $_.FullName + '.meta'
    if (-not (Test-Path -LiteralPath $meta)) {
        $missingMeta.Add($_.FullName.Substring($ProjectRoot.Length + 1))
    }
}

$secretCandidates = @()
if (-not $SkipGit) {
    $git = Get-Command git -ErrorAction SilentlyContinue
    if (-not $git) { throw 'git executable not found.' }
    $status = & $git.Source -C $ProjectRoot status --short
    Write-Output '--- Git status ---'
    if ($status) { $status } else { Write-Output 'working tree clean' }

    $secretCandidates = Get-ChildItem -LiteralPath $ProjectRoot -Recurse -File -Force -ErrorAction SilentlyContinue |
        Where-Object {
            $_.FullName -notmatch '[\\/](Library|Temp|Logs|obj|\.git|\.ai-tools)[\\/]' -and
            ($_.Name -match '^\.env($|\.)' -or $_.Extension -in @('.pem', '.key', '.p12', '.pfx', '.sqlite', '.db'))
        } |
        Select-Object -ExpandProperty FullName
}

Write-Output '--- Asset meta audit ---'
if ($missingMeta.Count -eq 0) {
    Write-Output 'PASS: every Assets entry has a matching .meta file.'
}
else {
    Write-Output "FAIL: $($missingMeta.Count) Assets entries are missing .meta files."
    $missingMeta | Sort-Object | ForEach-Object { Write-Output $_ }
}

Write-Output '--- Sensitive-file audit ---'
if ($secretCandidates.Count -eq 0) {
    Write-Output 'PASS: no obvious credential, database, or local secret files outside ignored runtime paths.'
}
else {
    Write-Output "FAIL: review $($secretCandidates.Count) potential sensitive files."
    $secretCandidates | ForEach-Object { Write-Output $_.Substring($ProjectRoot.Length + 1) }
}

if ($missingMeta.Count -gt 0 -or $secretCandidates.Count -gt 0) { exit 1 }
