[CmdletBinding()]
param(
    [string]$ProjectRoot = '',
    [string]$ReportPath = ''
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
    $ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}

if ([string]::IsNullOrWhiteSpace($ReportPath)) {
    $ReportPath = Join-Path $ProjectRoot 'build\unity-reports\purchased-assets-production-coverage.txt'
}

$ledgerPath = Join-Path $ProjectRoot 'Packages\purchased-assets-production-coverage.json'
if (-not (Test-Path -LiteralPath $ledgerPath)) {
    throw "Purchased asset production ledger is missing: $ledgerPath"
}

$ledger = Get-Content -LiteralPath $ledgerPath -Raw -Encoding UTF8 | ConvertFrom-Json
if ($ledger.schemaVersion -ne 1) {
    throw "Unsupported purchased asset production ledger schema: $($ledger.schemaVersion)"
}

$packages = @($ledger.packages)
$duplicateIds = @($packages | Group-Object id | Where-Object Count -gt 1)
if ($duplicateIds.Count -gt 0) {
    throw "Duplicate package IDs in production ledger: $($duplicateIds.Name -join ', ')"
}

$definedStatuses = @($ledger.statusDefinitions.PSObject.Properties.Name)
$unknownStatuses = @($packages | Where-Object { $_.status -notin $definedStatuses })
if ($unknownStatuses.Count -gt 0) {
    throw "Unknown production ledger statuses: $($unknownStatuses.id -join ', ')"
}

$lockIds = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($relativePath in @(
    'Packages\synty-packages.lock.json',
    'Packages\animation-packages.lock.json',
    'Packages\audio-packages.lock.json',
    'Packages\vfx-packages.lock.json',
    'Packages\presentation-components.lock.json'
)) {
    $lockPath = Join-Path $ProjectRoot $relativePath
    $lock = Get-Content -LiteralPath $lockPath -Raw -Encoding UTF8 | ConvertFrom-Json
    foreach ($package in @($lock.packages)) {
        if (-not [string]::IsNullOrWhiteSpace($package.id)) {
            [void]$lockIds.Add([string]$package.id)
        }
    }
}

foreach ($requiredComponentId in @('ork-framework-3', 'dungeon-architect', 'gaia-pro-vs', 'gena-pro')) {
    [void]$lockIds.Add($requiredComponentId)
}

$ledgerIds = [System.Collections.Generic.HashSet[string]]::new([System.StringComparer]::OrdinalIgnoreCase)
foreach ($package in $packages) {
    [void]$ledgerIds.Add([string]$package.id)
}

$unregistered = @($lockIds | Where-Object { -not $ledgerIds.Contains($_) } | Sort-Object)
if ($unregistered.Count -gt 0) {
    throw "Locked purchased packages have no production coverage record: $($unregistered -join ', ')"
}

$missingRoots = [System.Collections.Generic.List[string]]::new()
$invalidClaims = [System.Collections.Generic.List[string]]::new()
foreach ($package in $packages) {
    $roots = @($package.importRoots)
    foreach ($root in $roots) {
        $absoluteRoot = Join-Path $ProjectRoot $root
        if (-not (Test-Path -LiteralPath $absoluteRoot)) {
            $missingRoots.Add("$($package.id):$root")
        }
    }

    if ($package.status -eq 'missing-import' -and $roots.Count -ne 0) {
        $invalidClaims.Add("$($package.id): missing-import must not claim import roots")
    }

    if ($package.status -notin @('missing-import', 'catalog-only-controller-conflict', 'reference-acquisition-pending') -and $roots.Count -eq 0) {
        $invalidClaims.Add("$($package.id): status $($package.status) requires an imported root")
    }

    if ($package.status -in @('production-used-g2', 'g2-wired-awaiting-loop') -and @($package.evidence).Count -lt 2) {
        $invalidClaims.Add("$($package.id): status $($package.status) requires at least two evidence entries")
    }
}

if ($missingRoots.Count -gt 0) {
    throw "Production ledger claims imported roots that do not exist: $($missingRoots -join ', ')"
}
if ($invalidClaims.Count -gt 0) {
    throw "Invalid production coverage claims: $($invalidClaims -join '; ')"
}

$reportDirectory = Split-Path -Parent $ReportPath
New-Item -ItemType Directory -Force -Path $reportDirectory | Out-Null

$lines = [System.Collections.Generic.List[string]]::new()
$lines.Add('D2roidNew purchased asset production coverage audit')
$lines.Add("ObservedAt=$($ledger.observedAt)")
$lines.Add("RegisteredPackages=$($packages.Count)")
$lines.Add("LockedPurchasedPackages=$($lockIds.Count)")
foreach ($group in @($packages | Group-Object status | Sort-Object Name)) {
    $lines.Add("Status[$($group.Name)]=$($group.Count)")
}
foreach ($package in @($packages | Where-Object status -eq 'missing-import' | Sort-Object id)) {
    $lines.Add("KnownMissing=$($package.id)")
}
foreach ($package in @($packages | Where-Object status -eq 'imported-preset-pending-production-instance' | Sort-Object id)) {
    $lines.Add("KnownNoProductionInstance=$($package.id)")
}
$lines.Add('ClaimPolicy=Imported is not equivalent to production-used')
$lines.Add('Result=PASS')

[System.IO.File]::WriteAllLines($ReportPath, $lines, [System.Text.UTF8Encoding]::new($false))
Get-Content -LiteralPath $ReportPath -Encoding UTF8
