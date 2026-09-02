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
$libd2Root = Join-Path $WorkspaceRoot ($lock.source -replace '/', '\')
$itemRoot = Join-Path $libd2Root 'packages\item'
$invokeZig = Join-Path $PSScriptRoot 'invoke-project-zig.ps1'

$actualCommit = (& git -C $libd2Root -c "safe.directory=$($libd2Root -replace '\\', '/')" rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0) {
    throw "Unable to read the pinned libd2 checkout at $libd2Root"
}
if ($actualCommit -ne $lock.commit) {
    throw "libd2 commit mismatch: expected $($lock.commit), got $actualCommit"
}

Push-Location $itemRoot
try {
    if (-not $SkipTests) {
        & $invokeZig -WorkspaceRoot $WorkspaceRoot -Proxy $Proxy -ZigArgs @('build', 'test')
        if ($LASTEXITCODE -ne 0) {
            throw "libd2 item tests failed with exit code $LASTEXITCODE"
        }
    }

    & $invokeZig -WorkspaceRoot $WorkspaceRoot -Proxy $Proxy -ZigArgs @('build', '-Doptimize=ReleaseFast', '-Dcli=false')
    if ($LASTEXITCODE -ne 0) {
        throw "libd2 item Windows build failed with exit code $LASTEXITCODE"
    }
}
finally {
    Pop-Location
}

$builtDll = Join-Path $itemRoot 'zig-out\bin\d2item.dll'
if (-not (Test-Path -LiteralPath $builtDll)) {
    throw "Expected native plugin was not produced: $builtDll"
}

$pluginRoot = Join-Path $WorkspaceRoot 'Assets\D2droidNew\Plugins\Windows\x86_64'
New-Item -ItemType Directory -Path $pluginRoot -Force | Out-Null
$pluginDll = Join-Path $pluginRoot 'd2item.dll'
Copy-Item -LiteralPath $builtDll -Destination $pluginDll -Force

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
    & dotnet run --project $smokeProject --configuration Release --no-restore -- $pluginDll
    if ($LASTEXITCODE -ne 0) {
        throw "Managed-to-native smoke probe failed with exit code $LASTEXITCODE"
    }
}
finally {
    $env:DOTNET_CLI_HOME = $previousDotnetHome
    $env:NUGET_PACKAGES = $previousNugetPackages
    $env:APPDATA = $previousAppData
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = $previousTelemetry
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = $previousFirstTime
}

$artifactHash = (Get-FileHash -LiteralPath $pluginDll -Algorithm SHA256).Hash.ToLowerInvariant()
$artifactLength = (Get-Item -LiteralPath $pluginDll).Length
$manifestRoot = Join-Path $WorkspaceRoot 'build\native-g1.5\windows'
New-Item -ItemType Directory -Path $manifestRoot -Force | Out-Null
$manifestPath = Join-Path $manifestRoot 'manifest.json'
$manifest = [ordered]@{
    gate = 'G1.5-P1'
    source = $lock.name
    source_commit = $actualCommit
    zig_version = '0.16.0'
    target = 'x86_64-windows'
    abi = 'd2item-v2'
    artifact = 'Assets/D2droidNew/Plugins/Windows/x86_64/d2item.dll'
    bytes = $artifactLength
    sha256 = $artifactHash
    upstream_tests = if ($SkipTests) { 'SKIPPED' } else { 'PASS' }
    managed_host_probe = 'PASS'
    unity_editmode_probe = 'RUN_SEPARATELY_WITH_UNITY_G1_TEST'
} | ConvertTo-Json
Set-Content -LiteralPath $manifestPath -Value $manifest -Encoding UTF8

Write-Output $manifestPath
Write-Output $pluginDll
Write-Output $artifactHash
