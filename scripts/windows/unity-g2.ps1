[CmdletBinding()]
param(
    [ValidateSet('Status', 'AuditPurchasedAssets', 'AuditCompletion', 'AuditCampBlueprint', 'TestNativeReward', 'ImportComponents', 'ImportDungeonArchitectSamples', 'ImportSceneTooling', 'AuditOfficialReferenceAccess', 'DownloadOfficialReference', 'ImportOfficialReference', 'ConfigureGaiaPipeline', 'AuditSceneToolingApi', 'AuditSceneToolingLook', 'AuditHubToolchainLook', 'AuditHubMagentaSources', 'CaptureSyntyVendorOverview', 'AuditGameplayCapabilities', 'AuditSnapGridFlowKit', 'ConfigureSnapGridFlow', 'SmokeSnapGridFlow', 'MigrateRiftSnapGridFlow', 'ImportEpicToonUrpUpgrade', 'PrepareAssetAdmission', 'AuditAssetMaterials', 'BuildSyntyCatalog', 'BuildGeNaPresets', 'BuildConceptRolePresets', 'SmokeSceneTooling', 'SmokeGaiaBiome', 'SmokeGeNaMapBuilder', 'SmokeHubToolchain', 'SmokeConceptHub', 'VerifyComponents', 'Configure', 'ConfigureGoldenAPV', 'CaptureGoldenAB', 'PromoteGoldenLook', 'TestEditMode', 'TestPlayMode', 'CaptureEvidence', 'BuildAndroid')]
    [string]$Action = 'Status',
    [string]$UnityInstallRoot = 'E:\Programs\Unity',
    [string]$Proxy = 'http://127.0.0.1:20808'
)

$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$versionLine = Get-Content -LiteralPath (Join-Path $projectRoot 'ProjectSettings\ProjectVersion.txt') -Encoding UTF8 |
    Where-Object { $_ -like 'm_EditorVersion:*' } |
    Select-Object -First 1
$unityVersion = ($versionLine -split ':', 2)[1].Trim()
$unityExe = Join-Path $UnityInstallRoot "$unityVersion\Editor\Unity.exe"
$logRoot = Join-Path $projectRoot 'build\unity-logs'
$reportRoot = Join-Path $projectRoot 'build\unity-reports'
$cacheRoot = Join-Path $projectRoot 'build\unity-upm-cache'
New-Item -ItemType Directory -Force -Path $logRoot, $reportRoot, $cacheRoot | Out-Null

$env:HTTP_PROXY = $Proxy
$env:HTTPS_PROXY = $Proxy
$env:UPM_NPM_CACHE_PATH = Join-Path $cacheRoot 'npm'
$env:UPM_CACHE_PATH = Join-Path $cacheRoot 'packages'

$localComponents = @(
    [pscustomobject]@{
        Name = 'ORK Framework 3'
        Package = 'local_assets\packages\framework\ork\RPG Editor ORK Framework 3 2025 v3.24.0.unitypackage'
        Evidence = 'Assets\Gaming Is Love\Makinom 2\DLL\ORKFramework3.dll'
    },
    [pscustomobject]@{
        Name = 'Dungeon Architect'
        Package = 'local_assets\packages\framework\dungeon-architect\Dungeon Architect 1.23.0 u6000.3.19.unitypackage'
        Evidence = 'Assets\CodeRespawn\DungeonArchitect\Scripts\Core\Dungeon\Dungeon.cs'
    },
    [pscustomobject]@{
        Name = 'FEEL'
        Package = 'local_assets\packages\framework\presentation\feel\Feel v6.0.unitypackage'
        Evidence = 'Assets\Feel\readme.txt'
    },
    [pscustomobject]@{
        Name = 'DOTween Pro'
        Package = 'local_assets\packages\framework\presentation\dotween-pro\DOTween Pro 1.0.430.unitypackage'
        Evidence = 'Assets\Plugins\Demigiant\DOTweenPro\DOTweenAnimation.cs'
    }
)

$sceneToolingPackages = @(
    [pscustomobject]@{
        Name = 'Gaia Pro VS 4.2.5'
        Package = 'download\Gaia Pro VS - Terrain Trees Grass Water for Unity 6 v4.2.5.unitypackage'
        Evidence = 'Assets\Procedural Worlds\Frameworks\Setup1\Gaia.pwcfg'
    },
    [pscustomobject]@{
        Name = 'GeNa Pro 3.5.11'
        Package = 'download\GeNa Pro - Level Designer Villages Roads Rivers for Unity 6 3.5.11.unitypackage'
        Evidence = 'Assets\Procedural Worlds\GeNa\Scripts\GeNa.pwcfg'
    }
)

