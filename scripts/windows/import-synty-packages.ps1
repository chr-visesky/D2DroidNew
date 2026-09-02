[CmdletBinding()]
param(
    [string]$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path,
    [string]$LockPath = "Packages\synty-packages.lock.json",
    [string]$ReportName = "synty-import"
)

$ErrorActionPreference = "Stop"

$resolvedLockPath = if ([System.IO.Path]::IsPathRooted($LockPath)) {
    $LockPath
}
else {
    Join-Path $ProjectRoot $LockPath
}
$lock = Get-Content -LiteralPath $resolvedLockPath -Raw -Encoding UTF8 | ConvertFrom-Json
$stageRoot = Join-Path $ProjectRoot ("build\" + $ReportName)
$reportPath = Join-Path $ProjectRoot ("build\reports\" + $ReportName + ".json")
$reportDirectory = Split-Path -Parent $reportPath

New-Item -ItemType Directory -Path $stageRoot -Force | Out-Null
New-Item -ItemType Directory -Path $reportDirectory -Force | Out-Null

$packageReports = @()

foreach ($package in @($lock.packages | Where-Object { $_.status -notlike "catalog-only*" })) {
    $packagePath = Join-Path $ProjectRoot $package.file
    if (-not (Test-Path -LiteralPath $packagePath -PathType Leaf)) {
        throw "Missing local Unity package: $packagePath"
    }

    $actualHash = (Get-FileHash -LiteralPath $packagePath -Algorithm SHA256).Hash.ToLowerInvariant()
    if ($actualHash -ne $package.sha256) {
        throw "SHA256 mismatch for $($package.file): expected $($package.sha256), got $actualHash"
    }

    $packageStage = Join-Path $stageRoot $package.id
    if (-not (Test-Path -LiteralPath $packageStage -PathType Container)) {
        New-Item -ItemType Directory -Path $packageStage -Force | Out-Null
        & tar.exe -xf $packagePath -C $packageStage
        if ($LASTEXITCODE -ne 0) {
            throw "Could not extract $($package.file)"
        }
    }

    $imported = 0
    $replaced = 0
    $folderAssets = 0
    $records = @(Get-ChildItem -LiteralPath $packageStage -Directory | Where-Object {
        Test-Path -LiteralPath (Join-Path $_.FullName "pathname") -PathType Leaf
    })

    foreach ($record in $records) {
        $rawPath = Get-Content -LiteralPath (Join-Path $record.FullName "pathname") -Raw -Encoding UTF8
        # Some Synty exports append a line-feed plus a literal "00" marker.
        # Unity uses only the first pathname line; preserving the marker would
        # create an invalid Windows destination path.
        $assetPath = (($rawPath -split '[\r\n]+', 2)[0]).Trim([char]0).Trim()
        if (-not $assetPath.StartsWith("Assets/", [System.StringComparison]::Ordinal)) {
            throw "Package path is outside Assets: $assetPath"
        }

        $relativePath = $assetPath.Replace('/', [System.IO.Path]::DirectorySeparatorChar)
        $destination = [System.IO.Path]::GetFullPath((Join-Path $ProjectRoot $relativePath))
        $assetsRoot = [System.IO.Path]::GetFullPath((Join-Path $ProjectRoot "Assets"))
        if (-not $destination.StartsWith($assetsRoot + [System.IO.Path]::DirectorySeparatorChar, [System.StringComparison]::OrdinalIgnoreCase)) {
            throw "Resolved package path is outside project Assets: $destination"
        }

        $sourceAsset = Join-Path $record.FullName "asset"
        $sourceMeta = Join-Path $record.FullName "asset.meta"
        if (-not (Test-Path -LiteralPath $sourceMeta -PathType Leaf)) {
            throw "Missing meta file for package asset: $assetPath"
        }

        if (Test-Path -LiteralPath $sourceAsset -PathType Leaf) {
            $destinationDirectory = Split-Path -Parent $destination
            New-Item -ItemType Directory -Path $destinationDirectory -Force | Out-Null
            $shouldCopyAsset = $true
            if (Test-Path -LiteralPath $destination -PathType Leaf) {
                $sourceHash = (Get-FileHash -LiteralPath $sourceAsset -Algorithm SHA256).Hash
                $destinationHash = (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash
                if ($sourceHash -eq $destinationHash) {
                    $shouldCopyAsset = $false
                }
                else {
                    $replaced++
                }
            }
            if ($shouldCopyAsset) {
                Copy-Item -LiteralPath $sourceAsset -Destination $destination -Force
            }
        }
        else {
            New-Item -ItemType Directory -Path $destination -Force | Out-Null
            $folderAssets++
        }

        Copy-Item -LiteralPath $sourceMeta -Destination ($destination + ".meta") -Force
        $imported++
    }

    $packageReports += [pscustomobject]@{
        id = $package.id
        version = $package.version
        importedRecords = $imported
        replacedRecords = $replaced
        folderAssets = $folderAssets
        sha256 = $actualHash
    }
}

$report = [pscustomobject]@{
    schemaVersion = 1
    generatedAtUtc = [DateTime]::UtcNow.ToString("o")
    projectRoot = $ProjectRoot
    packages = $packageReports
}

$report | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $reportPath -Encoding UTF8
$packageReports | Format-Table -AutoSize
Write-Host "Import report: $reportPath"
