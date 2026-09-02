[CmdletBinding()]
param(
    [string]$WorkspaceRoot,
    [string]$Proxy,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($WorkspaceRoot)) {
    $WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}

$lockPath = Join-Path $WorkspaceRoot 'Native\libd2\upstream.lock.json'
$lock = Get-Content -LiteralPath $lockPath -Raw -Encoding UTF8 | ConvertFrom-Json
$libd2Root = Join-Path $WorkspaceRoot ($lock.source.Replace('/', '\'))
$rulesRoot = Join-Path $WorkspaceRoot 'Native\libd2\rules-kernel'
$invokeZig = Join-Path $PSScriptRoot 'invoke-project-zig.ps1'

$actualCommit = (& git -C $libd2Root -c "safe.directory=$($libd2Root.Replace('\', '/'))" rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $actualCommit -ne $lock.commit) {
    throw "libd2 commit mismatch: expected $($lock.commit), got $actualCommit"
}

Push-Location $rulesRoot
try {
    if (-not $SkipTests) {
        & $invokeZig -WorkspaceRoot $WorkspaceRoot -Proxy $Proxy -ZigArgs @('build', 'test', '--summary', 'all')
        if ($LASTEXITCODE -ne 0) {
            throw "d2rules host Golden tests failed with exit code $LASTEXITCODE"
        }
    }

    & $invokeZig -WorkspaceRoot $WorkspaceRoot -Proxy $Proxy -ZigArgs @('build', '-Doptimize=ReleaseFast')
    if ($LASTEXITCODE -ne 0) {
        throw "d2rules Windows build failed with exit code $LASTEXITCODE"
    }
}
finally {
    Pop-Location
}

$builtDll = Join-Path $rulesRoot 'zig-out\bin\d2rules.dll'
if (-not (Test-Path -LiteralPath $builtDll)) {
    throw "Expected rules plugin was not produced: $builtDll"
}

$pluginRoot = Join-Path $WorkspaceRoot 'Assets\D2droidNew\Plugins\Windows\x86_64'
New-Item -ItemType Directory -Path $pluginRoot -Force | Out-Null
$rulesPlugin = Join-Path $pluginRoot 'd2rules.dll'
Copy-Item -LiteralPath $builtDll -Destination $rulesPlugin -Force

$itemPlugin = Join-Path $pluginRoot 'd2item.dll'
if (-not (Test-Path -LiteralPath $itemPlugin)) {
    throw "The pinned d2item plugin must be built before the P4 managed host probe: $itemPlugin"
}

$smokeProject = Join-Path $WorkspaceRoot 'tests\native-smoke\D2NativeSmoke.csproj'
$dotnetHome = Join-Path $WorkspaceRoot 'tools\work\dotnet-home'
$nugetPackages = Join-Path $WorkspaceRoot 'tools\work\nuget\packages'
$localAppData = Join-Path $WorkspaceRoot 'tools\work\appdata'
$nugetConfig = Join-Path $WorkspaceRoot 'tools\nuget-offline.config'
New-Item -ItemType Directory -Path $dotnetHome, $nugetPackages, $localAppData -Force | Out-Null
$previousDotnetHome = $env:DOTNET_CLI_HOME
$previousNugetPackages = $env:NUGET_PACKAGES
$previousAppData = $env:APPDATA
$previousTelemetry = $env:DOTNET_CLI_TELEMETRY_OPTOUT
$previousFirstTime = $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE
try {
    $env:DOTNET_CLI_HOME = $dotnetHome
    $env:NUGET_PACKAGES = $nugetPackages
    $env:APPDATA = $localAppData
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    & dotnet restore $smokeProject --configfile $nugetConfig
    if ($LASTEXITCODE -ne 0) {
        throw "Native smoke restore failed with exit code $LASTEXITCODE"
    }
    & dotnet run --project $smokeProject --configuration Release --no-restore -- $itemPlugin $rulesPlugin
    if ($LASTEXITCODE -ne 0) {
        throw "Managed d2rules Golden probe failed with exit code $LASTEXITCODE"
    }
}
finally {
    $env:DOTNET_CLI_HOME = $previousDotnetHome
    $env:NUGET_PACKAGES = $previousNugetPackages
    $env:APPDATA = $previousAppData
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = $previousTelemetry
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = $previousFirstTime
}

$artifactHash = (Get-FileHash -LiteralPath $rulesPlugin -Algorithm SHA256).Hash.ToLowerInvariant()
$artifactLength = (Get-Item -LiteralPath $rulesPlugin).Length
$manifestRoot = Join-Path $WorkspaceRoot 'build\native-g1.5\rules\windows'
New-Item -ItemType Directory -Path $manifestRoot -Force | Out-Null
$manifestPath = Join-Path $manifestRoot 'manifest.json'
$manifest = [ordered]@{
    gate = 'G1.5-P4-WINDOWS'
    source = $lock.name
    source_commit = $actualCommit
    zig_version = '0.16.0'
    target = 'x86_64-windows'
    abi = 'd2rules-v1'
    artifact = 'Assets/D2droidNew/Plugins/Windows/x86_64/d2rules.dll'
    bytes = $artifactLength
    sha256 = $artifactHash
    native_golden = if ($SkipTests) { 'SKIPPED' } else { 'PASS' }
    managed_host_golden = 'PASS'
    unity_editmode_golden = 'RUN_SEPARATELY_WITH_UNITY_G1_TEST'
} | ConvertTo-Json
Set-Content -LiteralPath $manifestPath -Value $manifest -Encoding UTF8

Write-Output $manifestPath
Write-Output $rulesPlugin
Write-Output $artifactHash
