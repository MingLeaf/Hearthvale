[CmdletBinding()]
param(
    [string]$ProjectRoot = '',
    [switch]$SelfTest
)

$ErrorActionPreference = 'Stop'
$expectedVersion = '1.1.7'
if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
    $scriptDirectory = Split-Path -Parent $MyInvocation.MyCommand.Path
    $ProjectRoot = Split-Path -Parent (Split-Path -Parent $scriptDirectory)
}

function Add-Failure {
    param($Failures, [string]$Message)
    $Failures.Add($Message) | Out-Null
}

function Read-JsonFile {
    param([string]$Path)
    return (Get-Content -LiteralPath $Path -Raw -Encoding UTF8 | ConvertFrom-Json)
}

function Test-NavigationDependencies {
    param([string]$Root)

    $failures = New-Object 'System.Collections.Generic.List[string]'
    $manifestPath = Join-Path $Root 'Packages\manifest.json'
    $lockPath = Join-Path $Root 'Packages\packages-lock.json'
    $areasPath = Join-Path $Root 'ProjectSettings\NavMeshAreas.asset'

    if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf)) {
        Add-Failure $failures "Packages/manifest.json is missing under $Root."
    }
    else {
        try {
            $manifest = Read-JsonFile $manifestPath
            $package = $manifest.dependencies.PSObject.Properties['com.unity.ai.navigation']
            if ($null -eq $package) {
                Add-Failure $failures "Package com.unity.ai.navigation is missing from Packages/manifest.json; expected=$expectedVersion."
            }
            elseif ([string]$package.Value -ne $expectedVersion) {
                Add-Failure $failures "Package version mismatch in Packages/manifest.json: expected=$expectedVersion actual=$($package.Value)."
            }

            $aiModule = $manifest.dependencies.PSObject.Properties['com.unity.modules.ai']
            if ($null -eq $aiModule -or [string]$aiModule.Value -ne '1.0.0') {
                Add-Failure $failures "Required built-in dependency com.unity.modules.ai 1.0.0 is missing or mismatched in Packages/manifest.json."
            }
        }
        catch {
            Add-Failure $failures "Packages/manifest.json could not be parsed: $($_.Exception.Message)"
        }
    }

    if (-not (Test-Path -LiteralPath $lockPath -PathType Leaf)) {
        Add-Failure $failures "Packages/packages-lock.json is missing under $Root."
    }
    else {
        try {
            $lock = Read-JsonFile $lockPath
            $locked = $lock.dependencies.PSObject.Properties['com.unity.ai.navigation']
            if ($null -eq $locked) {
                Add-Failure $failures "Package com.unity.ai.navigation is missing from Packages/packages-lock.json; expected=$expectedVersion."
            }
            elseif ([string]$locked.Value.version -ne $expectedVersion) {
                Add-Failure $failures "Package version mismatch in Packages/packages-lock.json: expected=$expectedVersion actual=$($locked.Value.version)."
            }

            $lockedModule = $lock.dependencies.PSObject.Properties['com.unity.modules.ai']
            if ($null -eq $lockedModule -or [string]$lockedModule.Value.version -ne '1.0.0') {
                Add-Failure $failures "Required dependency com.unity.modules.ai 1.0.0 is missing or mismatched in Packages/packages-lock.json."
            }
        }
        catch {
            Add-Failure $failures "Packages/packages-lock.json could not be parsed: $($_.Exception.Message)"
        }
    }

    if (-not (Test-Path -LiteralPath $areasPath -PathType Leaf)) {
        Add-Failure $failures "ProjectSettings/NavMeshAreas.asset is missing; Agent Type 0 (Humanoid) settings are unavailable."
    }
    else {
        $lines = Get-Content -LiteralPath $areasPath -Encoding UTF8
        $inAgentZero = $false
        $fields = @{}
        foreach ($line in $lines) {
            if (-not $inAgentZero -and $line -match '^\s*agentTypeID:\s*(\S+)\s*$') {
                $parsedId = 0
                if ([int]::TryParse($Matches[1], [ref]$parsedId) -and $parsedId -eq 0) {
                    $inAgentZero = $true
                }
                continue
            }

            if ($inAgentZero) {
                if ($line -match '^\s{2}m_SettingNames:') {
                    break
                }
                if ($line -match '^\s{4}([A-Za-z0-9_]+):\s*(.*?)\s*$') {
                    $fields[$Matches[1]] = $Matches[2]
                }
            }
        }

        if (-not $inAgentZero -or $fields.Count -eq 0) {
            Add-Failure $failures 'Agent Type 0 (Humanoid) is missing from ProjectSettings/NavMeshAreas.asset.'
        }
        else {
            $expectedFields = [ordered]@{
                agentRadius = 0.4
                agentHeight = 1.8
                agentSlope = 45.0
                agentClimb = 0.3
                minRegionArea = 2.0
                manualCellSize = 1.0
                cellSize = 0.125
                manualTileSize = 1.0
                tileSize = 128.0
            }
            $invariant = [Globalization.CultureInfo]::InvariantCulture
            foreach ($field in $expectedFields.Keys) {
                if (-not $fields.ContainsKey($field)) {
                    Add-Failure $failures "Agent Type 0 field '$field' is missing; expected=$($expectedFields[$field])."
                    continue
                }

                $actual = 0.0
                $style = [Globalization.NumberStyles]::Float
                if (-not [double]::TryParse([string]$fields[$field], $style, $invariant, [ref]$actual)) {
                    Add-Failure $failures "Agent Type 0 field '$field' is not numeric: actual=$($fields[$field]); expected=$($expectedFields[$field])."
                    continue
                }

                if ([Math]::Abs($actual - [double]$expectedFields[$field]) -gt 0.0001) {
                    Add-Failure $failures "Agent Type 0 field '$field' mismatch: expected=$($expectedFields[$field]) actual=$actual."
                }
            }

            $rawAreas = Get-Content -LiteralPath $areasPath -Raw -Encoding UTF8
            if ($rawAreas -notmatch '(?ms)^\s*m_SettingNames:\s*\r?\n\s*-\s*Humanoid\s*$') {
                Add-Failure $failures 'Agent Type 0 display name must remain Humanoid in ProjectSettings/NavMeshAreas.asset.'
            }
        }
    }

    return [pscustomobject]@{
        IsValid = ($failures.Count -eq 0)
        Failures = $failures.ToArray()
    }
}

