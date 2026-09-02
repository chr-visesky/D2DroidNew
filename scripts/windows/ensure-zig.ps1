[CmdletBinding()]
param(
    [string]$WorkspaceRoot,
    [string]$Proxy
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($WorkspaceRoot)) {
    $WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}

$lockPath = Join-Path $WorkspaceRoot 'tools\zig-toolchain.lock.json'
$lock = Get-Content -LiteralPath $lockPath -Raw -Encoding UTF8 | ConvertFrom-Json
$workRoot = Join-Path $WorkspaceRoot 'tools\work'
$downloadRoot = Join-Path $workRoot 'downloads'
$installRoot = Join-Path $WorkspaceRoot ($lock.install_root -replace '/', '\')
$zigExe = Join-Path $installRoot 'zig.exe'
$archivePath = Join-Path $downloadRoot (Split-Path $lock.source -Leaf)

if (Test-Path -LiteralPath $zigExe) {
    $actualVersion = (& $zigExe version).Trim()
    if ($actualVersion -ne $lock.version) {
        throw "Project-local Zig version mismatch: expected $($lock.version), got $actualVersion at $zigExe"
    }

    Write-Output $zigExe
    exit 0
}

if (Test-Path -LiteralPath $installRoot) {
    throw "Incomplete project-local Zig directory exists: $installRoot"
}

New-Item -ItemType Directory -Path $downloadRoot -Force | Out-Null

if (-not (Test-Path -LiteralPath $archivePath)) {
    $downloadArgs = @{
        Uri = $lock.source
        OutFile = $archivePath
    }
    if (-not [string]::IsNullOrWhiteSpace($Proxy)) {
        $downloadArgs.Proxy = $Proxy
    }
    Invoke-WebRequest @downloadArgs
}

$actualHash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant()
if ($actualHash -ne $lock.sha256.ToLowerInvariant()) {
    throw "Zig archive SHA-256 mismatch: expected $($lock.sha256), got $actualHash"
}

New-Item -ItemType Directory -Path (Split-Path $installRoot -Parent) -Force | Out-Null
Expand-Archive -LiteralPath $archivePath -DestinationPath (Split-Path $installRoot -Parent)

if (-not (Test-Path -LiteralPath $zigExe)) {
    throw "Zig extraction completed without the expected executable: $zigExe"
}

$installedVersion = (& $zigExe version).Trim()
if ($installedVersion -ne $lock.version) {
    throw "Installed Zig version mismatch: expected $($lock.version), got $installedVersion"
}

Write-Output $zigExe
