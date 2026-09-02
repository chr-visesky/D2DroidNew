[CmdletBinding()]
param(
    [string]$ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
)

$ErrorActionPreference = 'Stop'
$sourcePath = Join-Path $ProjectRoot 'Assets\CodeRespawn\DungeonArchitect\Scripts\Core\Frameworks\Navigation\DungeonRuntimeNavigation.cs'
if (-not (Test-Path -LiteralPath $sourcePath)) {
    throw "Dungeon Architect navigation source is missing: $sourcePath"
}

$source = Get-Content -LiteralPath $sourcePath -Raw -Encoding UTF8
$patched = "[SerializeField]`r`n        DungeonNavMeshSourceType meshSourceType = DungeonNavMeshSourceType.MeshData;"
if ($source.Contains($patched)) {
    Write-Output "Dungeon Architect navigation compatibility patch already applied."
    exit 0
}

$original = '        DungeonNavMeshSourceType meshSourceType = DungeonNavMeshSourceType.MeshData;'
if (-not $source.Contains($original)) {
    throw 'Dungeon Architect navigation source changed; refusing an unverified patch.'
}

$source = $source.Replace($original, "        [SerializeField]`r`n$original")
[IO.File]::WriteAllText($sourcePath, $source, [Text.UTF8Encoding]::new($false))
Write-Output "Applied serialized source-mode compatibility patch: $sourcePath"
