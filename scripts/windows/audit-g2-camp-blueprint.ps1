[CmdletBinding()]
param(
    [string]$ProjectRoot = '',
    [string]$ReportPath = ''
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ProjectRoot)) {
    $ProjectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
}
if ([string]::IsNullOrWhiteSpace($ReportPath)) {
    $ReportPath = Join-Path $ProjectRoot 'build\unity-reports\g2-camp-blueprint-audit.txt'
}

$blueprintPath = Join-Path $ProjectRoot 'Assets\D2droidNew\SceneGeneration\LayoutSpecs\G2RogueEncampmentLayoutV1.json'
if (-not (Test-Path -LiteralPath $blueprintPath -PathType Leaf)) {
    throw "G2 camp Blueprint is missing: $blueprintPath"
}
$layout = Get-Content -LiteralPath $blueprintPath -Raw -Encoding UTF8 | ConvertFrom-Json

function Assert-Contract {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) { throw $Message }
}

function Get-OneById {
    param([object[]]$Values, [string]$Id, [string]$Kind)
    $matches = @($Values | Where-Object { $_.id -eq $Id })
    Assert-Contract ($matches.Count -eq 1) "Expected exactly one $Kind '$Id'; found $($matches.Count)."
    return $matches[0]
}

function World-Distance {
    param([object[]]$First, [object[]]$Second)
    $dx = ([double]$First[0] - [double]$Second[0]) * [double]$layout.coordinateSystem.worldWidthMeters * 0.5
    $dz = ([double]$First[1] - [double]$Second[1]) * [double]$layout.coordinateSystem.worldDepthMeters * 0.5
    return [Math]::Sqrt($dx * $dx + $dz * $dz)
}

Assert-Contract ([int]$layout.schemaVersion -eq 1) 'Unsupported G2 camp Blueprint schema.'
Assert-Contract ($layout.generationPolicy.hubMode -eq 'editor-generated-fixed') 'The Hub must be generated once and fixed.'
Assert-Contract (-not [bool]$layout.generationPolicy.regenerateHubAtRuntime) 'The fixed Hub must not regenerate at runtime.'
Assert-Contract ($layout.generationPolicy.riftMode -eq 'runtime-random-seeded') 'Rifts must remain runtime-random and seeded.'
Assert-Contract (-not [bool]$layout.generatorOwnership.directPrefabPlacement) 'Direct Prefab placement is prohibited.'
Assert-Contract ($layout.generatorOwnership.terrainAndBiome -eq 'Gaia') 'Gaia must own terrain and biome.'
Assert-Contract ($layout.generatorOwnership.roadsFencesStructuresAndDressing -eq 'GeNa') 'GeNa must own Hub construction.'
Assert-Contract ($layout.generatorOwnership.riftInterior -eq 'DungeonArchitect') 'Dungeon Architect must own Rift interiors.'
Assert-Contract ([Math]::Abs([double]$layout.fixedCamera.pitchDegrees - 45.0) -lt 0.001) 'The gameplay camera must retain the fixed 45-degree pitch.'
Assert-Contract ($layout.fixedCamera.projection -eq 'perspective') 'The fixed 45-degree gameplay camera must use perspective projection.'

