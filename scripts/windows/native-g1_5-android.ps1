[CmdletBinding()]
param(
    [string]$WorkspaceRoot,
    [string]$UnityInstallRoot = 'E:\Programs\Unity',
    [string]$Proxy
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
$unityVersionLine = Get-Content -LiteralPath (Join-Path $WorkspaceRoot 'ProjectSettings\ProjectVersion.txt') -Encoding UTF8 |
    Where-Object { $_ -like 'm_EditorVersion:*' } |
    Select-Object -First 1
$unityVersion = ($unityVersionLine -split ':', 2)[1].Trim()

$actualCommit = (& git -C $libd2Root -c "safe.directory=$($libd2Root -replace '\\', '/')" rev-parse HEAD).Trim()
if ($LASTEXITCODE -ne 0 -or $actualCommit -ne $lock.commit) {
    throw "libd2 commit mismatch: expected $($lock.commit), got $actualCommit"
}

Push-Location $itemRoot
try {
    & $invokeZig -WorkspaceRoot $WorkspaceRoot -Proxy $Proxy -ZigArgs @(
        'build',
        '-Dtarget=aarch64-linux-android',
        '-Doptimize=ReleaseFast',
        '-Dcli=false'
    )
    if ($LASTEXITCODE -ne 0) {
        throw "libd2 item Android arm64 build failed with exit code $LASTEXITCODE"
    }
}
finally {
    Pop-Location
}

$builtLibrary = Join-Path $itemRoot 'zig-out\lib\libd2item.so'
if (-not (Test-Path -LiteralPath $builtLibrary)) {
    throw "Expected Android native plugin was not produced: $builtLibrary"
}

$readElf = Join-Path $UnityInstallRoot "$unityVersion\Editor\Data\PlaybackEngines\AndroidPlayer\NDK\toolchains\llvm\prebuilt\windows-x86_64\bin\llvm-readelf.exe"
if (-not (Test-Path -LiteralPath $readElf)) {
    throw "Unity Android NDK readelf is unavailable: $readElf"
}

$elfHeader = (& $readElf -h -d $builtLibrary) -join "`n"
if ($LASTEXITCODE -ne 0 -or $elfHeader -notmatch 'Machine:\s+AArch64' -or $elfHeader -notmatch 'Type:\s+DYN') {
    throw "Android plugin is not an AArch64 shared object."
}
if ($elfHeader -match '\(NEEDED\)') {
    throw "Android plugin unexpectedly depends on another shared library."
}

$pluginRoot = Join-Path $WorkspaceRoot 'Assets\D2droidNew\Plugins\Android\arm64-v8a'
New-Item -ItemType Directory -Path $pluginRoot -Force | Out-Null
$pluginLibrary = Join-Path $pluginRoot 'libd2item.so'
Copy-Item -LiteralPath $builtLibrary -Destination $pluginLibrary -Force

$artifactHash = (Get-FileHash -LiteralPath $pluginLibrary -Algorithm SHA256).Hash.ToLowerInvariant()
$artifactLength = (Get-Item -LiteralPath $pluginLibrary).Length
$manifestRoot = Join-Path $WorkspaceRoot 'build\native-g1.5\android'
New-Item -ItemType Directory -Path $manifestRoot -Force | Out-Null
$manifestPath = Join-Path $manifestRoot 'manifest.json'
$manifest = [ordered]@{
    gate = 'G1.5-P3'
    source = $lock.name
    source_commit = $actualCommit
    zig_version = '0.16.0'
    target = 'aarch64-linux-android'
    elf_class = 'ELF64'
    elf_machine = 'AArch64'
    dynamic_dependencies = 0
    abi = 'd2item-v2'
    artifact = 'Assets/D2droidNew/Plugins/Android/arm64-v8a/libd2item.so'
    bytes = $artifactLength
    sha256 = $artifactHash
    apk_packaging = 'RUN_UNITY_ANDROID_BUILD'
    device_runtime_probe = 'PENDING_DEVICE'
} | ConvertTo-Json
Set-Content -LiteralPath $manifestPath -Value $manifest -Encoding UTF8

Write-Output $manifestPath
Write-Output $pluginLibrary
Write-Output $artifactHash
