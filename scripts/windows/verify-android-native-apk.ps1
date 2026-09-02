[CmdletBinding()]
param(
    [string]$WorkspaceRoot,
    [string]$UnityInstallRoot = 'E:\Programs\Unity',
    [string]$ApkPath
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($WorkspaceRoot)) {
    $WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}
if ([string]::IsNullOrWhiteSpace($ApkPath)) {
    $ApkPath = Join-Path $WorkspaceRoot 'build\unity-artifacts\android\D2droidNew-G1.apk'
}
$ApkPath = (Resolve-Path $ApkPath).Path

$unityVersionLine = Get-Content -LiteralPath (Join-Path $WorkspaceRoot 'ProjectSettings\ProjectVersion.txt') -Encoding UTF8 |
    Where-Object { $_ -like 'm_EditorVersion:*' } |
    Select-Object -First 1
$unityVersion = ($unityVersionLine -split ':', 2)[1].Trim()
$readElf = Join-Path $UnityInstallRoot "$unityVersion\Editor\Data\PlaybackEngines\AndroidPlayer\NDK\toolchains\llvm\prebuilt\windows-x86_64\bin\llvm-readelf.exe"

Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::OpenRead($ApkPath)
$extractRoot = Join-Path $WorkspaceRoot 'build\native-g1.5\android\apk'
$extractPath = Join-Path $extractRoot 'libd2item.so'
$rulesExtractPath = Join-Path $extractRoot 'libd2rules.so'
New-Item -ItemType Directory -Path (Split-Path $extractPath -Parent) -Force | Out-Null
try {
    $nativeEntries = @($zip.Entries | Where-Object { $_.FullName -like 'lib/*' })
    $abiDirectories = @($nativeEntries | ForEach-Object { ($_.FullName -split '/')[1] } | Sort-Object -Unique)
    if ($abiDirectories.Count -ne 1 -or $abiDirectories[0] -ne 'arm64-v8a') {
        throw "APK contains unexpected native ABI directories: $($abiDirectories -join ', ')"
    }

    $entry = $zip.GetEntry('lib/arm64-v8a/libd2item.so')
    if ($null -eq $entry) {
        throw 'APK is missing lib/arm64-v8a/libd2item.so'
    }
    if ($null -eq $zip.GetEntry('lib/arm64-v8a/libil2cpp.so')) {
        throw 'APK is missing lib/arm64-v8a/libil2cpp.so'
    }
    $rulesEntry = $zip.GetEntry('lib/arm64-v8a/libd2rules.so')
    if ($null -eq $rulesEntry) {
        throw 'APK is missing lib/arm64-v8a/libd2rules.so'
    }

    $input = $entry.Open()
    $output = [System.IO.File]::Create($extractPath)
    try {
        $input.CopyTo($output)
    }
    finally {
        $output.Dispose()
        $input.Dispose()
    }
    $entryBytes = $entry.Length
    $entryCompressedBytes = $entry.CompressedLength

    $rulesInput = $rulesEntry.Open()
    $rulesOutput = [System.IO.File]::Create($rulesExtractPath)
    try {
        $rulesInput.CopyTo($rulesOutput)
    }
    finally {
        $rulesOutput.Dispose()
        $rulesInput.Dispose()
    }
    $rulesEntryBytes = $rulesEntry.Length
    $rulesEntryCompressedBytes = $rulesEntry.CompressedLength
}
finally {
    $zip.Dispose()
}

$elfReport = (& $readElf -h -d --dyn-syms $extractPath) -join "`n"
if ($LASTEXITCODE -ne 0) {
    throw "llvm-readelf failed for packaged libd2item.so"
}
foreach ($requiredPattern in @('Class:\s+ELF64', 'Type:\s+DYN', 'Machine:\s+AArch64', 'SONAME.*libd2item\.so', 'd2item_abi_version')) {
    if ($elfReport -notmatch $requiredPattern) {
        throw "Packaged libd2item.so failed ELF check: $requiredPattern"
    }
}
if ($elfReport -match '\(NEEDED\)') {
    throw 'Packaged libd2item.so has an unexpected DT_NEEDED dependency.'
}