$sourceImage = Join-Path $ProjectRoot ([string]$layout.sourceImage -replace '/', '\')
Assert-Contract (Test-Path -LiteralPath $sourceImage -PathType Leaf) "The paired source concept is missing: $sourceImage"

$requiredZones = @(
    'central-plaza', 'shrine-quarter', 'tent-quarter',
    'forge-quarter', 'trader-quarter', 'guard-quarter'
)
foreach ($zoneId in $requiredZones) {
    $zone = Get-OneById @($layout.zones) $zoneId 'functional zone'
    Assert-Contract ($zone.generator -eq 'GeNaAreaSpawner') "Zone '$zoneId' is not assigned to GeNa."
    Assert-Contract ([int]$zone.minimumObjects -gt 0) "Zone '$zoneId' has no minimum content-density contract."
}

$campfire = Get-OneById @($layout.anchors) 'campfire' 'anchor'
$gate = Get-OneById @($layout.anchors) 'main-gate' 'anchor'
$ring = Get-OneById @($layout.splines) 'central-plaza-ring' 'spline'
$mainRoad = Get-OneById @($layout.splines) 'main-road' 'spline'
Assert-Contract ([bool]$ring.closed) 'The central plaza road must be a closed GeNa ring.'
Assert-Contract ($ring.generator -eq 'GeNaRoadExtension') 'The central plaza ring must be built by GeNa Road Extension.'
Assert-Contract ($mainRoad.generator -eq 'GeNaRoadExtension') 'The gate-to-plaza road must be built by GeNa Road Extension.'
Assert-Contract ((World-Distance @($mainRoad.points[0].x, $mainRoad.points[0].z) @($gate.position)) -lt 2.5) 'The main road no longer begins at the south gate.'
Assert-Contract ((World-Distance @($mainRoad.points[-1].x, $mainRoad.points[-1].z) @($campfire.position)) -gt 2.0) 'The main road must terminate at the plaza ring, not at the campfire.'

$branchIds = @('shrine-path', 'west-footpath', 'trader-footpath', 'forge-footpath', 'guard-footpath')
$branchStarts = @()
foreach ($branchId in $branchIds) {
    $branch = Get-OneById @($layout.splines) $branchId 'branch road'
    Assert-Contract ($branch.generator -eq 'GeNaRoadExtension') "Branch '$branchId' is not owned by GeNa Road Extension."
    $start = @([double]$branch.points[0].x, [double]$branch.points[0].z)
    Assert-Contract ((World-Distance $start @($campfire.position)) -gt 2.0) "Branch '$branchId' still starts at the campfire."
    $branchStarts += ('{0:F4},{1:F4}' -f $start[0], $start[1])
}
Assert-Contract (@($branchStarts | Sort-Object -Unique).Count -eq $branchIds.Count) 'Functional roads must leave the plaza ring from distinct points.'

$west = Get-OneById @($layout.splines) 'palisade-west' 'palisade spline'
$east = Get-OneById @($layout.splines) 'palisade-east' 'palisade spline'
Assert-Contract ($west.generator -eq 'GeNaSpawnerExtension' -and $east.generator -eq 'GeNaSpawnerExtension') 'Palisades must be generated by GeNa Spawner Extension.'
Assert-Contract ($west.presetRole -eq 'Palisade' -and $east.presetRole -eq 'Palisade') 'Palisades must use the controlled Palisade role preset.'
Assert-Contract ((World-Distance @($west.points[-1].x, $west.points[-1].z) @($east.points[0].x, $east.points[0].z)) -lt 0.01) 'The north palisade seam is open.'
$gateGapMeters = World-Distance @($west.points[0].x, $west.points[0].z) @($east.points[-1].x, $east.points[-1].z)
Assert-Contract ($gateGapMeters -ge 8.0 -and $gateGapMeters -le 13.0) "The south gate opening is outside the controlled range: $gateGapMeters m."

$directions = [System.Collections.Generic.HashSet[int]]::new()
foreach ($palisade in @($west, $east)) {
    for ($index = 1; $index -lt $palisade.points.Count; $index++) {
        $dx = ([double]$palisade.points[$index].x - [double]$palisade.points[$index - 1].x) * [double]$layout.coordinateSystem.worldWidthMeters
        $dz = ([double]$palisade.points[$index].z - [double]$palisade.points[$index - 1].z) * [double]$layout.coordinateSystem.worldDepthMeters
        $angleBucket = [int][Math]::Round(([Math]::Atan2($dz, $dx) * 180.0 / [Math]::PI) / 15.0)
        [void]$directions.Add($angleBucket)
    }
}
Assert-Contract ($directions.Count -ge 6) 'The palisade Blueprint has regressed into mostly horizontal fence strips.'

$lines = @(
    'D2roidNew G2 camp Blueprint audit'
    'Result=PASS'
    "LayoutId=$($layout.layoutId)"
    "FunctionalZones=$($requiredZones.Count)"
    "DistinctPlazaBranchStarts=$(@($branchStarts | Sort-Object -Unique).Count)"
    'BranchesStartingAtCampfire=0'
    "PalisadeDirectionBuckets=$($directions.Count)"
    "SouthGateGapMeters=$($gateGapMeters.ToString('F2'))"
    'HubOwner=Gaia+GeNa'
    'RiftOwner=DungeonArchitect'
    'DirectPrefabPlacement=False'
)

New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ReportPath) | Out-Null
[System.IO.File]::WriteAllLines($ReportPath, $lines, [System.Text.UTF8Encoding]::new($false))
Get-Content -LiteralPath $ReportPath -Encoding UTF8
