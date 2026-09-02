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
    $ReportPath = Join-Path $ProjectRoot 'build\unity-reports\g2-completion-audit.txt'
}

function Get-NewestWriteTime {
    param([string[]]$RelativeRoots)

    $items = foreach ($relativeRoot in $RelativeRoots) {
        $absoluteRoot = Join-Path $ProjectRoot $relativeRoot
        if (Test-Path -LiteralPath $absoluteRoot -PathType Container) {
            Get-ChildItem -LiteralPath $absoluteRoot -Recurse -File -ErrorAction SilentlyContinue |
                Where-Object { $_.Extension -ne '.meta' }
        }
        elseif (Test-Path -LiteralPath $absoluteRoot -PathType Leaf) {
            Get-Item -LiteralPath $absoluteRoot
        }
    }
    $latest = @($items | Sort-Object LastWriteTime -Descending | Select-Object -First 1)
    if ($latest.Count -eq 0) { return [datetime]::MinValue }
    return $latest[0].LastWriteTime
}

function Test-TextReportPass {
    param([string]$RelativePath)
    $absolutePath = Join-Path $ProjectRoot $RelativePath
    if (-not (Test-Path -LiteralPath $absolutePath)) { return $false }
    return (Get-Content -LiteralPath $absolutePath -Raw -Encoding UTF8) -match '(?m)^Result=PASS\s*$'
}

function Get-TextReportEvidence {
    param(
        [string]$RelativePath,
        [datetime]$FreshnessFloor
    )

    $absolutePath = Join-Path $ProjectRoot $RelativePath
    if (-not (Test-Path -LiteralPath $absolutePath -PathType Leaf)) { return 'MISSING' }
    $lastWrite = (Get-Item -LiteralPath $absolutePath).LastWriteTime
    $baseState = if (Test-TextReportPass $RelativePath) { 'PASS' } else { 'FAILED' }
    if ($lastWrite -lt $FreshnessFloor) { return "STALE_$baseState" }
    return $baseState
}

function Get-TestEvidence {
    param(
        [string]$RelativePath,
        [datetime]$FreshnessFloor
    )

    $absolutePath = Join-Path $ProjectRoot $RelativePath
    if (-not (Test-Path -LiteralPath $absolutePath)) {
        return [pscustomobject]@{ State='MISSING'; Passed=0; Failed=0; LastWrite=[datetime]::MinValue }
    }
    [xml]$result = Get-Content -LiteralPath $absolutePath -Raw -Encoding UTF8
    $testRun = $result.'test-run'
    $lastWrite = (Get-Item -LiteralPath $absolutePath).LastWriteTime
    $passed = [int]$testRun.passed
    $failed = [int]$testRun.failed
    $baseState = if ($failed -eq 0 -and $passed -gt 0 -and ([string]$testRun.result).StartsWith('Passed')) { 'PASS' } else { 'FAILED' }
    $state = if ($lastWrite -lt $FreshnessFloor) { "STALE_$baseState" } else { $baseState }
    return [pscustomobject]@{ State=$state; Passed=$passed; Failed=$failed; LastWrite=$lastWrite }
}

# Unity writes some ProjectSettings files again while a test or build process is
# shutting down.  A single timestamp floor for tests and the APK therefore
# creates an impossible cycle: running tests makes an existing APK stale, while
# building a new APK makes the already-passing tests stale.  Keep the evidence
# graph honest by separating the inputs each artifact actually proves.
$unityTestEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\Runtime',
    'Assets\D2droidNew\Editor\Build',
    'Assets\D2droidNew\Tests',
    'Assets\D2droidNew\Scenes',
    'Packages\manifest.json',
    'Packages\packages-lock.json'
)

$editMode = Get-TestEvidence 'build\unity-reports\g2-editmode-results.xml' $unityTestEvidenceFloor
$playMode = Get-TestEvidence 'build\unity-reports\g2-playmode-results.xml' $unityTestEvidenceFloor

$androidEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\AssetAdmission',
    'Assets\D2droidNew\G2',
    'Assets\D2droidNew\Lighting',
    'Assets\D2droidNew\Plugins',
    'Assets\D2droidNew\Runtime',
    'Assets\D2droidNew\Scenes',
    'Assets\D2droidNew\Editor\Build\G2Build.cs',
    'Packages\manifest.json',
    'Packages\packages-lock.json',
    'ProjectSettings',
    'build\unity-reports\g2-production-pipeline.txt',
    'build\unity-reports\g2-production-camp-binding.txt',
    'build\unity-reports\g2-camp-golden-look-promotion.txt'
)

$nativeRewardEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\Plugins\Windows\x86_64\d2item.dll',
    'Assets\D2droidNew\Plugins\Windows\x86_64\d2rules.dll',
    'Assets\D2droidNew\Plugins\Android\arm64-v8a\libd2item.so',
    'Assets\D2droidNew\Plugins\Android\arm64-v8a\libd2rules.so',
    'Assets\D2droidNew\Runtime\Native\D2ItemNative.cs',
    'Assets\D2droidNew\Runtime\Rift\RiftRunState.cs',
    'tests\native-smoke',
    'scripts\windows\test-g2-native-reward.ps1'
)
$nativeRewardGate = Get-TextReportEvidence 'build\unity-reports\g2-native-reward-smoke.txt' $nativeRewardEvidenceFloor

$campBlueprintEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\SceneGeneration\LayoutSpecs\G2RogueEncampmentLayoutV1.json',
    'scripts\windows\audit-g2-camp-blueprint.ps1'
)
$campBlueprintGate = Get-TextReportEvidence 'build\unity-reports\g2-camp-blueprint-audit.txt' $campBlueprintEvidenceFloor

$componentRoots = @(
    'Assets\Gaming Is Love\Makinom 2\DLL\ORKFramework3.dll',
    'Assets\CodeRespawn\DungeonArchitect\Scripts\Core\Dungeon\Dungeon.cs',
    'Assets\Feel\readme.txt',
    'Assets\Plugins\Demigiant\DOTweenPro\DOTweenAnimation.cs',
    'Assets\Procedural Worlds\Frameworks\Setup1\Gaia.pwcfg',
    'Assets\Procedural Worlds\GeNa\Scripts\GeNa.pwcfg'
)
$missingComponentRoots = @($componentRoots | Where-Object { -not (Test-Path -LiteralPath (Join-Path $ProjectRoot $_)) })
$componentGate = if ($missingComponentRoots.Count -eq 0 -and
    (Test-TextReportPass 'build\unity-reports\purchased-assets-production-coverage.txt')) { 'PASS' } else { 'FAILED' }

$hubEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\SceneGeneration\LayoutSpecs\G2RogueEncampmentLayoutV1.json',
    'Assets\D2droidNew\Editor\Build\G2GeNaPresetImporter.cs',
    'Assets\D2droidNew\Editor\Build\G2GeneratedHubPlayableBinder.cs'
)
$hubBindingState = Get-TextReportEvidence 'build\unity-reports\g2-production-camp-binding.txt' $hubEvidenceFloor
$hubPipelineState = Get-TextReportEvidence 'build\unity-reports\g2-production-pipeline.txt' $hubEvidenceFloor
$hubGate = if ($hubBindingState -eq 'PASS' -and $hubPipelineState -eq 'PASS') {
    'PASS'
} elseif ($hubBindingState.StartsWith('STALE_') -or $hubPipelineState.StartsWith('STALE_')) {
    'STALE'
} else {
    'FAILED'
}
$riftGate = if ((Test-TextReportPass 'build\unity-reports\g2-sgf-synty-component-smoke.txt') -and
    (Test-TextReportPass 'build\unity-reports\g2-sgf-synty-module-kit-audit.txt')) { 'PASS' } else { 'FAILED' }

$referenceImport = if (Test-TextReportPass 'build\unity-reports\g2-official-reference-import.txt') { 'PASS' } else { 'MISSING' }
$referenceAudit = if (Test-TextReportPass 'build\unity-reports\g2-official-reference-look-audit.txt') { 'PASS' } else { 'MISSING' }
$apvEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\SceneGeneration\LayoutSpecs\G2RogueEncampmentLayoutV1.json',
    'Assets\D2droidNew\Editor\Build\G2GeNaPresetImporter.cs',
    'Assets\D2droidNew\Editor\Build\G2GoldenLookAPV.cs',
    'build\unity-reports\g2-production-camp-binding.txt'
)
$apvBake = Get-TextReportEvidence 'build\unity-reports\g2-camp-apv-bake.txt' $apvEvidenceFloor
$goldenAbEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\SceneGeneration\LayoutSpecs\G2RogueEncampmentLayoutV1.json',
    'Assets\D2droidNew\Editor\Build\G2GeNaPresetImporter.cs',
    'Assets\D2droidNew\Editor\Build\G2GoldenLookAB.cs',
    'build\unity-reports\g2-production-camp-binding.txt',
    'build\unity-reports\g2-camp-apv-bake.txt'
)
$goldenABReport = Get-TextReportEvidence 'build\unity-reports\g2-camp-golden-look-ab.txt' $goldenAbEvidenceFloor
$goldenPromotionEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\SceneGeneration\LayoutSpecs\G2RogueEncampmentLayoutV1.json',
    'Assets\D2droidNew\Editor\Build\G2GeNaPresetImporter.cs',
    'Assets\D2droidNew\Editor\Build\G2GoldenLookAB.cs',
    'Assets\D2droidNew\Scenes\G2RogueCamp.unity',
    'build\unity-reports\g2-production-camp-binding.txt',
    'build\unity-reports\g2-camp-apv-bake.txt',
    'build\unity-reports\g2-camp-golden-look-ab.txt'
)
$goldenPromotion = Get-TextReportEvidence 'build\unity-reports\g2-camp-golden-look-promotion.txt' $goldenPromotionEvidenceFloor
$goldenPath = Join-Path $ProjectRoot 'docs\evidence\G2_CAMP_GOLDEN_LOOK_AB_2026-09-01.md'
$goldenText = if (Test-Path -LiteralPath $goldenPath) { Get-Content -LiteralPath $goldenPath -Raw -Encoding UTF8 } else { '' }
$goldenDocEvidenceFloor = Get-NewestWriteTime @(
    'Assets\D2droidNew\Scenes\G2RogueCamp.unity',
    'build\unity-reports\g2-camp-golden-look-promotion.txt'
)
$goldenTextFresh = (Test-Path -LiteralPath $goldenPath) -and
    (Get-Item -LiteralPath $goldenPath).LastWriteTime -ge $goldenDocEvidenceFloor
