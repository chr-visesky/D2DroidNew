[CmdletBinding()]
param(
    [string]$WorkspaceRoot,
    [string]$Proxy,
    [Parameter(ValueFromRemainingArguments = $true)]
    [string[]]$ZigArgs
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($WorkspaceRoot)) {
    $WorkspaceRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}

$zigExe = & (Join-Path $PSScriptRoot 'ensure-zig.ps1') -WorkspaceRoot $WorkspaceRoot -Proxy $Proxy
$globalCache = Join-Path $WorkspaceRoot 'tools\work\zig-cache\global'
New-Item -ItemType Directory -Path $globalCache -Force | Out-Null

$previousGlobalCache = $env:ZIG_GLOBAL_CACHE_DIR
try {
    $env:ZIG_GLOBAL_CACHE_DIR = $globalCache
    & $zigExe @ZigArgs
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}
finally {
    $env:ZIG_GLOBAL_CACHE_DIR = $previousGlobalCache
}
