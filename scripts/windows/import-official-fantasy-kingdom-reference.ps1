[CmdletBinding()]
param(
    [string]$ProjectRoot = '',
    [string]$UnityInstallRoot = 'E:\Programs\Unity',
    [string]$PackagePath = '',
    [string]$ReferenceProjectPath = '',
    [string]$ReportPath = ''
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
    $ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}

if ([string]::IsNullOrWhiteSpace($ReferenceProjectPath)) {
    $ReferenceProjectPath = Join-Path $ProjectRoot 'local\official-references\FantasyKingdomUnity6URP'
}
if ([string]::IsNullOrWhiteSpace($ReportPath)) {
    $ReportPath = Join-Path $ProjectRoot 'build\unity-reports\g2-official-reference-import.txt'
}

$allowedReferenceRoot = [System.IO.Path]::GetFullPath(
    (Join-Path $ProjectRoot 'local\official-references'))
$resolvedReferenceProject = [System.IO.Path]::GetFullPath($ReferenceProjectPath)
if (-not $resolvedReferenceProject.StartsWith(
        $allowedReferenceRoot + [System.IO.Path]::DirectorySeparatorChar,
        [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "Reference project must remain under $allowedReferenceRoot"
}

if ([string]::IsNullOrWhiteSpace($PackagePath)) {
    $acquisitionReport = Join-Path $ProjectRoot 'build\unity-reports\g2-official-reference-acquisition.txt'
    if (-not (Test-Path -LiteralPath $acquisitionReport)) {
        throw "Official reference acquisition report is missing: $acquisitionReport"
    }
    $values = @{}
    foreach ($line in Get-Content -LiteralPath $acquisitionReport -Encoding UTF8) {
        if ($line -match '^([^=]+)=(.*)$') {
            $values[$matches[1]] = $matches[2]
        }
    }
    if ($values['Status'] -ne 'DOWNLOADED') {
        throw "Official reference is not downloaded. Acquisition status: $($values['Status'])"
    }
    $PackagePath = $values['PackagePath']
}

$resolvedPackage = (Resolve-Path -LiteralPath $PackagePath).Path
if ([System.IO.Path]::GetExtension($resolvedPackage) -ne '.unitypackage') {
    throw "Expected a Unity Asset Store .unitypackage: $resolvedPackage"
}

$versionLine = Get-Content -LiteralPath (Join-Path $ProjectRoot 'ProjectSettings\ProjectVersion.txt') -Encoding UTF8 |
    Where-Object { $_ -like 'm_EditorVersion:*' } |
    Select-Object -First 1
$unityVersion = ($versionLine -split ':', 2)[1].Trim()
$unityExe = Join-Path $UnityInstallRoot "$unityVersion\Editor\Unity.exe"
if (-not (Test-Path -LiteralPath $unityExe)) {
    throw "Pinned Unity Editor is not installed: $unityExe"
}

$logRoot = Join-Path $ProjectRoot 'build\unity-logs'
New-Item -ItemType Directory -Force -Path $logRoot, (Split-Path -Parent $ReportPath), $allowedReferenceRoot | Out-Null

function Invoke-ReferenceUnity {
    param(
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$LogName
    )

    $logPath = Join-Path $logRoot $LogName
    $process = Start-Process -FilePath $unityExe -ArgumentList ($Arguments + @('-logFile', ('"' + $logPath + '"'))) -PassThru -WindowStyle Hidden
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) {
        if (Test-Path -LiteralPath $logPath) {
            Get-Content -LiteralPath $logPath -Tail 200 -Encoding UTF8
        }
        throw "Unity official reference action failed with code $($process.ExitCode). Log: $logPath"
    }
}

$projectVersionPath = Join-Path $resolvedReferenceProject 'ProjectSettings\ProjectVersion.txt'
if (-not (Test-Path -LiteralPath $projectVersionPath)) {
    Invoke-ReferenceUnity -Arguments @(
        '-batchmode',
        '-quit',
        '-createProject', ('"' + $resolvedReferenceProject + '"')
    ) -LogName 'g2-official-reference-create-project.log'
}

$referenceVersionLine = Get-Content -LiteralPath $projectVersionPath -Encoding UTF8 |
    Where-Object { $_ -like 'm_EditorVersion:*' } |
    Select-Object -First 1
$referenceUnityVersion = ($referenceVersionLine -split ':', 2)[1].Trim()
if ($referenceUnityVersion -ne $unityVersion) {
    throw "Reference project Unity version drift: expected $unityVersion, observed $referenceUnityVersion"
}

$packageHash = (Get-FileHash -LiteralPath $resolvedPackage -Algorithm SHA256).Hash.ToLowerInvariant()
$markerPath = Join-Path $resolvedReferenceProject '.d2droid-fantasy-kingdom-reference.sha256'
$alreadyImported = (Test-Path -LiteralPath $markerPath) -and
    ((Get-Content -LiteralPath $markerPath -Raw -Encoding UTF8).Trim() -eq $packageHash)

if (-not $alreadyImported) {
    Invoke-ReferenceUnity -Arguments @(
        '-batchmode',
        '-quit',
        '-accept-apiupdate',
        '-projectPath', ('"' + $resolvedReferenceProject + '"'),
        '-importPackage', ('"' + $resolvedPackage + '"')
    ) -LogName 'g2-official-reference-import-package.log'
    [System.IO.File]::WriteAllText($markerPath, $packageHash + [Environment]::NewLine, [System.Text.UTF8Encoding]::new($false))
}

$referenceAssets = Join-Path $resolvedReferenceProject 'Assets'
$sceneCount = @(Get-ChildItem -LiteralPath $referenceAssets -Recurse -File -Filter '*.unity' -ErrorAction SilentlyContinue).Count
$prefabCount = @(Get-ChildItem -LiteralPath $referenceAssets -Recurse -File -Filter '*.prefab' -ErrorAction SilentlyContinue).Count
$assetCount = @(Get-ChildItem -LiteralPath $referenceAssets -Recurse -File -Filter '*.asset' -ErrorAction SilentlyContinue).Count
$volumeCandidates = @(Get-ChildItem -LiteralPath $referenceAssets -Recurse -File -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -match '(?i)volume|post.?process' }).Count
$lightingCandidates = @(Get-ChildItem -LiteralPath $referenceAssets -Recurse -File -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -match '(?i)lighting|lightmap|probe|apv' }).Count
$urpCandidates = @(Get-ChildItem -LiteralPath $referenceAssets -Recurse -File -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -match '(?i)urp|renderer|render.?pipeline' }).Count

if ($sceneCount -eq 0 -or $assetCount -eq 0) {
    throw "Official reference import has no scene or serialized asset evidence. Scenes=$sceneCount Assets=$assetCount"
}

$lines = @(
    'Unity official Fantasy Kingdom isolated reference import',
    'ProductId=298128',
    'Version=1.0.1',
    "Unity=$unityVersion",
    "PackageSha256=$packageHash",
    "ReferenceProject=$resolvedReferenceProject",
    "Scenes=$sceneCount",
    "Prefabs=$prefabCount",
    "SerializedAssets=$assetCount",
    "VolumeCandidates=$volumeCandidates",
    "LightingOrAPVCandidates=$lightingCandidates",
    "URPOrRendererCandidates=$urpCandidates",
    'ProductionAssetsModified=false',
    'ProductionDependency=false',
    'ReferenceOnly=true',
    'Result=PASS'
)
[System.IO.File]::WriteAllLines($ReportPath, $lines, [System.Text.UTF8Encoding]::new($false))
Get-Content -LiteralPath $ReportPath -Encoding UTF8