$repository = [IO.Path]::GetFullPath((Join-Path $ProjectRoot '.'))

if (-not $SelfTest) {
    $result = Test-NavigationDependencies $repository
    if ($result.IsValid) {
        Write-Output '[PASS] Phase 2 navigation dependencies: com.unity.ai.navigation 1.1.7 resolved; Agent Type 0 (Humanoid) settings match.'
        exit 0
    }

    foreach ($failure in $result.Failures) {
        Write-Output "[FAIL] $failure"
    }
    exit 1
}

$tempBase = Join-Path $repository '.ai-tools\tmp'
New-Item -ItemType Directory -Path $tempBase -Force | Out-Null
$fixtureRoot = Join-Path $tempBase ('navigation-dependency-selftest-' + [Guid]::NewGuid().ToString('N'))
$resolvedFixture = [IO.Path]::GetFullPath($fixtureRoot)
$resolvedBase = [IO.Path]::GetFullPath($tempBase) + [IO.Path]::DirectorySeparatorChar
if (-not $resolvedFixture.StartsWith($resolvedBase, [StringComparison]::OrdinalIgnoreCase)) {
    throw "Refusing to create self-test fixture outside .ai-tools/tmp: $resolvedFixture"
}

function New-Fixture {
    param([string]$Name)
    $path = Join-Path $fixtureRoot $Name
    New-Item -ItemType Directory -Path (Join-Path $path 'Packages') -Force | Out-Null
    New-Item -ItemType Directory -Path (Join-Path $path 'ProjectSettings') -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $repository 'Packages\manifest.json') -Destination (Join-Path $path 'Packages\manifest.json')
    Copy-Item -LiteralPath (Join-Path $repository 'Packages\packages-lock.json') -Destination (Join-Path $path 'Packages\packages-lock.json')
    Copy-Item -LiteralPath (Join-Path $repository 'ProjectSettings\NavMeshAreas.asset') -Destination (Join-Path $path 'ProjectSettings\NavMeshAreas.asset')
    return $path
}

