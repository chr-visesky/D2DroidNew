[CmdletBinding()]
param()

$ErrorActionPreference = "Stop"

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$cliPath = Join-Path $projectRoot "build\unity-tools\unity-cli-1.0.0-beta.6\app\unity.exe"

if (-not (Test-Path -LiteralPath $cliPath -PathType Leaf)) {
    throw "Project-local Unity CLI was not found at: $cliPath"
}

& $cliPath mcp --project-path $projectRoot
exit $LASTEXITCODE