$goldenGate = if ($referenceImport -eq 'PASS' -and $referenceAudit -eq 'PASS' -and
    $apvBake -eq 'PASS' -and $goldenABReport -eq 'PASS' -and $goldenPromotion -eq 'PASS' -and
    $goldenTextFresh -and
    $goldenText -match '(?m)^B=PASS\s*$' -and $goldenText -match '(?m)^Result=PASS\s*$') {
    'PASS'
} elseif ($apvBake.StartsWith('STALE_') -or $goldenABReport.StartsWith('STALE_') -or
    $goldenPromotion.StartsWith('STALE_') -or (-not $goldenTextFresh -and -not [string]::IsNullOrWhiteSpace($goldenText))) {
    'STALE'
} elseif ($goldenText -match 'B=BLOCKED_REFERENCE_NOT_IMPORTED') {
    'BLOCKED_REFERENCE_NOT_IMPORTED'
} else {
    'MISSING'
}

$latestApk = Get-ChildItem -LiteralPath (Join-Path $ProjectRoot 'build') -Recurse -File -Filter '*.apk' -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1
$androidGate = if ($null -eq $latestApk) {
    'MISSING'
} elseif ($latestApk.LastWriteTime -lt $androidEvidenceFloor) {
    'STALE'
} else {
    'PASS'
}

$requiredStates = @($componentGate, $hubGate, $riftGate, $campBlueprintGate, $nativeRewardGate, $editMode.State, $playMode.State,
    $referenceImport, $referenceAudit, $apvBake, $goldenABReport, $goldenPromotion, $goldenGate, $androidGate)
$overall = if (@($requiredStates | Where-Object { $_ -ne 'PASS' }).Count -eq 0) { 'PASS' } else { 'INCOMPLETE' }

$lines = [System.Collections.Generic.List[string]]::new()
$lines.Add('D2roidNew G2 completion audit')
$lines.Add("UnityTestEvidenceFreshnessFloor=$($unityTestEvidenceFloor.ToString('o'))")
$lines.Add("AndroidEvidenceFreshnessFloor=$($androidEvidenceFloor.ToString('o'))")
$lines.Add("ComponentGate=$componentGate")
$lines.Add("HubGaiaGeNaProduction=$hubGate FreshnessFloor=$($hubEvidenceFloor.ToString('o')) Binding=$hubBindingState Pipeline=$hubPipelineState")
$lines.Add("RiftDungeonArchitect=$riftGate")
$lines.Add("CampBlueprintContract=$campBlueprintGate FreshnessFloor=$($campBlueprintEvidenceFloor.ToString('o'))")
$lines.Add("NativeRulesRewardRoll=$nativeRewardGate FreshnessFloor=$($nativeRewardEvidenceFloor.ToString('o'))")
$lines.Add("EditMode=$($editMode.State) Passed=$($editMode.Passed) Failed=$($editMode.Failed) LastWrite=$($editMode.LastWrite.ToString('o'))")
$lines.Add("PlayMode=$($playMode.State) Passed=$($playMode.Passed) Failed=$($playMode.Failed) LastWrite=$($playMode.LastWrite.ToString('o'))")
$lines.Add("OfficialGoldenReferenceImport=$referenceImport")
$lines.Add("OfficialGoldenReferenceAudit=$referenceAudit")
$lines.Add("CampAPVBake=$apvBake FreshnessFloor=$($apvEvidenceFloor.ToString('o'))")
$lines.Add("CampGoldenABReport=$goldenABReport FreshnessFloor=$($goldenAbEvidenceFloor.ToString('o'))")
$lines.Add("CampGoldenPromotion=$goldenPromotion FreshnessFloor=$($goldenPromotionEvidenceFloor.ToString('o'))")
$lines.Add("CampGoldenAB=$goldenGate")
$lines.Add("AndroidArm64IL2CPP=$androidGate")
if ($null -ne $latestApk) {
    $lines.Add("LatestApk=$($latestApk.FullName)")
}
foreach ($missing in $missingComponentRoots) {
    $lines.Add("MissingComponentRoot=$missing")
}
$lines.Add("Overall=$overall")

New-Item -ItemType Directory -Force -Path (Split-Path -Parent $ReportPath) | Out-Null
[System.IO.File]::WriteAllLines($ReportPath, $lines, [System.Text.UTF8Encoding]::new($false))
Get-Content -LiteralPath $ReportPath -Encoding UTF8

if ($overall -ne 'PASS') {
    exit 2
}
