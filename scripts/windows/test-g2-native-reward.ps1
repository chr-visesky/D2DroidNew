[CmdletBinding()]
param(
    [string]$ProjectRoot = '',
    [string]$ReportPath = '',
    [string]$UnityInstallRoot = 'E:\Programs\Unity'
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
    $ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}

if ([string]::IsNullOrWhiteSpace($ReportPath)) {
    $ReportPath = Join-Path $ProjectRoot 'build\unity-reports\g2-native-reward-smoke.txt'
}

$smokeProject = Join-Path $ProjectRoot 'tests\native-smoke\D2NativeSmoke.csproj'
$d2Item = Join-Path $ProjectRoot 'Assets\D2droidNew\Plugins\Windows\x86_64\d2item.dll'
$d2Rules = Join-Path $ProjectRoot 'Assets\D2droidNew\Plugins\Windows\x86_64\d2rules.dll'
$androidD2Item = Join-Path $ProjectRoot 'Assets\D2droidNew\Plugins\Android\arm64-v8a\libd2item.so'
$androidD2Rules = Join-Path $ProjectRoot 'Assets\D2droidNew\Plugins\Android\arm64-v8a\libd2rules.so'

foreach ($requiredPath in @($smokeProject, $d2Item, $d2Rules, $androidD2Item, $androidD2Rules)) {
    if (-not (Test-Path -LiteralPath $requiredPath -PathType Leaf)) {
        throw "G2 native reward smoke input is missing: $requiredPath"
    }
}

$versionLine = Get-Content -LiteralPath (Join-Path $ProjectRoot 'ProjectSettings\ProjectVersion.txt') -Encoding UTF8 |
    Where-Object { $_ -like 'm_EditorVersion:*' } |
    Select-Object -First 1
$unityVersion = ($versionLine -split ':', 2)[1].Trim()
$readElf = Join-Path $UnityInstallRoot "$unityVersion\Editor\Data\PlaybackEngines\AndroidPlayer\NDK\toolchains\llvm\prebuilt\windows-x86_64\bin\llvm-readelf.exe"
if (-not (Test-Path -LiteralPath $readElf -PathType Leaf)) {
    throw "Unity Android NDK llvm-readelf is missing: $readElf"
}

function Assert-AndroidExports {
    param([string]$LibraryPath, [string[]]$ExpectedSymbols)

    $header = @(& $readElf --file-header $LibraryPath 2>&1)
    if ($LASTEXITCODE -ne 0 -or -not (($header -join "`n") -match 'Machine:\s+AArch64')) {
        throw "Android plugin is not a valid AArch64 ELF library: $LibraryPath"
    }
    $symbols = @(& $readElf --dyn-syms $LibraryPath 2>&1)
    if ($LASTEXITCODE -ne 0) {
        throw "Unable to inspect Android plugin exports: $LibraryPath"
    }
    $symbolText = $symbols -join "`n"
    foreach ($symbol in $ExpectedSymbols) {
        if ($symbolText -notmatch "\b$([Regex]::Escape($symbol))\b") {
            throw "Android plugin '$LibraryPath' does not export '$symbol'."
        }
    }
}

Assert-AndroidExports $androidD2Item @(
    'd2item_abi_version', 'd2item_create', 'd2item_roll', 'd2item_destroy'
)
Assert-AndroidExports $androidD2Rules @(
    'd2rules_abi_version', 'd2rules_create', 'd2rules_basic_attack_v1',
    'd2rules_elemental_cast_v1', 'd2rules_materialize_item_stats_v1', 'd2rules_destroy'
)

$output = @(& dotnet run --project $smokeProject --no-restore -- $d2Item $d2Rules 2>&1)
$exitCode = $LASTEXITCODE
if ($exitCode -ne 0) {
    $output | ForEach-Object { Write-Output $_ }
    throw "G2 native reward smoke failed with exit code $exitCode"
}

$jsonLine = @($output | Where-Object { -not [string]::IsNullOrWhiteSpace([string]$_) } | Select-Object -Last 1)
if ($jsonLine.Count -ne 1) {
    throw 'G2 native reward smoke did not return a JSON result.'
}

try {
    $result = ([string]$jsonLine[0]) | ConvertFrom-Json
}
catch {
    throw "G2 native reward smoke returned invalid JSON: $($jsonLine[0])"
}

if ($result.status -ne 'PASS' -or
    [int]$result.d2item_abi -ne 2 -or
    [int]$result.d2rules_abi -ne 1 -or
    $result.reward.tc -ne 'Act 1 Equip A' -or
    [string]::IsNullOrWhiteSpace([string]$result.reward.code) -or
    [uint64]$result.reward.item_seed -eq 0) {
    throw "G2 native reward smoke returned an invalid contract result: $($jsonLine[0])"
}

$lines = @(
    'D2roidNew G2 native reward smoke'
    'Result=PASS'
    "D2ItemAbi=$($result.d2item_abi)"
    "D2RulesAbi=$($result.d2rules_abi)"
    "TreasureClass=$($result.reward.tc)"
    "ItemCode=$($result.reward.code)"
    "Quality=$($result.reward.quality)"
    "ItemSeed=$($result.reward.item_seed)"
    'AndroidArchitecture=AArch64'
    'AndroidD2ItemExports=PASS'
    'AndroidD2RulesExports=PASS'
    "RawJson=$($jsonLine[0])"
)

New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ReportPath) | Out-Null
[System.IO.File]::WriteAllLines($ReportPath, $lines, [System.Text.UTF8Encoding]::new($false))
Get-Content -LiteralPath $ReportPath -Encoding UTF8