function Set-DependencyVersion {
    param([string]$Path, [string]$Version)
    $document = Read-JsonFile $Path
    $package = $document.dependencies.PSObject.Properties['com.unity.ai.navigation'].Value
    if ($package -is [string]) {
        $document.dependencies.'com.unity.ai.navigation' = $Version
    }
    else {
        $package.version = $Version
    }
    [IO.File]::WriteAllText($Path, ($document | ConvertTo-Json -Depth 20), (New-Object Text.UTF8Encoding($false)))
}

function Assert-Diagnostic {
    param([string]$Name, [string]$Fixture, [bool]$ExpectedValid, [string[]]$ExpectedFragments = @())
    $result = Test-NavigationDependencies $Fixture
    if ($result.IsValid -ne $ExpectedValid) {
        throw "Self-test '$Name' expected valid=$ExpectedValid actual=$($result.IsValid): $($result.Failures -join ' | ')"
    }

    $joined = $result.Failures -join "`n"
    foreach ($fragment in $ExpectedFragments) {
        if ($joined.IndexOf($fragment, [StringComparison]::OrdinalIgnoreCase) -lt 0) {
            throw "Self-test '$Name' missing diagnostic fragment '$fragment': $joined"
        }
    }

    Write-Output "[PASS] Diagnostic self-test '$Name' (valid=$($result.IsValid))."
}

try {
    $valid = New-Fixture 'valid'
    Assert-Diagnostic -Name 'valid-baseline' -Fixture $valid -ExpectedValid $true

    $missingPackage = New-Fixture 'missing-package'
    $manifestPath = Join-Path $missingPackage 'Packages\manifest.json'
    $manifest = Read-JsonFile $manifestPath
    $manifest.dependencies.PSObject.Properties.Remove('com.unity.ai.navigation')
    [IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Depth 20), (New-Object Text.UTF8Encoding($false)))
    Assert-Diagnostic -Name 'missing-package' -Fixture $missingPackage -ExpectedValid $false -ExpectedFragments @(
        'com.unity.ai.navigation is missing from Packages/manifest.json')

    $wrongVersion = New-Fixture 'wrong-version'
    Set-DependencyVersion (Join-Path $wrongVersion 'Packages\manifest.json') '1.1.6'
    Set-DependencyVersion (Join-Path $wrongVersion 'Packages\packages-lock.json') '1.1.6'
    Assert-Diagnostic -Name 'wrong-version' -Fixture $wrongVersion -ExpectedValid $false -ExpectedFragments @(
        'manifest.json: expected=1.1.7 actual=1.1.6',
        'packages-lock.json: expected=1.1.7 actual=1.1.6')

    $missingAgent = New-Fixture 'missing-agent-zero'
    $areasPath = Join-Path $missingAgent 'ProjectSettings\NavMeshAreas.asset'
    $areas = [IO.File]::ReadAllText($areasPath)
    [IO.File]::WriteAllText($areasPath, $areas.Replace('agentTypeID: 0', 'agentTypeID: 42'), (New-Object Text.UTF8Encoding($false)))
    Assert-Diagnostic -Name 'missing-agent-zero' -Fixture $missingAgent -ExpectedValid $false -ExpectedFragments @(
        'Agent Type 0 (Humanoid) is missing')

    $invalidAgent = New-Fixture 'invalid-agent-zero'
    $areasPath = Join-Path $invalidAgent 'ProjectSettings\NavMeshAreas.asset'
    $areas = [IO.File]::ReadAllText($areasPath)
    $areas = $areas.Replace('agentRadius: 0.4', 'agentRadius: 0').Replace('agentHeight: 1.8', 'agentHeight: 1.4').Replace('cellSize: 0.125', 'cellSize: invalid')
    [IO.File]::WriteAllText($areasPath, $areas, (New-Object Text.UTF8Encoding($false)))
    Assert-Diagnostic -Name 'invalid-agent-zero' -Fixture $invalidAgent -ExpectedValid $false -ExpectedFragments @(
        "field 'agentRadius' mismatch", "field 'agentHeight' mismatch", "field 'cellSize' is not numeric")
}
finally {
    if (Test-Path -LiteralPath $resolvedFixture) {
        $resolvedTarget = [IO.Path]::GetFullPath($resolvedFixture)
        if ($resolvedTarget.StartsWith($resolvedBase, [StringComparison]::OrdinalIgnoreCase)) {
            Remove-Item -LiteralPath $resolvedTarget -Recurse -Force
        }
    }
}