$gaiaContentPackages = @(
    [pscustomobject]@{
        Name = 'Gaia Asset Samples'
        Package = 'Assets\Procedural Worlds\Packages - Cache\Gaia\Asset Samples.unitypackage'
        Evidence = 'Assets\Procedural Worlds\Packages - Install\Asset Samples\Procedural Worlds\Prefabs\PW_Stone_01.prefab'
    },
    [pscustomobject]@{
        Name = 'Gaia Core'
        Package = 'Assets\Procedural Worlds\Packages - Cache\Gaia\Gaia.unitypackage'
        Evidence = 'Assets\Procedural Worlds\Packages - Install\Gaia\Scripts\Core\Utils\GaiaDirectories.cs'
    },
    [pscustomobject]@{
        Name = 'Gaia Pro Assets and Biomes'
        Package = 'Assets\Procedural Worlds\Packages - Cache\Gaia Pro\Gaia Pro Assets and Biomes.unitypackage'
        Evidence = 'Assets\Procedural Worlds\Packages - Install\Gaia Pro Assets and Biomes\Biomes'
    },
    [pscustomobject]@{
        Name = 'Gaia Stamps'
        Package = 'Assets\Procedural Worlds\Packages - Cache\Gaia\Stamps.unitypackage'
        Evidence = 'Assets\Procedural Worlds\Packages - Install\Stamps\Hills\2k Hills 5.exr'
    },
    [pscustomobject]@{
        Name = 'Gaia Sky and Lighting Presets'
        Package = 'Assets\Procedural Worlds\Packages - Cache\Gaia\Sky & Lighting Presets.unitypackage'
        Evidence = 'Assets\Procedural Worlds\Packages - Install\Sky & Lighting Presets\Presets\URP\Day Preset URP DirectionalLight.prefab'
    },
    [pscustomobject]@{
        Name = 'Gaia Synty Configuration Samples'
        Package = 'Assets\Procedural Worlds\Packages - Cache\Gaia\Asset Samples - Synty Studios.unitypackage'
        Evidence = 'Assets\Procedural Worlds\Packages - Install\Asset Samples - Synty Studios\Biome\Spawners\Synty Farm Spawner.asset'
    }
)

function Invoke-UnityBatch {
    param(
        [Parameter(Mandatory = $true)][string[]]$Arguments,
        [Parameter(Mandatory = $true)][string]$LogName
    )

    if (-not (Test-Path -LiteralPath $unityExe)) {
        throw "Pinned Unity Editor is not installed: $unityExe"
    }

    $logPath = Join-Path $logRoot $LogName
    $allArguments = @(
        '-batchmode',
        '-projectPath', $projectRoot,
        '-accept-apiupdate',
        '-logFile', $logPath
    ) + $Arguments
    $process = Start-Process -FilePath $unityExe -ArgumentList $allArguments -PassThru -WindowStyle Hidden
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) {
        Get-Content -LiteralPath $logPath -Tail 200 -Encoding UTF8
        throw "Unity G2 action failed with code $($process.ExitCode). Log: $logPath"
    }
    Write-Output $logPath
}