$rulesElfReport = (& $readElf -h -d --dyn-syms $rulesExtractPath) -join "`n"
if ($LASTEXITCODE -ne 0) {
    throw 'llvm-readelf failed for packaged libd2rules.so'
}
foreach ($requiredPattern in @('Class:\s+ELF64', 'Type:\s+DYN', 'Machine:\s+AArch64', 'SONAME.*libd2rules\.so', 'd2rules_abi_version', 'd2rules_elemental_cast_v1', 'd2rules_basic_attack_v1')) {
    if ($rulesElfReport -notmatch $requiredPattern) {
        throw "Packaged libd2rules.so failed ELF check: $requiredPattern"
    }
}
if ($rulesElfReport -match '\(NEEDED\)') {
    throw 'Packaged libd2rules.so has an unexpected DT_NEEDED dependency.'
}

$il2cppRoot = Join-Path $WorkspaceRoot 'Library\Bee\Android\Prj\IL2CPP'
$bindingFile = Get-ChildItem -LiteralPath $il2cppRoot -Recurse -Filter 'D2droidNew.Runtime.cpp' -File |
    Where-Object { Select-String -LiteralPath $_.FullName -Pattern 'd2item_abi_version' -Quiet } |
    Select-Object -First 1
if ($null -eq $bindingFile) {
    throw 'Generated IL2CPP output does not contain the d2item_abi_version P/Invoke binding.'
}
$bindingText = Get-Content -LiteralPath $bindingFile.FullName -Raw -Encoding UTF8
foreach ($binding in @('d2rules_abi_version', 'd2rules_materialize_item_stats_v1', 'd2rules_elemental_cast_v1', 'd2rules_basic_attack_v1')) {
    if ($bindingText -notmatch [regex]::Escape($binding)) {
        throw "Generated IL2CPP output does not contain the $binding P/Invoke binding."
    }
}

$sourceLibrary = Join-Path $WorkspaceRoot 'Assets\D2droidNew\Plugins\Android\arm64-v8a\libd2item.so'
$packagedHash = (Get-FileHash -LiteralPath $extractPath -Algorithm SHA256).Hash.ToLowerInvariant()
$sourceHash = (Get-FileHash -LiteralPath $sourceLibrary -Algorithm SHA256).Hash.ToLowerInvariant()
$rulesSourceLibrary = Join-Path $WorkspaceRoot 'Assets\D2droidNew\Plugins\Android\arm64-v8a\libd2rules.so'
$rulesPackagedHash = (Get-FileHash -LiteralPath $rulesExtractPath -Algorithm SHA256).Hash.ToLowerInvariant()
$rulesSourceHash = (Get-FileHash -LiteralPath $rulesSourceLibrary -Algorithm SHA256).Hash.ToLowerInvariant()
$verification = [ordered]@{
    gate = 'G1.5-P3-P4-PACKAGING'
    apk = 'build/unity-artifacts/android/D2droidNew-G1.apk'
    apk_bytes = (Get-Item -LiteralPath $ApkPath).Length
    apk_sha256 = (Get-FileHash -LiteralPath $ApkPath -Algorithm SHA256).Hash.ToLowerInvariant()
    native_entry = 'lib/arm64-v8a/libd2item.so'
    native_entry_bytes = $entryBytes
    native_entry_compressed_bytes = $entryCompressedBytes
    native_entry_sha256 = $packagedHash
    source_plugin_sha256 = $sourceHash
    unity_strip_observed = ($packagedHash -ne $sourceHash)
    abi_directories = $abiDirectories
    elf_class = 'ELF64'
    elf_machine = 'AArch64'
    soname = 'libd2item.so'
    exported_probe = 'd2item_abi_version'
    rules_native_entry = 'lib/arm64-v8a/libd2rules.so'
    rules_native_entry_bytes = $rulesEntryBytes
    rules_native_entry_compressed_bytes = $rulesEntryCompressedBytes
    rules_native_entry_sha256 = $rulesPackagedHash
    rules_source_plugin_sha256 = $rulesSourceHash
    rules_unity_strip_observed = ($rulesPackagedHash -ne $rulesSourceHash)
    rules_soname = 'libd2rules.so'
    rules_exports = @('d2rules_abi_version', 'd2rules_materialize_item_stats_v1', 'd2rules_elemental_cast_v1', 'd2rules_basic_attack_v1')
    il2cpp_binding = 'PASS'
    device_runtime_probe = 'PENDING_NO_ONLINE_DEVICE'
} | ConvertTo-Json

$verificationPath = Join-Path $WorkspaceRoot 'build\native-g1.5\android\apk-verification.json'
Set-Content -LiteralPath $verificationPath -Value $verification -Encoding UTF8
Write-Output $verificationPath
Write-Output $verification