switch ($Action) {
    'Status' {
        [pscustomobject]@{ Name = 'Unity'; PackagePresent = $true; Imported = Test-Path -LiteralPath $unityExe }
        foreach ($component in $localComponents) {
            [pscustomobject]@{
                Name = $component.Name
                PackagePresent = Test-Path -LiteralPath (Join-Path $projectRoot $component.Package)
                Imported = Test-Path -LiteralPath (Join-Path $projectRoot $component.Evidence)
            }
        }
    }
    'AuditPurchasedAssets' {
        & (Join-Path $PSScriptRoot 'verify-purchased-assets-production-coverage.ps1') `
            -ProjectRoot $projectRoot `
            -ReportPath (Join-Path $reportRoot 'purchased-assets-production-coverage.txt')
    }
    'AuditCompletion' {
        & (Join-Path $PSScriptRoot 'audit-g2-completion.ps1') `
            -ProjectRoot $projectRoot `
            -ReportPath (Join-Path $reportRoot 'g2-completion-audit.txt')
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    'AuditCampBlueprint' {
        & (Join-Path $PSScriptRoot 'audit-g2-camp-blueprint.ps1') `
            -ProjectRoot $projectRoot `
            -ReportPath (Join-Path $reportRoot 'g2-camp-blueprint-audit.txt')
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    'TestNativeReward' {
        & (Join-Path $PSScriptRoot 'test-g2-native-reward.ps1') `
            -ProjectRoot $projectRoot `
            -ReportPath (Join-Path $reportRoot 'g2-native-reward-smoke.txt') `
            -UnityInstallRoot $UnityInstallRoot
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }
    'ImportComponents' {
        foreach ($component in $localComponents) {
            $packagePath = Join-Path $projectRoot $component.Package
            $evidencePath = Join-Path $projectRoot $component.Evidence
            if (-not (Test-Path -LiteralPath $packagePath)) {
                throw "Pinned component package is missing: $($component.Name) at $packagePath"
            }
            if (-not (Test-Path -LiteralPath $evidencePath)) {
                $logSlug = ($component.Name.ToLowerInvariant() -replace '[^a-z0-9]+', '-').Trim('-')
                Invoke-UnityBatch -Arguments @('-quit', '-importPackage', ('"' + $packagePath + '"')) -LogName "g2-import-$logSlug.log"
            }
        }
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2ComponentSetup.VerifyProductionComponents') -LogName 'g2-verify-components.log'
    }
    'ImportDungeonArchitectSamples' {
        $dungeonArchitect = $localComponents | Where-Object { $_.Name -eq 'Dungeon Architect' } | Select-Object -First 1
        $packagePath = Join-Path $projectRoot $dungeonArchitect.Package
        if (-not (Test-Path -LiteralPath $packagePath)) {
            throw "Pinned Dungeon Architect package is missing: $packagePath"
        }
        Invoke-UnityBatch -Arguments @('-quit', '-importPackage', ('"' + $packagePath + '"')) -LogName 'g2-import-dungeon-architect-complete.log'
        $sampleEvidence = Join-Path $projectRoot 'Assets\CodeRespawn\DungeonArchitect_Samples\DemoBuilder_SnapGridFlow_Simple\SGFGraph.asset'
        if (-not (Test-Path -LiteralPath $sampleEvidence)) {
            throw "Dungeon Architect SnapGridFlow sample assets were not imported: $sampleEvidence"
        }
    }
    'ImportSceneTooling' {
        foreach ($component in $sceneToolingPackages) {
            $packagePath = Join-Path $projectRoot $component.Package
            $evidencePath = Join-Path $projectRoot $component.Evidence
            if (-not (Test-Path -LiteralPath $packagePath)) {
                throw "Pinned scene tooling package is missing: $($component.Name) at $packagePath"
            }
            if (-not (Test-Path -LiteralPath $evidencePath)) {
                $logSlug = ($component.Name.ToLowerInvariant() -replace '[^a-z0-9]+', '-').Trim('-')
                Invoke-UnityBatch -Arguments @('-quit', '-importPackage', ('"' + $packagePath + '"')) -LogName "g2-import-$logSlug.log"
            }
        }
        foreach ($component in $gaiaContentPackages) {
            $packagePath = Join-Path $projectRoot $component.Package
            $evidencePath = Join-Path $projectRoot $component.Evidence
            if (-not (Test-Path -LiteralPath $packagePath)) {
                throw "Gaia content package is missing: $($component.Name) at $packagePath"
            }
            if (-not (Test-Path -LiteralPath $evidencePath)) {
                $logSlug = ($component.Name.ToLowerInvariant() -replace '[^a-z0-9]+', '-').Trim('-')
                Invoke-UnityBatch -Arguments @('-quit', '-importPackage', ('"' + $packagePath + '"')) -LogName "g2-import-$logSlug.log"
            }
        }
    }
    'AuditOfficialReferenceAccess' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2OfficialGoldenReferenceImporter.AuditAssetStoreAccess') -LogName 'g2-official-reference-access.log'
    }
    'DownloadOfficialReference' {
        Invoke-UnityBatch -Arguments @('-executeMethod', 'D2droidNew.Editor.Build.G2OfficialGoldenReferenceImporter.AcquireOfficialPackage') -LogName 'g2-official-reference-download.log'
    }
    'ImportOfficialReference' {
        & (Join-Path $PSScriptRoot 'import-official-fantasy-kingdom-reference.ps1') `
            -ProjectRoot $projectRoot `
            -UnityInstallRoot $UnityInstallRoot `
            -ReportPath (Join-Path $reportRoot 'g2-official-reference-import.txt')
    }
    'ConfigureGaiaPipeline' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.ConfigureGaiaForActivePipeline') -LogName 'g2-gaia-pipeline.log'
    }
    'AuditSceneToolingApi' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2SceneToolingSmoke.AuditApi') -LogName 'g2-scene-tooling-api-audit.log'
    }
    'AuditSceneToolingLook' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.AuditSmokeLook') -LogName 'g2-scene-tooling-look-audit.log'
    }
    'AuditHubToolchainLook' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.AuditHubToolchainLook') -LogName 'g2-hub-toolchain-look-audit.log'
    }
    'AuditHubMagentaSources' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.AuditHubMagentaSources') -LogName 'g2-hub-magenta-source-audit.log'
    }
    'CaptureSyntyVendorOverview' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.CaptureVendorOverview') -LogName 'g2-synty-vendor-overview.log'
    }
    'AuditGameplayCapabilities' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GameplayCapabilityAudit.Audit') -LogName 'g2-gameplay-capability-audit.log'
    }
    'AuditSnapGridFlowKit' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2SnapGridFlowPipeline.AuditSyntyModuleKit') -LogName 'g2-sgf-synty-module-kit-audit.log'
    }
    'ConfigureSnapGridFlow' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2SnapGridFlowPipeline.ConfigureSyntySnapGridFlow') -LogName 'g2-sgf-synty-configure.log'
    }
    'SmokeSnapGridFlow' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2SnapGridFlowPipeline.SmokeSyntySnapGridFlow') -LogName 'g2-sgf-synty-smoke.log'
    }
    'MigrateRiftSnapGridFlow' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2SnapGridFlowSceneMigrator.ConfigureRiftScene') -LogName 'g2-rift-snapgridflow-scene-migration.log'
    }
    'PrepareAssetAdmission' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2AssetAdmissionPipeline.PrepareActiveAssets') -LogName 'g2-asset-admission.log'
    }
    'ImportEpicToonUrpUpgrade' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2AssetAdmissionPipeline.ImportEpicToonFxUrpUpgrade') -LogName 'g2-etfx-urp-upgrade.log'
    }
    'AuditAssetMaterials' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2AssetMaterialAudit.AuditAll') -LogName 'g2-asset-material-audit.log'
    }
    'BuildSyntyCatalog' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2SyntyPrefabCatalogImporter.BuildCatalog') -LogName 'g2-synty-catalog.log'
    }
    'BuildGeNaPresets' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.BuildControlledPresets') -LogName 'g2-gena-presets.log'
    }
    'BuildConceptRolePresets' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.BuildConceptRolePresetsOnly') -LogName 'g2-gena-concept-role-presets.log'
    }
    'SmokeSceneTooling' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.RunCompatibilitySmoke') -LogName 'g2-scene-tooling-smoke.log'
    }
    'SmokeGaiaBiome' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.RunGaiaBiomeSmoke') -LogName 'g2-gaia-biome-smoke.log'
    }
    'SmokeGeNaMapBuilder' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.RunMapBuilderSmoke') -LogName 'g2-gena-map-builder-smoke.log'
    }
    'SmokeHubToolchain' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.RunHubToolchainSmoke') -LogName 'g2-hub-toolchain-smoke.log'
    }
    'SmokeConceptHub' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GeNaPresetImporter.RunConceptHubSmoke') -LogName 'g2-concept-hub-smoke.log'
    }
    'VerifyComponents' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2ComponentSetup.VerifyProductionComponents') -LogName 'g2-verify-components.log'
    }
    'Configure' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2ProductionPipeline.Prepare') -LogName 'g2-configure.log'
    }
    'ConfigureGoldenAPV' {
        # The APV adapter exits Unity itself after the asynchronous Unity GPU bake
        # has produced and verified serialized probe data; do not pass -quit here.
        Invoke-UnityBatch -Arguments @('-executeMethod', 'D2droidNew.Editor.Build.G2GoldenLookAPV.ConfigureAndBake') -LogName 'g2-golden-apv-bake.log'
    }
    'CaptureGoldenAB' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GoldenLookAB.Capture') -LogName 'g2-golden-ab.log'
    }
    'PromoteGoldenLook' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2GoldenLookAB.PromotePassingB') -LogName 'g2-golden-promotion.log'
    }
    'TestEditMode' {
        Invoke-UnityBatch -Arguments @('-runTests', '-testPlatform', 'EditMode', '-testResults', (Join-Path $reportRoot 'g2-editmode-results.xml')) -LogName 'g2-editmode.log'
    }
    'TestPlayMode' {
        Invoke-UnityBatch -Arguments @('-runTests', '-testPlatform', 'PlayMode', '-testResults', (Join-Path $reportRoot 'g2-playmode-results.xml')) -LogName 'g2-playmode.log'
    }
    'CaptureEvidence' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2EvidenceCapture.Capture') -LogName 'g2-evidence.log'
    }
    'BuildAndroid' {
        Invoke-UnityBatch -Arguments @('-quit', '-executeMethod', 'D2droidNew.Editor.Build.G2Build.BuildAndroid') -LogName 'g2-android-build.log'
    }
}
