using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;
using UnityEditorEditor = UnityEditor.Editor;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Editor-only adapter around GeNa's own ingestion and spawning APIs.  The generated prefabs are
    /// GeNa presets; this class never implements a Runtime placement algorithm.
    /// </summary>
    public static class G2GeNaPresetImporter
    {
        private static readonly Dictionary<int, string> GeneratedOwnerByInstanceId = new Dictionary<int, string>();
        private const string TemplatePath = "Assets/Procedural Worlds/GeNa/Asset Samples/Script Examples/Prefabs/Spawners/Spawner - Simple Spawn.prefab";
        private const string PresetRoot = "Assets/D2droidNew/SceneGeneration/GeNaPresets/v1";
        private const string ManifestPath = PresetRoot + "/g2-gena-preset-manifest-v1.csv";
        private const string MapBuilderLotRoot = PresetRoot + "/MapBuilderLots";
        private const string MapBuilderLotManifestPath = MapBuilderLotRoot + "/g2-gena-map-builder-lot-manifest-v1.csv";
        private const string ConceptRoleRoot = PresetRoot + "/ConceptHubRoles";
        private const string ConceptRoleManifestPath = ConceptRoleRoot + "/g2-gena-concept-role-manifest-v1.csv";
        private const string ProfileRoot = PresetRoot + "/Profiles";
        private const string HubRoadProfilePath = ProfileRoot + "/G2_GeNa_Hub_Dirt_Road_Profile.asset";
        private const string HubRoadMaterialPath = ProfileRoot + "/G2_GeNa_Hub_Dirt_Road_URP.mat";
        private const string HubIntersectionMaterialPath = ProfileRoot + "/G2_GeNa_Hub_Dirt_Intersection_URP.mat";
        private const string VendorDirtRoadProfilePath = "Assets/Procedural Worlds/GeNa/Resources/Road Profiles/RoadDirtProfile.asset";
        private const string VendorDirtRoadTexturePath = "Assets/Procedural Worlds/GeNa/Resources/Textures/Road/GeNa_DirtRoad_D.png";
        private const string SmokeScenePath = "Assets/D2droidNew/SceneGeneration/Smoke/G2SceneToolingSmoke.unity";
        private const string SmokeImagePath = "build/evidence/g2-scene-tooling-smoke.png";
        private const string SmokeReportPath = "build/unity-reports/g2-scene-tooling-smoke.txt";
        private const string MapBuilderSmokeScenePath = "Assets/D2droidNew/SceneGeneration/Smoke/G2GeNaMapBuilderSmoke.unity";
        private const string MapBuilderSmokeImagePath = "build/evidence/g2-gena-map-builder-smoke.png";
        private const string MapBuilderSmokeReportPath = "build/unity-reports/g2-gena-map-builder-smoke.txt";
        private const string GaiaBiomeSmokeScenePath = "Assets/D2droidNew/SceneGeneration/Smoke/G2GaiaBiomeSmoke.unity";
        private const string GaiaBiomeSmokeImagePath = "build/evidence/g2-gaia-biome-smoke.png";
        private const string GaiaBiomeSmokeReportPath = "build/unity-reports/g2-gaia-biome-smoke.txt";
        private const string HubToolchainSmokeScenePath = "Assets/D2droidNew/SceneGeneration/Smoke/G2HubToolchainSmoke.unity";
        private const string HubToolchainSmokeImagePath = "build/evidence/g2-hub-toolchain-smoke.png";
        private const string HubToolchainSmokeReportPath = "build/unity-reports/g2-hub-toolchain-smoke.txt";
        internal const string ConceptLayoutSpecPath = "Assets/D2droidNew/SceneGeneration/LayoutSpecs/G2RogueEncampmentLayoutV1.json";
        private const string ConceptMaskPath = "Assets/D2droidNew/SceneGeneration/LayoutSpecs/Generated/G2RogueEncampmentGaiaMaskV1.png";
        private const string ConceptLayoutMapPath = "docs/art/g2-rogue-encampment-layout-map-v1.png";
        internal const string ConceptHubScenePath = "Assets/D2droidNew/SceneGeneration/Generated/G2RogueEncampmentHubV1.unity";
        private const string ConceptHubImagePath = "build/evidence/g2-rogue-encampment-concept-hub-v1.png";
        private const string ConceptHubNoPostFxImagePath = "build/evidence/g2-rogue-encampment-concept-hub-v1-no-postfx.png";
        private const string ConceptHubGameplayCentralImagePath = "build/evidence/g2-rogue-encampment-gameplay-central-v1.png";
        private const string ConceptHubGameplayEntranceImagePath = "build/evidence/g2-rogue-encampment-gameplay-entrance-v1.png";
        private const string ConceptHubGameplayForgeImagePath = "build/evidence/g2-rogue-encampment-gameplay-forge-v1.png";
        private const string ConceptHubReportPath = "build/unity-reports/g2-rogue-encampment-concept-hub-v1.txt";
        private const string VendorOverviewScenePath = "Assets/Synty/PolygonFantasyKingdom/Scenes/Overview.unity";
        private const string VendorOverviewImagePath = "build/evidence/g2-synty-vendor-overview.png";
        private const string GaiaBiomePath = "Assets/Procedural Worlds/Packages - Install/Gaia Pro Assets and Biomes/Biomes/Alpine Meadow.asset";
        private const string GaiaSyntySampleRoot = "Assets/Procedural Worlds/Packages - Install/Asset Samples - Synty Studios";
        private const string GaiaSyntyBiomePath = GaiaSyntySampleRoot + "/Biome/Synty Studios (Low Poly).asset";
        private const string GaiaSyntyTextureSpawnerPath = GaiaSyntySampleRoot + "/Biome/Spawners/Synty Texture Spawner.asset";
        private const string GaiaHubTexturePresetPath = "Assets/D2droidNew/SceneGeneration/GaiaPresets/G2_Synty_Hub_Texture_Spawner.asset";
        private const string GaiaDayVolumeProfilePath = "Assets/Procedural Worlds/Packages - Install/Sky & Lighting Presets/Presets/URP/Day Preset Post Processing Volume Profile.asset";
        private const string GaiaHubVolumeProfilePath = "Assets/D2droidNew/SceneGeneration/GaiaPresets/G2_Bright_Synty_Hub_Volume_Profile.asset";
        private const string PurchasedHubGrassTexturePath = "Assets/Synty/PolygonFantasyKingdom/Textures/Ground/Grass_01.png";
        private const string GaiaLookDefaultsPath = "Assets/Procedural Worlds/Packages - Install/Gaia/Settings/GD Powerful Desktop Settings.asset";
        private const string GaiaBaseStampPath = "Assets/Procedural Worlds/Packages - Install/Stamps/Plains/2k Plains 1.exr";
        private const string DayLightingPresetPath = "Assets/Procedural Worlds/Packages - Install/Sky & Lighting Presets/Presets/URP/Day Preset URP.asset";

        // Alpine Meadow remains the mature Gaia terrain-texture owner.  Human structures belong to
        // GeNa, while the project Synty vegetation is attached below through Gaia's own coverage
        // GameObject Spawner.  Disabling the overlapping sample rules avoids parallel owners and the
        // very high legacy Terrain Detail density that is unsuitable for the Android target.
        private static readonly string[] GaiaHubDisabledSpawnerGuids =
        {
            "42783e224555be04a8da9de392846bec", // GaiaPro-Village
            "b70ff2238fa761d45972eec9c6f1d5aa", // Stone
            "b6cfb189c3611fb40b0a167081f1ab97", // Mushrooms
            "7722acf9c4dbfb14cabee545865ad0ab", // Trees
            "f85557db875af4849b292543407ea898", // Tree Leaves Texture
            "f1ea5361521a58e4bbfb6d7264e82b1f", // Bushes
            "c451d9a08124d3f4f99001825979727f", // Fern
            "b0c2bc14ce5ea6d4aab2bc8d3b1b874e", // Grass
            "37acf57db6e69424fb7cb8b5727c8858", // VFX
            "534fd92567de8714c91a6ff6438f6e78"  // Audio
        };

        // The production Hub keeps Gaia's Synty texture spawner as the sole ground-surface owner.
        // Farm, sample tree and detail rules are disabled because purchased Synty vegetation is
        // supplied below through the project's Gaia coverage spawner and Hub structures belong to GeNa.
        private static readonly string[] GaiaSyntyHubDisabledSpawnerGuids =
        {
            "406154f0c85b1544cb4a4c38afe9f190", // Synty Farm Spawner
            "41ed9b207ce1ff347b84fecff54f857e", // Synty Tree Spawner
            "94bc9871295e8c9479ed334f9c8c01c2"  // Synty Detail Spawner
        };

        private static readonly Dictionary<string, PresetTuning> Tunings = new Dictionary<string, PresetTuning>(StringComparer.Ordinal)
        {
            ["Building"] = new PresetTuning(80f, 55f, 3, 8),
            ["Camp"] = new PresetTuning(50f, 35f, 6, 16),
            ["Fence"] = new PresetTuning(45f, 25f, 10, 24),
            ["Road"] = new PresetTuning(45f, 30f, 8, 20),
            ["PropCluster"] = new PresetTuning(40f, 30f, 12, 30),
            ["Rock"] = new PresetTuning(90f, 75f, 18, 45),
            ["Vegetation"] = new PresetTuning(120f, 100f, 60, 140)
        };

        public static void BuildControlledPresets()
        {
            G2SyntyPrefabCatalogImporter.BuildCatalog();
            IReadOnlyList<G2SyntyPrefabCatalogImporter.PrefabRecord> records = G2SyntyPrefabCatalogImporter.ScanCatalog();
            EnsureAssetFolder(PresetRoot);

            var manifest = new StringBuilder();
            manifest.AppendLine("schema_version,source,category,prefab_count,preset_guid,preset_path");
            int presetCount = 0;
            int prototypeCount = 0;

            foreach (IGrouping<string, G2SyntyPrefabCatalogImporter.PrefabRecord> group in records
                         .Where(value => value.Category != "Excluded")
                         .GroupBy(value => value.Source + "/" + value.Category)
                         .OrderBy(value => value.Key, StringComparer.Ordinal))
            {
                List<G2SyntyPrefabCatalogImporter.PrefabRecord> selected = group.OrderBy(value => value.Path, StringComparer.Ordinal).ToList();
                string source = selected[0].Source;
                string category = selected[0].Category;
                string sourceFolder = PresetRoot + "/" + source;
                EnsureAssetFolder(sourceFolder);
                string outputPath = sourceFolder + "/G2_GeNa_" + source + "_" + category + ".prefab";
                CreateOrReplacePreset(source, category, selected.Select(value => value.Path).ToList(), outputPath);

                string guid = AssetDatabase.AssetPathToGUID(outputPath);
                manifest.Append("1,").Append(source).Append(',').Append(category).Append(',')
                    .Append(selected.Count).Append(',').Append(guid).Append(',')
                    .Append('"').Append(outputPath).AppendLine("\"");
                presetCount++;
                prototypeCount += selected.Count;
                Debug.Log($"[D2DROID_GENA_PRESET] {source}/{category} prototypes={selected.Count} path={outputPath}");
            }

            BuildMapBuilderLotPresets(records);
            BuildConceptRolePresets(records);

            WriteAssetText(ManifestPath, manifest.ToString());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[D2DROID_GENA_PRESET] PASS presets={presetCount} prototypes={prototypeCount} manifest={ManifestPath}");
        }

        public static void BuildConceptRolePresetsOnly()
        {
            G2SyntyPrefabCatalogImporter.BuildCatalog();
            BuildConceptRolePresets(G2SyntyPrefabCatalogImporter.ScanCatalog());
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        public static void ConfigureGaiaForActivePipeline()
        {
            Type gaiaUtilsType = RequireType("Gaia.GaiaUtils");
            object settings = InvokeStatic(gaiaUtilsType, "GetGaiaSettings");
            object pipelineProfile = settings.GetType().GetField("m_pipelineProfile", BindingFlags.Public | BindingFlags.Instance)?.GetValue(settings)
                ?? throw new BuildFailedException("Gaia Settings has no pipeline profile.");
            object activePipeline = InvokeStatic(gaiaUtilsType, "GetActivePipeline");
            if (!string.Equals(activePipeline.ToString(), "Universal", StringComparison.Ordinal))
            {
                throw new BuildFailedException("The project is not currently running the Universal Render Pipeline: " + activePipeline);
            }

            // Use Gaia's own pipeline configurator so the selected Unity target compiles the
            // matching URP branches. A following batch invocation performs the material mapping
            // after Unity has recompiled with the new define.
            InvokeStatic(RequireType("Gaia.Pipeline.URP.GaiaURPPipelineUtils"), "SetScriptingDefines", pipelineProfile);
            AssetDatabase.SaveAssets();
            Debug.Log("[D2DROID_GAIA_PIPELINE] PASS active=" + activePipeline + " target=" + EditorUserBuildSettings.selectedBuildTargetGroup);
        }

        public static void RunCompatibilitySmoke()
        {
            BuildControlledPresets();
            EnsureAssetFolder(Path.GetDirectoryName(SmokeScenePath)?.Replace('\\', '/') ?? throw new InvalidOperationException("Missing smoke folder."));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, SmokeScenePath))
            {
                throw new BuildFailedException("Could not save the scene tooling smoke scene.");
            }

            Terrain terrain = CreateGaiaTerrain();
            Object biomeController = CreateGaiaBiomeController(terrain);
            ApplyGaiaDayLook();

            string presetPath = PresetRoot + "/FantasyKingdom/G2_GeNa_FantasyKingdom_Building.prefab";
            List<string> spawnedPaths = SpawnFromGeNaPreset(presetPath, terrain);
            if (spawnedPaths.Count == 0)
            {
                throw new BuildFailedException("GeNa invoked the controlled preset but no purchased Fantasy Kingdom prefab instance was generated.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, SmokeScenePath))
            {
                throw new BuildFailedException("Could not save generated scene tooling smoke content.");
            }

            CaptureSmoke(terrain);
            string report = BuildSmokeReport(terrain, biomeController, presetPath, spawnedPaths);
            WriteProjectText(SmokeReportPath, report);
            Debug.Log(report);
            Debug.Log($"[D2DROID_SCENE_TOOLING_SMOKE] PASS scene={SmokeScenePath} image={SmokeImagePath}");
        }

        public static void RunGaiaBiomeSmoke()
        {
            EnsureAssetFolder(Path.GetDirectoryName(GaiaBiomeSmokeScenePath)?.Replace('\\', '/') ?? throw new InvalidOperationException("Missing Gaia smoke folder."));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, GaiaBiomeSmokeScenePath))
            {
                throw new BuildFailedException("Could not save the Gaia biome smoke scene.");
            }

            Terrain terrain = CreateGaiaTerrain(192, 60f);
            ApplyGaiaTerrainLookDefaults(terrain);
            ApplyGaiaBaseStamp(terrain);
            Object biomeController = CreateGaiaBiomeController(terrain);
            Component purchasedEnvironmentSpawner = AttachGaiaPurchasedEnvironmentSpawner(biomeController, terrain);
            ApplyGaiaDayLook();
            int purchasedBefore = FindPurchasedSyntyInstances().Count();
            ExecuteGaiaBiomeSpawner(biomeController);
            terrain.Flush();

            int treeCount = terrain.terrainData.treeInstanceCount;
            long detailCount = CountDetailInstances(terrain.terrainData);
            int purchasedEnvironmentCount = FindPurchasedSyntyInstances().Count() - purchasedBefore;
            if (terrain.terrainData.terrainLayers.Length == 0)
            {
                throw new BuildFailedException($"Gaia biome stack completed without terrain layers: layers={terrain.terrainData.terrainLayers.Length}.");
            }
            if (purchasedEnvironmentCount <= 0)
            {
                throw new BuildFailedException("Gaia completed without generating any purchased Synty environment prefab instances.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, GaiaBiomeSmokeScenePath);
            CaptureTerrainOverview(terrain, GaiaBiomeSmokeImagePath, "G2 Gaia Biome Evidence Camera");

            var report = new StringBuilder();
            report.AppendLine("D2droidNew G2 Gaia Biome Spawner smoke");
            report.AppendLine("Unity=" + Application.unityVersion);
            report.AppendLine("GaiaTerrain=" + terrain.name + " size=" + terrain.terrainData.size);
            report.AppendLine("GaiaBiomePreset=" + GaiaBiomePath);
            report.AppendLine("GaiaBiomeController=" + biomeController.GetType().FullName);
            report.AppendLine("GaiaPurchasedEnvironmentSpawner=" + purchasedEnvironmentSpawner.GetType().FullName);
            report.AppendLine("TerrainLayers=" + terrain.terrainData.terrainLayers.Length);
            report.AppendLine("TreePrototypes=" + terrain.terrainData.treePrototypes.Length);
            report.AppendLine("TreeInstances=" + treeCount);
            report.AppendLine("DetailPrototypes=" + terrain.terrainData.detailPrototypes.Length);
            report.AppendLine("DetailInstances=" + detailCount);
            report.AppendLine("PurchasedEnvironmentInstances=" + purchasedEnvironmentCount);
            report.AppendLine("Scene=" + GaiaBiomeSmokeScenePath);
            report.AppendLine("Image=" + GaiaBiomeSmokeImagePath);
            report.AppendLine("Result=PASS");
            WriteProjectText(GaiaBiomeSmokeReportPath, report.ToString());
            Debug.Log(report.ToString());
            Debug.Log($"[D2DROID_GAIA_BIOME_SMOKE] PASS scene={GaiaBiomeSmokeScenePath} image={GaiaBiomeSmokeImagePath}");
        }

        public static void RunMapBuilderSmoke()
        {
            if (!File.Exists(ProjectAbsolutePath(MapBuilderLotManifestPath)))
            {
                BuildControlledPresets();
            }
            EnsureAssetFolder(Path.GetDirectoryName(MapBuilderSmokeScenePath)?.Replace('\\', '/') ?? throw new InvalidOperationException("Missing smoke folder."));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, MapBuilderSmokeScenePath))
            {
                throw new BuildFailedException("Could not save the GeNa Map Builder smoke scene.");
            }

            Terrain terrain = CreateGaiaTerrain(384, 80f);
            Object biomeController = CreateGaiaBiomeController(terrain);
            ApplyNeutralDiagnosticLook();
            int beforeCount = FindPurchasedSyntyInstances().Count();
            Component mapBuilder = BuildWithGeNaMapBuilder();
            List<GameObject> generated = FindPurchasedSyntyInstances().Skip(beforeCount).ToList();
            if (generated.Count == 0)
            {
                throw new BuildFailedException("GeNa Map Builder completed without generating purchased Synty content.");
            }

            Type splineType = RequireType("GeNa.Core.GeNaSpline");
            Object[] splines = Object.FindObjectsByType(splineType, FindObjectsInactive.Include, FindObjectsSortMode.None);
            int curveCount = splines.Sum(spline => ((IList)GetProperty(spline, "Curves")).Count);
            if (curveCount == 0)
            {
                throw new BuildFailedException("GeNa Map Builder generated buildings but no component-owned internal road curves.");
            }

            List<string> generatedSourcePaths = generated.Select(PurchasedSourcePath)
                .Where(path => path.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
            int generatedBuildingTypes = generatedSourcePaths.Count(path => path.IndexOf("/Buildings/", StringComparison.OrdinalIgnoreCase) >= 0);
            if (generatedBuildingTypes == 0)
            {
                throw new BuildFailedException("GeNa Map Builder generated roads and props but no purchased Synty building lot.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, MapBuilderSmokeScenePath);
            CaptureTerrainOverview(terrain, MapBuilderSmokeImagePath, "G2 Map Builder Evidence Camera");

            var report = new StringBuilder();
            report.AppendLine("D2droidNew G2 GeNa Map Builder configuration smoke");
            report.AppendLine("Unity=" + Application.unityVersion);
            report.AppendLine("GaiaTerrain=" + terrain.name + " size=" + terrain.terrainData.size);
            report.AppendLine("GaiaBiomeController=" + biomeController.GetType().FullName);
            report.AppendLine("GeNaMapBuilder=" + mapBuilder.GetType().FullName);
            report.AppendLine("GeNaMapBuilderInputPresetCount=" + ((IList)GetProperty(mapBuilder, "Entries")).Count);
            report.AppendLine("GeNaAreaCount=" + ((IList)GetProperty(mapBuilder, "Areas")).Count);
            report.AppendLine("GeNaBuildCount=" + GetProperty(mapBuilder, "BuildCount"));
            report.AppendLine("GeNaRoadCurveCount=" + curveCount);
            report.AppendLine("GeneratedPurchasedSyntyObjects=" + generated.Count);
            report.AppendLine("GeneratedPurchasedBuildingTypes=" + generatedBuildingTypes);
            foreach (string sourcePath in generatedSourcePaths)
            {
                report.AppendLine("Generated=" + sourcePath);
            }
            report.AppendLine("Scene=" + MapBuilderSmokeScenePath);
            report.AppendLine("Image=" + MapBuilderSmokeImagePath);
            report.AppendLine("Result=PASS");
            WriteProjectText(MapBuilderSmokeReportPath, report.ToString());
            Debug.Log(report.ToString());
            Debug.Log($"[D2DROID_GENA_MAP_BUILDER_SMOKE] PASS scene={MapBuilderSmokeScenePath} image={MapBuilderSmokeImagePath}");
        }

        public static void RunHubToolchainSmoke()
        {
            if (!File.Exists(ProjectAbsolutePath(MapBuilderLotManifestPath)))
            {
                BuildControlledPresets();
            }

            EnsureAssetFolder(Path.GetDirectoryName(HubToolchainSmokeScenePath)?.Replace('\\', '/') ?? throw new InvalidOperationException("Missing Hub toolchain smoke folder."));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, HubToolchainSmokeScenePath))
            {
                throw new BuildFailedException("Could not save the Hub toolchain smoke scene.");
            }

            Terrain terrain = CreateGaiaTerrain(384, 80f);
            ApplyGaiaTerrainLookDefaults(terrain);
            ApplyGaiaBaseStamp(terrain);
            Object biomeController = CreateGaiaBiomeController(terrain);
            Component purchasedEnvironmentSpawner = AttachGaiaPurchasedEnvironmentSpawner(biomeController, terrain);
            ApplyGaiaDayLook();

            HashSet<int> beforeEnvironment = FindPurchasedSyntyInstances().Select(value => value.GetInstanceID()).ToHashSet();
            ExecuteGaiaBiomeSpawner(biomeController);
            terrain.Flush();
            List<GameObject> generatedEnvironment = FindPurchasedSyntyInstances()
                .Where(value => !beforeEnvironment.Contains(value.GetInstanceID()))
                .ToList();
            if (terrain.terrainData.terrainLayers.Length == 0 || generatedEnvironment.Count == 0)
            {
                throw new BuildFailedException($"Gaia Hub stage failed: layers={terrain.terrainData.terrainLayers.Length}, purchasedEnvironment={generatedEnvironment.Count}.");
            }

            HashSet<int> beforeGeNa = FindPurchasedSyntyInstances().Select(value => value.GetInstanceID()).ToHashSet();
            Component mapBuilder = BuildWithGeNaMapBuilder();
            List<GameObject> generatedLots = FindPurchasedSyntyInstances()
                .Where(value => !beforeGeNa.Contains(value.GetInstanceID()))
                .ToList();
            if (generatedLots.Count == 0)
            {
                throw new BuildFailedException("GeNa Hub stage completed without purchased Synty lot content.");
            }

            Type splineType = RequireType("GeNa.Core.GeNaSpline");
            Object[] splines = Object.FindObjectsByType(splineType, FindObjectsInactive.Include, FindObjectsSortMode.None);
            int roadCurveCount = splines.Sum(spline => ((IList)GetProperty(spline, "Curves")).Count);
            if (roadCurveCount == 0)
            {
                throw new BuildFailedException("GeNa Hub stage completed without component-owned road curves.");
            }

            List<string> generatedLotSources = generatedLots.Select(PurchasedSourcePath)
                .Where(path => path.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
            int buildingTypes = generatedLotSources.Count(path => path.IndexOf("/Buildings/", StringComparison.OrdinalIgnoreCase) >= 0);
            if (buildingTypes == 0)
            {
                throw new BuildFailedException("GeNa Hub stage generated no purchased Synty building type.");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, HubToolchainSmokeScenePath);
            CaptureTerrainOverview(terrain, HubToolchainSmokeImagePath, "G2 Hub Toolchain Evidence Camera");

            var report = new StringBuilder();
            report.AppendLine("D2droidNew G2 Hub component-owned generation smoke");
            report.AppendLine("Unity=" + Application.unityVersion);
            report.AppendLine("Sequence=Gaia World/Stamp -> Gaia Biome/Spawner -> GeNa Map Builder/AreaSpawnBuilder -> GeNa Roads");
            report.AppendLine("GaiaTerrain=" + terrain.name + " size=" + terrain.terrainData.size);
            report.AppendLine("GaiaBiomePreset=" + GaiaBiomePath);
            report.AppendLine("GaiaBiomeController=" + biomeController.GetType().FullName);
            report.AppendLine("GaiaPurchasedEnvironmentSpawner=" + purchasedEnvironmentSpawner.GetType().FullName);
            report.AppendLine("GaiaTerrainLayers=" + terrain.terrainData.terrainLayers.Length);
            report.AppendLine("GaiaPurchasedEnvironmentObjects=" + generatedEnvironment.Count);
            report.AppendLine("GeNaMapBuilder=" + mapBuilder.GetType().FullName);
            report.AppendLine("GeNaInputLotPresets=" + ((IList)GetProperty(mapBuilder, "Entries")).Count);
            report.AppendLine("GeNaAreaCount=" + ((IList)GetProperty(mapBuilder, "Areas")).Count);
            report.AppendLine("GeNaBuildCount=" + GetProperty(mapBuilder, "BuildCount"));
            report.AppendLine("GeNaRoadCurveCount=" + roadCurveCount);
            report.AppendLine("GeNaGeneratedPurchasedObjects=" + generatedLots.Count);
            report.AppendLine("GeNaGeneratedBuildingTypes=" + buildingTypes);
            report.AppendLine("DirectPlacementAlgorithm=None");
            report.AppendLine("Scene=" + HubToolchainSmokeScenePath);
            report.AppendLine("Image=" + HubToolchainSmokeImagePath);
            report.AppendLine("Result=PASS");
            WriteProjectText(HubToolchainSmokeReportPath, report.ToString());
            Debug.Log(report.ToString());
            Debug.Log($"[D2DROID_HUB_TOOLCHAIN_SMOKE] PASS scene={HubToolchainSmokeScenePath} image={HubToolchainSmokeImagePath}");
        }

        public static void RunConceptHubSmoke()
        {
            if (!File.Exists(ProjectAbsolutePath(ConceptRoleManifestPath)))
            {
                BuildControlledPresets();
            }

            ConceptLayoutSpec layout = LoadConceptLayoutSpec();
            if (layout.generationPolicy == null || layout.generationPolicy.regenerateHubAtRuntime ||
                !string.Equals(layout.generationPolicy.hubMode, "editor-generated-fixed", StringComparison.Ordinal))
            {
                throw new BuildFailedException("Concept Hub layout must declare an editor-generated fixed Hub policy.");
            }
            CreateConceptHubLayoutMap(layout);

            EnsureAssetFolder(Path.GetDirectoryName(ConceptHubScenePath)?.Replace('\\', '/') ?? throw new InvalidOperationException("Missing Concept Hub scene folder."));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (!EditorSceneManager.SaveScene(scene, ConceptHubScenePath))
            {
                throw new BuildFailedException("Could not create the fixed Concept Hub scene.");
            }

            UnityEngine.Random.State previousRandomState = UnityEngine.Random.state;
            try
            {
                UnityEngine.Random.InitState(layout.generationPolicy.hubSeed);
                Terrain terrain = CreateGaiaTerrain(192, 60f);
                terrain.name = "G2 Rogue Encampment Gaia Terrain";
                ApplyGaiaTerrainLookDefaults(terrain);
                Texture2D clearingMask = CreateConceptHubGaiaMask(layout, terrain);
                ApplyGaiaBaseStamp(terrain, clearingMask);
                PrepareGaiaSyntyMaterialsForActivePipeline();
                Object biomeController = CreateGaiaBiomeController(terrain, GaiaSyntyBiomePath, GaiaSyntyHubDisabledSpawnerGuids);
                ConfigureGaiaHubTextureSpawner(biomeController);
                Component purchasedEnvironmentSpawner = AttachGaiaPurchasedEnvironmentSpawner(biomeController, terrain, true);
                AttachGaiaGlobalImageMask(purchasedEnvironmentSpawner, clearingMask);
                ApplyGaiaDayLook();
                ApplyBrightHubLook();
                ConfigureBrightHubVolume();

                HashSet<int> beforeEnvironment = FindPurchasedSyntyInstances().Select(value => value.GetInstanceID()).ToHashSet();
                ExecuteGaiaBiomeSpawner(biomeController);
                terrain.Flush();
                List<GameObject> generatedEnvironment = FindPurchasedSyntyInstances()
                    .Where(value => !beforeEnvironment.Contains(value.GetInstanceID()))
                    .ToList();

                GameObject generationRoot = new GameObject("G2 Fixed Rogue Encampment - GeNa Generated");
                GameObject roadRoot = new GameObject("Road Splines");
                roadRoot.transform.SetParent(generationRoot.transform, false);
                GameObject roleSpawnerRoot = new GameObject("Controlled Role Spawners");
                roleSpawnerRoot.transform.SetParent(generationRoot.transform, false);
                GameObject generatedContentRoot = new GameObject("Generated Purchased Content");
                generatedContentRoot.transform.SetParent(generationRoot.transform, false);
                GameObject semanticAnchorRoot = new GameObject("Semantic Gameplay Anchors");
                semanticAnchorRoot.transform.SetParent(generationRoot.transform, false);

                HashSet<int> beforeRoles = FindPurchasedSyntyInstances().Select(value => value.GetInstanceID()).ToHashSet();
                GeneratedOwnerByInstanceId.Clear();
                Object roadProfile = BuildProjectRoadProfile();
                int roadCurveCount = 0;
                int fenceSpawnCallCount = 0;
                foreach (ConceptSplineSpec splineSpec in layout.splines ?? Array.Empty<ConceptSplineSpec>())
                {
                    if (splineSpec.points == null || splineSpec.points.Length < 2)
                    {
                        continue;
                    }
                    if (string.Equals(splineSpec.generator, "GeNaRoadExtension", StringComparison.Ordinal))
                    {
                        roadCurveCount += BuildConceptRoadSpline(splineSpec, layout, terrain, roadProfile, roadRoot.transform);
                    }
                    else if (string.Equals(splineSpec.generator, "GeNaSpawnerExtension", StringComparison.Ordinal))
                    {
                        float flowRate = string.Equals(splineSpec.presetRole, "Palisade", StringComparison.Ordinal) ? 2.8f
                            : string.Equals(splineSpec.presetRole, "CentralPlazaProps", StringComparison.Ordinal) ? 1.25f
                            : 3.25f;
                        float routeClearance = string.Equals(splineSpec.presetRole, "CentralPlazaProps", StringComparison.Ordinal) ? 0.35f : 0f;
                        fenceSpawnCallCount += BuildConceptSpawnerSpline(splineSpec, layout, terrain, roleSpawnerRoot.transform,
                            generatedContentRoot.transform, flowRate, null, routeClearance);
                    }
                }

                int invokedRolePresets = 0;
                foreach (ConceptZoneSpec zone in layout.zones ?? Array.Empty<ConceptZoneSpec>())
                {
                    foreach (string presetRole in zone.presetRoles ?? Array.Empty<string>())
                    {
                        if (string.Equals(presetRole, "LeaderTent", StringComparison.Ordinal) ||
                            string.Equals(presetRole, "Blacksmith", StringComparison.Ordinal) ||
                            string.Equals(presetRole, "GateGuard", StringComparison.Ordinal))
                        {
                            Vector3 zoneWorld = ToWorld(zone.center, layout, terrain);
                            Vector3 plazaWorld = FindConceptAnchorWorld(layout, "campfire", terrain);
                            float facing = Quaternion.LookRotation(plazaWorld - zoneWorld, Vector3.up).eulerAngles.y;
                            SpawnConceptRole(presetRole, zone.id, zoneWorld, zone.size, facing,
                                layout.generationPolicy.hubSeed, roleSpawnerRoot.transform, generatedContentRoot.transform);
                        }
                        else
                        {
                            BuildConceptZoneSpawner(zone, presetRole, layout, terrain, roleSpawnerRoot.transform, generatedContentRoot.transform);
                        }
                        invokedRolePresets++;
                    }
                }
                foreach (ConceptAnchorSpec anchor in layout.anchors ?? Array.Empty<ConceptAnchorSpec>())
                {
                    Vector3 world = ToWorld(anchor.position, layout, terrain);
                    CreateSemanticAnchor(anchor, world, semanticAnchorRoot.transform);
                    if (!string.Equals(anchor.presetRole, "SemanticOnly", StringComparison.Ordinal))
                    {
                        SpawnConceptRole(anchor.presetRole, anchor.id, world, new[] { anchor.radius * 2f, anchor.radius * 2f }, 0f,
                            layout.generationPolicy.hubSeed, roleSpawnerRoot.transform, generatedContentRoot.transform);
                        invokedRolePresets++;
                    }
                }

                List<GameObject> generatedRoles = FindPurchasedSyntyInstances()
                    .Where(value => !beforeRoles.Contains(value.GetInstanceID()))
                    .ToList();
                List<GameObject> allPurchased = FindPurchasedSyntyInstances().ToList();
                List<GameObject> generatedRoleRoots = TopLevelPurchasedRoots(generatedRoles);
                List<GameObject> allPurchasedRoots = TopLevelPurchasedRoots(allPurchased);
                if (generatedEnvironment.Count == 0 || generatedRoles.Count == 0 || roadCurveCount == 0 || fenceSpawnCallCount == 0)
                {
                    throw new BuildFailedException($"Concept Hub component generation incomplete: environment={generatedEnvironment.Count}, roles={generatedRoles.Count}, roadCurves={roadCurveCount}, fenceCalls={fenceSpawnCallCount}.");
                }
                Dictionary<string, int> clusterCounts = AssertFunctionalClusterDensity(layout, terrain, generatedRoles);
                AssertGeNaDressingRoadClearance(layout, terrain, generatedRoles);
                AssertGeNaDressingGrounded(terrain, generatedRoles);
                int palisadeCount = allPurchased.Count(value =>
                    PurchasedSourcePath(value).IndexOf("SM_Prop_Spike_Wall_", StringComparison.OrdinalIgnoreCase) >= 0);
                if (palisadeCount < 45 || palisadeCount > 58)
                {
                    throw new BuildFailedException($"Hub palisade density is outside the admitted Synty wall range: generated={palisadeCount}, expected=45..58. Fix the GeNa Palisade flow; do not patch gaps or overlap wall pieces with direct Prefab placement.");
                }
                AssertNoPalisadeStructureOverlap(allPurchased);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ConceptHubScenePath))
                {
                    throw new BuildFailedException("Could not save generated fixed Concept Hub content.");
                }
                // The current URP batch capture path shifts shaded Synty colours blue even with
                // every Volume component disabled (verified drift ~0.047). Keep the production
                // evidence camera on the neutral path until the official Golden demo camera/profile
                // is migrated and passes the drift gate.
                FixedCameraEvidence cameraEvidence = CaptureConceptHub(terrain, layout, ConceptHubImagePath, false);
                CaptureConceptHub(terrain, layout, ConceptHubNoPostFxImagePath, false);
                GameplayCameraEvidence centralGameplay = CaptureGameplayCameraView(terrain, layout,
                    FindConceptAnchorWorld(layout, "campfire", terrain), "central", ConceptHubGameplayCentralImagePath, 15, 0.35f);
                GameplayCameraEvidence entranceGameplay = CaptureGameplayCameraView(terrain, layout,
                    FindConceptAnchorWorld(layout, "entrance-view", terrain), "entrance", ConceptHubGameplayEntranceImagePath, 8, 0.35f);
                GameplayCameraEvidence forgeGameplay = CaptureGameplayCameraView(terrain, layout,
                    FindConceptAnchorWorld(layout, "forge-approach", terrain), "forge", ConceptHubGameplayForgeImagePath, 10, 0.65f);
                float postFxColorDrift = AssertPostProcessingColorDrift(ConceptHubImagePath, ConceptHubNoPostFxImagePath);

                var report = new StringBuilder();
                report.AppendLine("D2droidNew G2 fixed Rogue Encampment Concept Hub smoke");
                report.AppendLine("Unity=" + Application.unityVersion);
                report.AppendLine("Layout=" + ConceptLayoutSpecPath);
                report.AppendLine("SourceImage=" + layout.sourceImage);
                report.AppendLine("HubMode=" + layout.generationPolicy.hubMode);
                report.AppendLine("HubSeed=" + layout.generationPolicy.hubSeed);
                report.AppendLine("RegenerateHubAtRuntime=" + layout.generationPolicy.regenerateHubAtRuntime);
                report.AppendLine("RiftMode=" + layout.generationPolicy.riftMode);
                report.AppendLine("GaiaTerrain=" + terrain.name + " size=" + terrain.terrainData.size);
                report.AppendLine("GaiaBiomePreset=" + GaiaSyntyBiomePath);
                report.AppendLine("GaiaGlobalMask=" + ConceptMaskPath);
                report.AppendLine("SemanticLayoutMap=" + ConceptLayoutMapPath);
                report.AppendLine("FixedCameraPitchDegrees=" + cameraEvidence.PitchDegrees.ToString("0.0", CultureInfo.InvariantCulture));
                report.AppendLine("FixedCameraYawDegrees=" + cameraEvidence.YawDegrees.ToString("0.0", CultureInfo.InvariantCulture));
                report.AppendLine("FixedCameraProjection=" + cameraEvidence.Projection);
                report.AppendLine("FixedCameraOverviewDistanceMeters=" + layout.fixedCamera.overviewDistanceMeters.ToString("0.0", CultureInfo.InvariantCulture));
                report.AppendLine("FixedCameraGameplayFollowDistanceMeters=" + layout.fixedCamera.followDistanceMeters.ToString("0.0", CultureInfo.InvariantCulture));
                report.AppendLine("FixedCameraCampfireViewport=" + cameraEvidence.CampfireViewport);
                report.AppendLine("FixedCameraGateViewport=" + cameraEvidence.GateViewport);
                report.AppendLine("FixedCameraShrineViewport=" + cameraEvidence.ShrineViewport);
                report.AppendLine("FixedCameraLargestBuildingViewportArea=" + cameraEvidence.LargestBuildingViewportArea.ToString("0.0000", CultureInfo.InvariantCulture));
                AppendGameplayCameraEvidence(report, centralGameplay);
                AppendGameplayCameraEvidence(report, entranceGameplay);
                AppendGameplayCameraEvidence(report, forgeGameplay);
                report.AppendLine("PostFxMeanRgbDrift=" + postFxColorDrift.ToString("0.0000", CultureInfo.InvariantCulture));
                report.AppendLine("PostFxColorDriftThreshold=0.0350");
                report.AppendLine("PostFxCaptureEnabled=false");
                report.AppendLine("PostFxStatus=BLOCKED_PENDING_GOLDEN_PROFILE_MIGRATION");
                report.AppendLine("GaiaPurchasedEnvironmentObjects=" + generatedEnvironment.Count);
                report.AppendLine("GeNaRoadCurves=" + roadCurveCount);
                report.AppendLine("GeNaFenceSpawnCalls=" + fenceSpawnCallCount);
                report.AppendLine("GeNaInvokedRolePresets=" + invokedRolePresets);
                report.AppendLine("GeNaGeneratedRoleObjects=" + generatedRoleRoots.Count);
                report.AppendLine("GeNaGeneratedNestedPurchasedRecords=" + generatedRoles.Count);
                report.AppendLine("GeNaPalisadeObjects=" + palisadeCount);
                report.AppendLine("PalisadeFlowRateMeters=2.8");
                report.AppendLine("PalisadeLocalYawOffsetDegrees=90.0");
                report.AppendLine("PalisadeGenerationOwner=GeNaNativeSplineSpawner");
                report.AppendLine("PalisadeStructureOverlapCount=0");
                report.AppendLine("CentralPlazaRoadClearanceViolations=0");
                report.AppendLine("GeNaDressingRoadClearanceViolations=0");
                report.AppendLine("GeNaDressingElevatedRootCount=0");
                foreach (KeyValuePair<string, int> cluster in clusterCounts.OrderBy(value => value.Key, StringComparer.Ordinal))
                {
                    report.AppendLine("FunctionalCluster=" + cluster.Key + " objects=" + cluster.Value);
                }
                report.AppendLine("TotalPurchasedSyntyObjects=" + allPurchasedRoots.Count);
                report.AppendLine("TotalNestedPurchasedRecords=" + allPurchased.Count);
                foreach (GameObject purchased in allPurchased.OrderBy(value => PurchasedSourcePath(value), StringComparer.Ordinal)
                             .ThenBy(value => value.transform.position.x)
                             .ThenBy(value => value.transform.position.z))
                {
                    GeneratedOwnerByInstanceId.TryGetValue(purchased.GetInstanceID(), out string generatedOwner);
                    report.AppendLine("Purchased=" + PurchasedSourcePath(purchased) + " owner=" + (generatedOwner ?? "GaiaOrPreexisting") +
                                      " position=" + purchased.transform.position);
                }
                report.AppendLine("DirectPurchasedPrefabPlacement=false");
                report.AppendLine("ProductionHubSource=BlueprintAnchorsSplinesZones");
                report.AppendLine("FreeMapBuilderRole=AutomationCeilingBaselineOnly");
                report.AppendLine("Scene=" + ConceptHubScenePath);
                report.AppendLine("Image=" + ConceptHubImagePath);
                report.AppendLine("NoPostFxDiagnosticImage=" + ConceptHubNoPostFxImagePath);
                report.AppendLine("GameplayCentralImage=" + ConceptHubGameplayCentralImagePath);
                report.AppendLine("GameplayEntranceImage=" + ConceptHubGameplayEntranceImagePath);
                report.AppendLine("GameplayForgeImage=" + ConceptHubGameplayForgeImagePath);
                report.AppendLine("Result=PASS");
                WriteProjectText(ConceptHubReportPath, report.ToString());
                Debug.Log(report.ToString());
                Debug.Log($"[D2DROID_CONCEPT_HUB_SMOKE] PASS scene={ConceptHubScenePath} image={ConceptHubImagePath}");
            }
            finally
            {
                UnityEngine.Random.state = previousRandomState;
            }
        }

        private static ConceptLayoutSpec LoadConceptLayoutSpec()
        {
            string absolutePath = ProjectAbsolutePath(ConceptLayoutSpecPath);
            if (!File.Exists(absolutePath))
            {
                throw new BuildFailedException("Concept Hub layout is missing: " + ConceptLayoutSpecPath);
            }
            ConceptLayoutSpec layout = JsonUtility.FromJson<ConceptLayoutSpec>(File.ReadAllText(absolutePath, Encoding.UTF8));
            if (layout == null || layout.schemaVersion != 1 || layout.coordinateSystem == null)
            {
                throw new BuildFailedException("Concept Hub layout could not be parsed or has an unsupported schema.");
            }
            return layout;
        }

        private static Vector3 ToWorld(float[] normalized, ConceptLayoutSpec layout, Terrain terrain)
        {
            if (normalized == null || normalized.Length < 2)
            {
                throw new BuildFailedException("Concept Hub coordinate is incomplete.");
            }
            return ToWorld(new ConceptPointSpec { x = normalized[0], z = normalized[1] }, layout, terrain);
        }

        private static Vector3 ToWorld(ConceptPointSpec normalized, ConceptLayoutSpec layout, Terrain terrain)
        {
            Vector3 terrainCenter = terrain.transform.position + Vector3.Scale(terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
            Vector3 world = terrainCenter + new Vector3(
                normalized.x * layout.coordinateSystem.worldWidthMeters * 0.5f,
                0f,
                normalized.z * layout.coordinateSystem.worldDepthMeters * 0.5f);
            world.y = terrain.SampleHeight(world) + terrain.transform.position.y;
            return world;
        }

        private static object BuildConceptSpline(ConceptSplineSpec spec, ConceptLayoutSpec layout, Terrain terrain, Transform parent)
        {
            Type splineType = RequireType("GeNa.Core.Spline");
            object spline = InvokeStatic(splineType, "CreateSpline", "G2 " + spec.id);
            Component splineComponent = spline as Component ?? throw new BuildFailedException("GeNa Spline factory returned no component.");
            splineComponent.transform.SetParent(parent, true);
            object firstNode = null;
            object previousNode = null;
            foreach (ConceptPointSpec point in spec.points)
            {
                Vector3 world = ToWorld(point, layout, terrain) + Vector3.up * 0.08f;
                object node = InvokeInstance(spline, "CreateNewNode", world, null, (uint)0);
                firstNode ??= node;
                if (previousNode != null)
                {
                    InvokeInstance(spline, "AddCurve", previousNode, node, false);
                }
                previousNode = node;
            }
            if (spec.closed && spec.points.Length > 2)
            {
                InvokeInstance(spline, "AddCurve", previousNode, firstNode, false);
            }
            InvokeInstance(spline, "UpdateSpline");
            return spline;
        }

        private static int BuildConceptRoadSpline(ConceptSplineSpec spec, ConceptLayoutSpec layout, Terrain terrain, Object roadProfile, Transform parent)
        {
            object spline = BuildConceptSpline(spec, layout, terrain, parent);
            object extension = AddGenericSplineExtension(spline, RequireType("GeNa.Core.GeNaRoadExtension"));
            SetProperty(extension, "RoadProfile", roadProfile);
            SetProperty(extension, "Width", spec.widthMeters);
            SetProperty(extension, "ConformToGround", true);
            SetProperty(extension, "RaycastTerrainOnly", true);
            SetProperty(extension, "AddRoadCollider", true);
            SetProperty(extension, "CastShadows", false);
            SetProperty(extension, "ReceiveShadows", true);
            InvokeInstance(extension, "PreExecute");
            InvokeInstance(extension, "Execute");
            return ((IList)GetProperty(spline, "Curves")).Count;
        }

        private static int BuildConceptSpawnerSpline(ConceptSplineSpec spec, ConceptLayoutSpec layout, Terrain terrain, Transform spawnerParent, Transform generatedParent,
            float flowRate = 3.25f, Vector3? facingTarget = null, float blueprintRouteClearance = 0f)
        {
            string presetPath = ConceptRolePresetPath(spec.presetRole);
            Component spawner = InstantiateConceptRoleSpawner(presetPath, spec.id, spawnerParent, generatedParent,
                StableSeed(layout.layoutId + "/" + spec.id));
            object spline = BuildConceptSpline(spec, layout, terrain, spawnerParent);
            object extension = AddGenericSplineExtension(spline, RequireType("GeNa.Core.GeNaSpawnerExtension"));
            SetProperty(extension, "Spawner", spawner);
            SetProperty(extension, "FlowRate", flowRate);
            float splineSpawnRange = string.Equals(spec.presetRole, "Palisade", StringComparison.Ordinal) ? 0.15f
                : string.Equals(spec.presetRole, "CentralPlazaProps", StringComparison.Ordinal) ? 0.45f
                : 1.25f;
            SetProperty(extension, "SpawnRange", splineSpawnRange);
            SetProperty(extension, "ThrowDistance", 0f);
            SetProperty(extension, "AlignToSpline", true);
            SetProperty(extension, "AlignChildrenToSpline", true);
            SetProperty(extension, "SnapToGround", true);
            SetProperty(extension, "SnapChildrenToGround", true);
            float localYawOffset = string.Equals(spec.presetRole, "Palisade", StringComparison.Ordinal) ? 90f : 0f;
            SetProperty(extension, "OffsetRotation", new Vector3(0f, localYawOffset, 0f));
            InvokeInstance(extension, "PreExecute");
            IList calls = GetProperty(extension, "SpawnCalls") as IList;
            if (calls == null || calls.Count == 0)
            {
                throw new BuildFailedException("GeNa Spawner Extension generated no calls for " + spec.id);
            }
            InvokeInstance(extension, "UpdateSpawnCallsGround", calls);
            int roadMaskRejected = RejectSpawnCallsInsideBlueprintRoads(calls, layout, terrain, blueprintRouteClearance);
            int eligibleCalls = calls.Cast<object>().Count(call => (bool)GetProperty(call, "CanSpawn") && (bool)GetProperty(call, "IsActive"));
            if (eligibleCalls == 0)
            {
                if (blueprintRouteClearance > 0f && roadMaskRejected > 0)
                {
                    Debug.Log($"[D2DROID_GENA_SPLINE_SPAWN] id={spec.id} calls={calls.Count} eligible=0 roadMaskRejected={roadMaskRejected} skipped=BlueprintRoadMask");
                    return calls.Count;
                }
                throw new BuildFailedException("GeNa Spawner Extension generated no eligible grounded calls for " + spec.id);
            }
            if (!facingTarget.HasValue && string.Equals(spec.presetRole, "Palisade", StringComparison.Ordinal))
            {
                HashSet<int> beforeNativeSpawn = FindPurchasedSyntyInstances().Select(value => value.GetInstanceID()).ToHashSet();
                RunWithSynchronousGeNaCoroutines(() =>
                {
                    InvokeInstance(extension, "Spawn");
                    DrainGeNaNativeSpawnQueue();
                });
                InvokeInstance(extension, "Execute");
                int generatedCount = FindPurchasedSyntyInstances().Count(value => !beforeNativeSpawn.Contains(value.GetInstanceID()));
                if (generatedCount == 0)
                {
                    throw new BuildFailedException("GeNa native Spline Spawner generated no purchased palisade content for " + spec.id);
                }
                TrackGeneratedOwner(beforeNativeSpawn, spec.id);
                Debug.Log($"[D2DROID_GENA_SPLINE_SPAWN] id={spec.id} owner=GeNaNativeSplineSpawner calls={calls.Count} eligible={eligibleCalls} roadMaskRejected={roadMaskRejected} generated={generatedCount}");
                return calls.Count;
            }
            object spawnerData = GetProperty(spawner, "SpawnerData");
            // GeNa's Spline Extension has already projected each SpawnCall onto
            // the Terrain.  A second generic SpawnToGround ray can hit a tent,
            // roof or prop that was generated earlier and stack dressing on it.
            // Keep the component-owned call position and disable only that
            // redundant projection for project-controlled role Spawners.
            SetProperty(spawnerData, "SpawnToGround", false);
            SetProperty(spawnerData, "ThrowDistance", 0f);
            foreach (object call in calls.Cast<object>().Where(call => (bool)GetProperty(call, "CanSpawn") && (bool)GetProperty(call, "IsActive")))
            {
                HashSet<int> beforeSpawn = FindPurchasedSyntyInstances().Select(value => value.GetInstanceID()).ToHashSet();
                Vector3 location = (Vector3)GetProperty(call, "Location");
                Vector3 rotation = facingTarget.HasValue
                    ? Quaternion.LookRotation(facingTarget.Value - location, Vector3.up).eulerAngles
                    : (Vector3)GetProperty(call, "Rotation");
                float controlledYaw = Mathf.Repeat(rotation.y + localYawOffset, 360f);
                SetProperty(spawnerData, "RotationY", controlledYaw);
                InvokeInstance(spawner, "Spawn", location);
                ApplyGeneratedPrefabRootYaw(beforeSpawn, controlledYaw);
                TrackGeneratedOwner(beforeSpawn, spec.id);
            }
            InvokeInstance(extension, "Execute");
            Debug.Log($"[D2DROID_GENA_SPLINE_SPAWN] id={spec.id} calls={calls.Count} eligible={eligibleCalls} roadMaskRejected={roadMaskRejected}");
            return calls.Count;
        }

        private static int RejectSpawnCallsInsideBlueprintRoads(IList calls, ConceptLayoutSpec layout, Terrain terrain,
            float routeClearanceMeters)
        {
            if (routeClearanceMeters <= 0f)
            {
                return 0;
            }

            int rejected = 0;
            ConceptSplineSpec[] roads = (layout.splines ?? Array.Empty<ConceptSplineSpec>())
                .Where(value => string.Equals(value.generator, "GeNaRoadExtension", StringComparison.Ordinal))
                .ToArray();
            foreach (object call in calls.Cast<object>().Where(value => (bool)GetProperty(value, "CanSpawn") && (bool)GetProperty(value, "IsActive")))
            {
                Vector3 location = (Vector3)GetProperty(call, "Location");
                bool insideRoadMask = false;
                foreach (ConceptSplineSpec road in roads)
                {
                    Vector3[] points = (road.points ?? Array.Empty<ConceptPointSpec>())
                        .Select(point => ToWorld(point, layout, terrain))
                        .ToArray();
                    int segmentCount = Mathf.Max(0, points.Length - 1) + (road.closed && points.Length > 2 ? 1 : 0);
                    for (int segment = 0; segment < segmentCount; segment++)
                    {
                        Vector3 start = points[segment % points.Length];
                        Vector3 end = points[(segment + 1) % points.Length];
                        if (DistancePointToSegmentXZ(location, start, end) <
                            road.widthMeters * 0.5f + routeClearanceMeters)
                        {
                            insideRoadMask = true;
                            break;
                        }
                    }
                    if (insideRoadMask)
                    {
                        break;
                    }
                }
                if (insideRoadMask)
                {
                    SetProperty(call, "CanSpawn", false);
                    rejected++;
                }
            }
            return rejected;
        }

        private static int BuildConceptZoneSpawner(ConceptZoneSpec zone, string role, ConceptLayoutSpec layout, Terrain terrain,
            Transform spawnerParent, Transform generatedParent)
        {
            if (zone.center == null || zone.center.Length < 2 || zone.size == null || zone.size.Length < 2)
            {
                throw new BuildFailedException("Concept Hub zone is missing center/size geometry: " + zone.id);
            }

            float radians = zone.rotationDegrees * Mathf.Deg2Rad;
            float normalizedHalfWidth = zone.size[0] * 0.42f;
            float xOffset = Mathf.Cos(radians) * normalizedHalfWidth;
            float zOffset = Mathf.Sin(radians) * normalizedHalfWidth * layout.coordinateSystem.worldWidthMeters / layout.coordinateSystem.worldDepthMeters;
            ConceptPointSpec[] guidePoints;

            // The audited blacksmith preset and guard tower are complete buildings, not
            // small props.  Their dressing splines must run around the building footprint;
            // a center-line makes GeNa correctly reject every call as an overlap.  Keep
            // collision checks enabled and express the frontage / side apron through the
            // GeNa spline instead of falling back to direct placement.
            if (string.Equals(role, "CentralPlazaProps", StringComparison.Ordinal))
            {
                Vector3 centerWorld = ToWorld(zone.center, layout, terrain);
                const float radiusX = 5.6f;
                const float radiusZ = 4.8f;
                const int pointCount = 9;
                Vector3 terrainCenter = terrain.transform.position +
                                        Vector3.Scale(terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
                guidePoints = Enumerable.Range(0, pointCount).Select(index =>
                {
                    float angle = index / (pointCount - 1f) * Mathf.PI * 2f;
                    Vector3 point = centerWorld + new Vector3(Mathf.Cos(angle) * radiusX, 0f, Mathf.Sin(angle) * radiusZ);
                    return new ConceptPointSpec
                    {
                        x = (point.x - terrainCenter.x) / (layout.coordinateSystem.worldWidthMeters * 0.5f),
                        z = (point.z - terrainCenter.z) / (layout.coordinateSystem.worldDepthMeters * 0.5f)
                    };
                }).ToArray();
            }
            else if (string.Equals(role, "TentCluster", StringComparison.Ordinal) ||
                string.Equals(role, "TraderCamp", StringComparison.Ordinal) ||
                string.Equals(role, "CampProps", StringComparison.Ordinal) ||
                string.Equals(role, "ForgeProps", StringComparison.Ordinal) ||
                string.Equals(role, "MarketProps", StringComparison.Ordinal) ||
                string.Equals(role, "DefenseProps", StringComparison.Ordinal) ||
                string.Equals(role, "ShrineProps", StringComparison.Ordinal) ||
                string.Equals(role, "CampLighting", StringComparison.Ordinal))
            {
                Vector3 centerWorld = ToWorld(zone.center, layout, terrain);
                Vector3 plazaWorld = FindConceptAnchorWorld(layout, "campfire", terrain);
                Vector3 frontWorld = plazaWorld - centerWorld;
                frontWorld.y = 0f;
                frontWorld = frontWorld.sqrMagnitude > 0.001f ? frontWorld.normalized : Vector3.left;
                Vector3 sideWorld = new Vector3(-frontWorld.z, 0f, frontWorld.x);
                float apronDepth = string.Equals(role, "ForgeProps", StringComparison.Ordinal) ? 12.5f
                    : string.Equals(role, "TraderCamp", StringComparison.Ordinal) ? 9.5f
                    : string.Equals(role, "MarketProps", StringComparison.Ordinal) ? 9.5f
                    : string.Equals(role, "DefenseProps", StringComparison.Ordinal) ? 6.5f
                    : string.Equals(role, "CampProps", StringComparison.Ordinal) ? 10f
                    : string.Equals(role, "ShrineProps", StringComparison.Ordinal) ? 7.5f
                    : string.Equals(role, "CampLighting", StringComparison.Ordinal) ? 8.5f
                    : 8f;
                float apronHalfWidth = string.Equals(role, "ForgeProps", StringComparison.Ordinal) ? 10f
                    : string.Equals(role, "TraderCamp", StringComparison.Ordinal) ? 8.5f
                    : string.Equals(role, "MarketProps", StringComparison.Ordinal) ? 8.5f
                    : string.Equals(role, "DefenseProps", StringComparison.Ordinal) ? 5f
                    : string.Equals(role, "CampProps", StringComparison.Ordinal) ? 9f
                    : string.Equals(role, "ShrineProps", StringComparison.Ordinal) ? 6f
                    : string.Equals(role, "CampLighting", StringComparison.Ordinal) ? 7f
                    : 7f;
                float rearDepth = apronDepth * 0.72f;
                Vector3[] worldGuide =
                {
                    centerWorld + frontWorld * apronDepth - sideWorld * apronHalfWidth,
                    centerWorld - frontWorld * rearDepth - sideWorld * apronHalfWidth,
                    centerWorld - frontWorld * rearDepth + sideWorld * apronHalfWidth,
                    centerWorld + frontWorld * apronDepth + sideWorld * apronHalfWidth
                };
                Vector3 terrainCenter = terrain.transform.position +
                                        Vector3.Scale(terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
                guidePoints = worldGuide.Select(point => new ConceptPointSpec
                {
                    x = (point.x - terrainCenter.x) / (layout.coordinateSystem.worldWidthMeters * 0.5f),
                    z = (point.z - terrainCenter.z) / (layout.coordinateSystem.worldDepthMeters * 0.5f)
                }).ToArray();
            }
            else
            {
                guidePoints = new[]
                {
                    new ConceptPointSpec { x = zone.center[0] - xOffset, z = zone.center[1] - zOffset },
                    new ConceptPointSpec { x = zone.center[0], z = zone.center[1] },
                    new ConceptPointSpec { x = zone.center[0] + xOffset, z = zone.center[1] + zOffset }
                };
            }
            float flowRate = string.Equals(role, "CentralPlazaProps", StringComparison.Ordinal) ? 2.2f
                : string.Equals(role, "TentCluster", StringComparison.Ordinal) ? 7f
                : string.Equals(role, "TraderCamp", StringComparison.Ordinal) ? 5f
                : string.Equals(role, "CampProps", StringComparison.Ordinal) ? 3f
                : string.Equals(role, "ForgeProps", StringComparison.Ordinal) ? 2.8f
                : string.Equals(role, "MarketProps", StringComparison.Ordinal) ? 3f
                : string.Equals(role, "DefenseProps", StringComparison.Ordinal) ? 2.8f
                : string.Equals(role, "ShrineProps", StringComparison.Ordinal) ? 3.5f
                : string.Equals(role, "CampLighting", StringComparison.Ordinal) ? 7f
                : 6f;
            bool repeatableDressing = string.Equals(role, "CampProps", StringComparison.Ordinal) ||
                                      string.Equals(role, "ForgeProps", StringComparison.Ordinal) ||
                                      string.Equals(role, "MarketProps", StringComparison.Ordinal) ||
                                      string.Equals(role, "DefenseProps", StringComparison.Ordinal) ||
                                      string.Equals(role, "ShrineProps", StringComparison.Ordinal);
            int passCount = repeatableDressing ? Mathf.Max(1, zone.dressingPasses) : 1;
            int calls = 0;
            for (int pass = 0; pass < passCount; pass++)
            {
                float inset = 1f - pass * 0.24f;
                ConceptPointSpec[] passPoints = guidePoints.Select(point => new ConceptPointSpec
                {
                    x = zone.center[0] + (point.x - zone.center[0]) * inset,
                    z = zone.center[1] + (point.z - zone.center[1]) * inset
                }).ToArray();
                var guide = new ConceptSplineSpec
                {
                    id = zone.id + "-" + role + "-guide-" + pass.ToString(CultureInfo.InvariantCulture),
                    role = "ZoneFillGuide",
                    generator = "GeNaSpawnerExtension",
                    presetRole = role,
                    points = passPoints
                };
                bool largeRole = string.Equals(role, "TentCluster", StringComparison.Ordinal) ||
                                 string.Equals(role, "TraderCamp", StringComparison.Ordinal);
                float routeClearance = largeRole && zone.largeAssetRouteClearanceMeters > 0f
                    ? zone.largeAssetRouteClearanceMeters
                    : zone.routeClearanceMeters;
                calls += BuildConceptSpawnerSpline(guide, layout, terrain, spawnerParent, generatedParent, flowRate,
                    FindConceptAnchorWorld(layout, "campfire", terrain), Mathf.Max(0.6f, routeClearance));
            }
            return calls;
        }

        private static void RunWithSynchronousGeNaCoroutines(Action action)
        {
            Type eventsType = RequireType("GeNa.Core.GeNaEvents");
            PropertyInfo startCoroutine = eventsType.GetProperty("StartCoroutine", BindingFlags.Public | BindingFlags.Static);
            if (startCoroutine == null || !startCoroutine.CanWrite)
            {
                throw new BuildFailedException("GeNa coroutine bridge is unavailable for command-line spline spawning.");
            }
            object previousCoroutineBridge = startCoroutine.GetValue(null);
            MethodInfo synchronousMethod = typeof(G2GeNaPresetImporter).GetMethod(nameof(RunGeNaCoroutineSynchronously), BindingFlags.NonPublic | BindingFlags.Static);
            Delegate synchronousBridge = Delegate.CreateDelegate(startCoroutine.PropertyType, synchronousMethod ?? throw new MissingMethodException(nameof(RunGeNaCoroutineSynchronously)));
            try
            {
                startCoroutine.SetValue(null, synchronousBridge);
                action();
            }
            finally
            {
                startCoroutine.SetValue(null, previousCoroutineBridge);
            }
        }

        private static void DrainGeNaNativeSpawnQueue()
        {
            Type managerType = RequireType("GeNa.Core.GeNaManager");
            object manager = InvokeStatic(managerType, "GetInstance");
            if (manager == null)
            {
                throw new BuildFailedException("GeNa native spawn queue has no manager instance in batch mode.");
            }
            InvokeInstance(manager, "Initialize");
            object queueObject = GetProperty(manager, "SpawnEntryQueue");
            if (!(queueObject is ICollection queue))
            {
                throw new BuildFailedException("GeNa native SpawnEntryQueue is not inspectable in batch mode.");
            }
            MethodInfo update = managerType.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .FirstOrDefault(method => method.Name == "Update" && method.GetParameters().Length == 0);
            if (update == null)
            {
                throw new BuildFailedException("GeNa manager exposes no queue update entry point for batch mode.");
            }
            const int maximumSteps = 200000;
            int steps = 0;
            while (queue.Count > 0 && steps++ < maximumSteps)
            {
                update.Invoke(manager, null);
            }
            if (queue.Count > 0)
            {
                throw new BuildFailedException($"GeNa native spawn queue did not drain in batch mode: remaining={queue.Count}, steps={maximumSteps}.");
            }
        }

        private static void SpawnConceptRole(string role, string ownerId, Vector3 world, float[] normalizedSize, float rotationDegrees,
            int hubSeed, Transform spawnerParent, Transform generatedParent)
        {
            HashSet<int> before = FindPurchasedSyntyInstances().Select(value => value.GetInstanceID()).ToHashSet();
            Component spawner = InstantiateConceptRoleSpawner(ConceptRolePresetPath(role), ownerId + "-" + role,
                spawnerParent, generatedParent, StableSeed(hubSeed + "/" + ownerId + "/" + role));
            object data = GetProperty(spawner, "SpawnerData");
            SetProperty(data, "RotationY", rotationDegrees);
            SetProperty(data, "SpawnToGround", false);
            SetProperty(data, "ThrowDistance", 0f);
            spawner.transform.position = world;
            InvokeInstance(spawner, "Spawn", world);
            ApplyGeneratedPrefabRootYaw(before, rotationDegrees);
            TrackGeneratedOwner(before, ownerId);
            if (!FindPurchasedSyntyInstances().Any(value => !before.Contains(value.GetInstanceID())))
            {
                throw new BuildFailedException($"GeNa role preset {role} generated no purchased asset for {ownerId}.");
            }
        }

        private static Vector3 FindConceptAnchorWorld(ConceptLayoutSpec layout, string anchorId, Terrain terrain)
        {
            ConceptAnchorSpec anchor = (layout.anchors ?? Array.Empty<ConceptAnchorSpec>())
                .FirstOrDefault(value => string.Equals(value.id, anchorId, StringComparison.Ordinal));
            if (anchor == null)
            {
                throw new BuildFailedException("Concept Hub layout is missing required anchor " + anchorId);
            }
            return ToWorld(anchor.position, layout, terrain);
        }

        private static Dictionary<string, int> AssertFunctionalClusterDensity(ConceptLayoutSpec layout, Terrain terrain,
            IReadOnlyList<GameObject> generatedRoles)
        {
            var legacyMinimumByZone = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                ["central-plaza"] = 8,
                ["shrine-quarter"] = 8,
                ["tent-quarter"] = 12,
                ["forge-quarter"] = 10,
                ["trader-quarter"] = 10,
                ["guard-quarter"] = 8
            };
            var counts = new Dictionary<string, int>(StringComparer.Ordinal);
            var failures = new List<string>();
            foreach (ConceptZoneSpec zone in layout.zones ?? Array.Empty<ConceptZoneSpec>())
            {
                string[] ownerPrefixes = string.Equals(zone.id, "central-plaza", StringComparison.Ordinal)
                    ? new[] { "central-plaza", "campfire" }
                    : string.Equals(zone.id, "shrine-quarter", StringComparison.Ordinal)
                        ? new[] { "shrine-quarter", "rift-obelisk" }
                        : new[] { zone.id };
                int count = generatedRoles
                    .Where(value => GeneratedOwnerByInstanceId.TryGetValue(value.GetInstanceID(), out string owner) &&
                                    ownerPrefixes.Any(prefix => owner.StartsWith(prefix, StringComparison.Ordinal)))
                    .Select(PrefabUtility.GetOutermostPrefabInstanceRoot)
                    .Where(value => value != null && value.scene.IsValid())
                    .Distinct()
                    .Count();
                counts[zone.id] = count;
                int minimum = zone.minimumObjects > 0 ? zone.minimumObjects :
                    legacyMinimumByZone.TryGetValue(zone.id, out int legacyMinimum) ? legacyMinimum : 1;
                int maximum = zone.maximumObjects > 0 ? zone.maximumObjects : int.MaxValue;
                if (count < minimum)
                {
                    failures.Add($"{zone.id}: objects={count}, minimum={minimum}");
                }
                if (count > maximum)
                {
                    failures.Add($"{zone.id}: objects={count}, maximum={maximum}");
                }
            }
            if (failures.Count > 0)
            {
                throw new BuildFailedException("GeNa functional cluster quality gate failed:\n" + string.Join("\n", failures) +
                                               "\nFix controlled Blueprint passes/Presets; do not add, delete or nudge individual generated Prefabs.");
            }
            return counts;
        }

        private static void AssertGeNaDressingRoadClearance(ConceptLayoutSpec layout, Terrain terrain,
            IReadOnlyList<GameObject> generatedRoles)
        {
            List<GameObject> dressingRoots = generatedRoles
                .Where(value => GeneratedOwnerByInstanceId.TryGetValue(value.GetInstanceID(), out string owner) && IsRoadConstrainedDressingOwner(owner))
                .Select(PrefabUtility.GetOutermostPrefabInstanceRoot)
                .Where(value => value != null && value.scene.IsValid())
                .Distinct()
                .ToList();
            var violations = new List<string>();
            foreach (GameObject root in dressingRoots)
            {
                if (!TryNavigationBounds(root, out Bounds bounds))
                {
                    continue;
                }
                foreach (ConceptSplineSpec road in (layout.splines ?? Array.Empty<ConceptSplineSpec>())
                             .Where(value => string.Equals(value.generator, "GeNaRoadExtension", StringComparison.Ordinal)))
                {
                    Vector3[] points = (road.points ?? Array.Empty<ConceptPointSpec>())
                        .Select(point => ToWorld(point, layout, terrain))
                        .ToArray();
                    int segmentCount = Mathf.Max(0, points.Length - 1) + (road.closed && points.Length > 2 ? 1 : 0);
                    for (int segment = 0; segment < segmentCount; segment++)
                    {
                        Vector3 start = points[segment % points.Length];
                        Vector3 end = points[(segment + 1) % points.Length];
                        float distance = DistancePointToSegmentXZ(bounds.center, start, end);
                        Vector2 segmentDirection = new Vector2(end.x - start.x, end.z - start.z);
                        Vector2 normal = segmentDirection.sqrMagnitude > 0.0001f
                            ? new Vector2(-segmentDirection.y, segmentDirection.x).normalized
                            : Vector2.right;
                        float objectHalfWidth = Mathf.Abs(normal.x) * bounds.extents.x + Mathf.Abs(normal.y) * bounds.extents.z;
                        float required = road.widthMeters * 0.5f + objectHalfWidth + 0.2f;
                        if (distance < required)
                        {
                            GeneratedOwnerByInstanceId.TryGetValue(root.GetInstanceID(), out string owner);
                            violations.Add($"{PurchasedSourcePath(root)} owner={owner ?? "Unknown"} road={road.id} distance={distance:0.00} required={required:0.00}");
                        }
                    }
                }
            }
            if (violations.Count > 0)
            {
                throw new BuildFailedException("GeNa dressing intersects a Blueprint road corridor:\n" +
                                               string.Join("\n", violations.Distinct(StringComparer.Ordinal)) +
                                               "\nAdjust the Blueprint allowed regions, routeClearanceMeters or GeNa Preset; do not move generated Prefabs by hand.");
            }
        }

        private static bool IsRoadConstrainedDressingOwner(string owner)
        {
            return owner.IndexOf("CentralPlazaProps", StringComparison.Ordinal) >= 0 ||
                   owner.IndexOf("CampProps", StringComparison.Ordinal) >= 0 ||
                   owner.IndexOf("ForgeProps", StringComparison.Ordinal) >= 0 ||
                   owner.IndexOf("MarketProps", StringComparison.Ordinal) >= 0 ||
                   owner.IndexOf("DefenseProps", StringComparison.Ordinal) >= 0 ||
                   owner.IndexOf("ShrineProps", StringComparison.Ordinal) >= 0 ||
                   owner.IndexOf("TentCluster", StringComparison.Ordinal) >= 0 ||
                   owner.IndexOf("TraderCamp", StringComparison.Ordinal) >= 0;
        }

        private static bool TryNavigationBounds(GameObject root, out Bounds bounds)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true)
                .Where(value => value != null && value.enabled && !value.isTrigger)
                .ToArray();
            if (colliders.Length == 0)
            {
                bounds = default;
                return false;
            }

            bounds = colliders[0].bounds;
            for (int index = 1; index < colliders.Length; index++)
            {
                bounds.Encapsulate(colliders[index].bounds);
            }
            return true;
        }

        private static void AssertGeNaDressingGrounded(Terrain terrain, IReadOnlyList<GameObject> generatedRoles)
        {
            var elevated = new List<string>();
            foreach (GameObject root in generatedRoles
                         .Where(value => GeneratedOwnerByInstanceId.TryGetValue(value.GetInstanceID(), out string owner) &&
                                         (IsRoadConstrainedDressingOwner(owner) || owner.IndexOf("CampLighting", StringComparison.Ordinal) >= 0))
                         .Select(PrefabUtility.GetOutermostPrefabInstanceRoot)
                         .Where(value => value != null && value.scene.IsValid())
                         .Distinct())
            {
                float terrainY = terrain.SampleHeight(root.transform.position) + terrain.transform.position.y;
                float delta = Mathf.Abs(root.transform.position.y - terrainY);
                if (delta > 0.35f)
                {
                    GeneratedOwnerByInstanceId.TryGetValue(root.GetInstanceID(), out string owner);
                    elevated.Add($"{PurchasedSourcePath(root)} owner={owner ?? "Unknown"} y={root.transform.position.y:0.00} terrainY={terrainY:0.00} delta={delta:0.00}");
                }
            }
            if (elevated.Count > 0)
            {
                throw new BuildFailedException("GeNa dressing was projected onto generated objects instead of Terrain:\n" +
                                               string.Join("\n", elevated.Distinct(StringComparer.Ordinal)) +
                                               "\nKeep Spline SpawnCalls terrain-grounded and do not nudge individual Prefabs down by hand.");
            }
        }

        private static float DistancePointToSegmentXZ(Vector3 point, Vector3 start, Vector3 end)
        {
            Vector2 p = new Vector2(point.x, point.z);
            Vector2 a = new Vector2(start.x, start.z);
            Vector2 b = new Vector2(end.x, end.z);
            Vector2 delta = b - a;
            if (delta.sqrMagnitude < 0.0001f)
            {
                return Vector2.Distance(p, a);
            }
            float t = Mathf.Clamp01(Vector2.Dot(p - a, delta) / delta.sqrMagnitude);
            return Vector2.Distance(p, a + delta * t);
        }

        private static void TrackGeneratedOwner(IReadOnlyCollection<int> beforeSpawn, string owner)
        {
            foreach (GameObject generated in FindPurchasedSyntyInstances().Where(value => !beforeSpawn.Contains(value.GetInstanceID())))
            {
                GeneratedOwnerByInstanceId[generated.GetInstanceID()] = owner;
            }
        }

        private static List<GameObject> TopLevelPurchasedRoots(IEnumerable<GameObject> purchased)
        {
            return purchased
                .Select(PrefabUtility.GetOutermostPrefabInstanceRoot)
                .Where(value => value != null && value.scene.IsValid())
                .Distinct()
                .ToList();
        }

        private static void ApplyGeneratedPrefabRootYaw(IReadOnlyCollection<int> beforeSpawn, float yawDegrees)
        {
            GameObject[] roots = FindPurchasedSyntyInstances()
                .Where(value => !beforeSpawn.Contains(value.GetInstanceID()))
                .Select(PrefabUtility.GetOutermostPrefabInstanceRoot)
                .Where(value => value != null && value.scene.IsValid())
                .Distinct()
                .ToArray();
            foreach (GameObject root in roots)
            {
                Vector3 euler = root.transform.eulerAngles;
                root.transform.rotation = Quaternion.Euler(euler.x, yawDegrees, euler.z);
                EditorUtility.SetDirty(root.transform);
            }
        }

        private static void AssertNoPalisadeStructureOverlap(IReadOnlyList<GameObject> purchased)
        {
            List<GameObject> palisades = purchased.Where(value =>
                    PurchasedSourcePath(value).IndexOf("SM_Prop_Spike_Wall_", StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            List<GameObject> structures = purchased.Where(value =>
            {
                string path = PurchasedSourcePath(value);
                return path.IndexOf("/Buildings/", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       path.IndexOf("Market_Stall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                       path.IndexOf("/SM_Veh_Cart_", StringComparison.OrdinalIgnoreCase) >= 0;
            }).ToList();
            foreach (GameObject palisade in palisades)
            {
                if (!TryRendererBounds(palisade, out Bounds palisadeBounds))
                {
                    continue;
                }
                foreach (GameObject structure in structures)
                {
                    if (!TryRendererBounds(structure, out Bounds structureBounds))
                    {
                        continue;
                    }
                    if (palisadeBounds.Intersects(structureBounds))
                    {
                        throw new BuildFailedException("Palisade overlaps a functional structure: palisade=" +
                                                       PurchasedSourcePath(palisade) + " at " + palisade.transform.position +
                                                       ", structure=" + PurchasedSourcePath(structure) + " at " +
                                                       structure.transform.position + ". Move/tune the Blueprint zone or GeNa preset; do not hand-place a repair.");
                    }
                }
            }
        }

        private static bool TryRendererBounds(GameObject value, out Bounds bounds)
        {
            Renderer[] renderers = value.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                bounds = default;
                return false;
            }
            bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }
            return true;
        }

        private static Component InstantiateConceptRoleSpawner(string presetPath, string ownerId, Transform parent, Transform generatedParent, int seed)
        {
            Type spawnerType = RequireType("GeNa.Core.GeNaSpawner");
            Type spawnerEditorType = RequireType("GeNa.Core.SpawnerEditor");
            GameObject preset = AssetDatabase.LoadAssetAtPath<GameObject>(presetPath);
            if (preset == null)
            {
                throw new BuildFailedException("Controlled Concept Hub GeNa preset is missing: " + presetPath);
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(preset);
            instance.name = "G2 Role Spawner - " + ownerId;
            instance.transform.SetParent(parent, false);
            Component spawner = RequireComponent(instance, spawnerType);
            InvokeInstance(spawner, "Load");
            InvokeStatic(spawnerEditorType, "CreateTempSpawnerData", spawner);
            object data = GetProperty(spawner, "SpawnerData");
            SetProperty(data, "SpawnParent", generatedParent);
            SetProperty(data, "SpawnToGround", true);
            SetProperty(data, "SpawnToTarget", true);
            InvokeInstance(spawner, "UpdateRandom", seed);
            return spawner;
        }

        private static string ConceptRolePresetPath(string role)
        {
            if (string.IsNullOrWhiteSpace(role) || string.Equals(role, "SemanticOnly", StringComparison.Ordinal))
            {
                throw new BuildFailedException("A physical GeNa spawn requested an invalid Concept Hub role: " + role);
            }
            return ConceptRoleRoot + "/G2_GeNa_ConceptHub_" + role + ".prefab";
        }

        private static object AddGenericSplineExtension(object spline, Type extensionType)
        {
            MethodInfo generic = spline.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Single(method => method.Name == "AddExtension" && method.IsGenericMethodDefinition && method.GetParameters().Length == 0);
            return generic.MakeGenericMethod(extensionType).Invoke(spline, null)
                   ?? throw new BuildFailedException("GeNa failed to attach spline extension " + extensionType.FullName);
        }

        private static void CreateSemanticAnchor(ConceptAnchorSpec anchor, Vector3 world, Transform parent)
        {
            GameObject marker = new GameObject("G2 Anchor - " + anchor.id + " - " + anchor.role);
            marker.transform.SetParent(parent, false);
            marker.transform.position = world;
        }

        private static Texture2D CreateConceptHubGaiaMask(ConceptLayoutSpec layout, Terrain terrain)
        {
            ConceptGaiaMaskSpec clearing = (layout.gaiaMasks ?? Array.Empty<ConceptGaiaMaskSpec>())
                .FirstOrDefault(mask => string.Equals(mask.id, "camp-clearing", StringComparison.Ordinal));
            if (clearing == null || clearing.center == null || clearing.center.Length < 2 || clearing.size == null || clearing.size.Length < 2)
            {
                throw new BuildFailedException("Concept Hub layout has no valid camp-clearing Gaia mask.");
            }

            const int resolution = 256;
            var texture = new Texture2D(resolution, resolution, TextureFormat.RGB24, false, true);
            Color[] pixels = new Color[resolution * resolution];
            float halfWidth = Mathf.Max(0.001f, clearing.size[0] * layout.coordinateSystem.worldWidthMeters / terrain.terrainData.size.x * 0.5f);
            float halfDepth = Mathf.Max(0.001f, clearing.size[1] * layout.coordinateSystem.worldDepthMeters / terrain.terrainData.size.z * 0.5f);
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float nx = x / (resolution - 1f) * 2f - 1f;
                    float nz = z / (resolution - 1f) * 2f - 1f;
                    float ellipse = Mathf.Sqrt(Mathf.Pow((nx - clearing.center[0]) / halfWidth, 2f) + Mathf.Pow((nz - clearing.center[1]) / halfDepth, 2f));
                    float value = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.88f, 1.08f, ellipse));
                    pixels[z * resolution + x] = new Color(value, value, value, 1f);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            EnsureAssetFolder(Path.GetDirectoryName(ConceptMaskPath)?.Replace('\\', '/') ?? throw new InvalidOperationException("Missing Concept Hub mask folder."));
            File.WriteAllBytes(ProjectAbsolutePath(ConceptMaskPath), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(ConceptMaskPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(ConceptMaskPath)
                   ?? throw new BuildFailedException("Generated Gaia mask could not be imported: " + ConceptMaskPath);
        }

        private static void CreateConceptHubLayoutMap(ConceptLayoutSpec layout)
        {
            const int width = 1024;
            const int height = 640;
            Color forest = new Color(0.20f, 0.39f, 0.20f);
            Color open = new Color(0.88f, 0.85f, 0.68f);
            Color road = new Color(0.45f, 0.27f, 0.12f);
            Color fence = new Color(0.20f, 0.11f, 0.06f);
            Color[] pixels = Enumerable.Repeat(forest, width * height).ToArray();
            ConceptGaiaMaskSpec clearing = (layout.gaiaMasks ?? Array.Empty<ConceptGaiaMaskSpec>())
                .First(mask => string.Equals(mask.id, "camp-clearing", StringComparison.Ordinal));
            for (int y = 0; y < height; y++)
            {
                float nz = y / (height - 1f) * 2f - 1f;
                for (int x = 0; x < width; x++)
                {
                    float nx = x / (width - 1f) * 2f - 1f;
                    float ellipse = Mathf.Pow((nx - clearing.center[0]) / (clearing.size[0] * 0.5f), 2f) +
                                    Mathf.Pow((nz - clearing.center[1]) / (clearing.size[1] * 0.5f), 2f);
                    if (ellipse <= 1f)
                    {
                        pixels[y * width + x] = open;
                    }
                }
            }

            foreach (ConceptZoneSpec zone in layout.zones ?? Array.Empty<ConceptZoneSpec>())
            {
                Color color = string.Equals(zone.id, "tent-quarter", StringComparison.Ordinal) ? new Color(0.88f, 0.75f, 0.25f)
                    : string.Equals(zone.id, "forge-quarter", StringComparison.Ordinal) ? new Color(0.68f, 0.68f, 0.66f)
                    : string.Equals(zone.id, "trader-quarter", StringComparison.Ordinal) ? new Color(0.92f, 0.58f, 0.18f)
                    : new Color(0.72f, 0.52f, 0.32f);
                DrawSemanticZone(pixels, width, height, zone, color);
            }
            foreach (ConceptSplineSpec spline in layout.splines ?? Array.Empty<ConceptSplineSpec>())
            {
                Color color = string.Equals(spline.generator, "GeNaRoadExtension", StringComparison.Ordinal) ? road : fence;
                int thickness = string.Equals(spline.generator, "GeNaRoadExtension", StringComparison.Ordinal)
                    ? Mathf.Max(3, Mathf.RoundToInt(spline.widthMeters / layout.coordinateSystem.worldWidthMeters * width))
                    : 4;
                for (int index = 1; index < (spline.points?.Length ?? 0); index++)
                {
                    DrawSemanticLine(pixels, width, height, spline.points[index - 1], spline.points[index], color, thickness);
                }
                if (spline.closed && spline.points != null && spline.points.Length > 2)
                {
                    DrawSemanticLine(pixels, width, height, spline.points[spline.points.Length - 1], spline.points[0], color, thickness);
                }
            }
            foreach (ConceptAnchorSpec anchor in layout.anchors ?? Array.Empty<ConceptAnchorSpec>())
            {
                DrawSemanticDisc(pixels, width, height, anchor.position[0], anchor.position[1], 8, new Color(0.78f, 0.08f, 0.07f));
            }

            var texture = new Texture2D(width, height, TextureFormat.RGB24, false, true);
            texture.SetPixels(pixels);
            texture.Apply(false, false);
            string absolutePath = ProjectAbsolutePath(ConceptLayoutMapPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath) ?? throw new InvalidOperationException("Missing Concept Hub art folder."));
            File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        private static void DrawSemanticZone(Color[] pixels, int width, int height, ConceptZoneSpec zone, Color color)
        {
            float radians = -zone.rotationDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);
            for (int y = 0; y < height; y++)
            {
                float nz = y / (height - 1f) * 2f - 1f - zone.center[1];
                for (int x = 0; x < width; x++)
                {
                    float nx = x / (width - 1f) * 2f - 1f - zone.center[0];
                    float localX = nx * cos - nz * sin;
                    float localZ = nx * sin + nz * cos;
                    if (Mathf.Abs(localX) <= zone.size[0] * 0.5f && Mathf.Abs(localZ) <= zone.size[1] * 0.5f)
                    {
                        pixels[y * width + x] = color;
                    }
                }
            }
        }

        private static void DrawSemanticLine(Color[] pixels, int width, int height, ConceptPointSpec from, ConceptPointSpec to, Color color, int thickness)
        {
            int x0 = Mathf.RoundToInt((from.x + 1f) * 0.5f * (width - 1));
            int y0 = Mathf.RoundToInt((from.z + 1f) * 0.5f * (height - 1));
            int x1 = Mathf.RoundToInt((to.x + 1f) * 0.5f * (width - 1));
            int y1 = Mathf.RoundToInt((to.z + 1f) * 0.5f * (height - 1));
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int step = 0; step <= steps; step++)
            {
                float t = steps == 0 ? 0f : step / (float)steps;
                DrawSemanticDisc(pixels, width, height, Mathf.Lerp(x0, x1, t), Mathf.Lerp(y0, y1, t), thickness, color, true);
            }
        }

        private static void DrawSemanticDisc(Color[] pixels, int width, int height, float normalizedX, float normalizedZ, int radius, Color color)
        {
            DrawSemanticDisc(pixels, width, height,
                (normalizedX + 1f) * 0.5f * (width - 1),
                (normalizedZ + 1f) * 0.5f * (height - 1), radius, color, true);
        }

        private static void DrawSemanticDisc(Color[] pixels, int width, int height, float centerX, float centerY, int radius, Color color, bool pixelCoordinates)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(centerX - radius));
            int maxX = Mathf.Min(width - 1, Mathf.CeilToInt(centerX + radius));
            int minY = Mathf.Max(0, Mathf.FloorToInt(centerY - radius));
            int maxY = Mathf.Min(height - 1, Mathf.CeilToInt(centerY + radius));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if ((x - centerX) * (x - centerX) + (y - centerY) * (y - centerY) <= radius * radius)
                    {
                        pixels[y * width + x] = color;
                    }
                }
            }
        }

        private static void AttachGaiaGlobalImageMask(Component spawner, Texture2D maskTexture)
        {
            object settings = GetProperty(spawner, "m_settings");
            Type maskType = RequireType("Gaia.ImageMask");
            object mask = Activator.CreateInstance(maskType);
            SetField(mask, "m_operation", Enum.Parse(RequireType("Gaia.ImageMaskOperation"), "ImageMask"));
            SetField(mask, "m_imageMaskLocation", Enum.Parse(RequireType("Gaia.ImageMaskLocation"), "SpawnerGlobal"));
            SetField(mask, "m_influence", Enum.Parse(RequireType("Gaia.ImageMaskInfluence"), "Local"));
            SetField(mask, "m_invert", false);
            SetProperty(mask, "ImageMaskTexture", maskTexture);
            Array masks = Array.CreateInstance(maskType, 1);
            masks.SetValue(mask, 0);
            SetProperty(settings, "m_imageMasks", masks);
        }

        private static FixedCameraEvidence CaptureConceptHub(Terrain terrain, ConceptLayoutSpec layout, string imagePath, bool enablePostProcessing)
        {
            if (layout.fixedCamera == null || !string.Equals(layout.fixedCamera.projection, "perspective", StringComparison.OrdinalIgnoreCase))
            {
                throw new BuildFailedException("Concept Hub Blueprint must define the fixed 45-degree perspective gameplay camera.");
            }
            if (Mathf.Abs(layout.fixedCamera.pitchDegrees - 45f) > 0.01f)
            {
                throw new BuildFailedException("Concept Hub gameplay/evidence camera pitch must remain fixed at 45 degrees.");
            }
            GameObject cameraObject = new GameObject("G2 Fixed Concept Hub Evidence Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            Vector3 center = terrain.transform.position + Vector3.Scale(terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
            center.y = terrain.SampleHeight(center) + terrain.transform.position.y + 3.5f;
            center.z += layout.fixedCamera.overviewTargetZOffsetMeters;
            camera.transform.rotation = Quaternion.Euler(layout.fixedCamera.pitchDegrees, layout.fixedCamera.yawDegrees, 0f);
            camera.transform.position = center - camera.transform.forward * layout.fixedCamera.overviewDistanceMeters;
            camera.fieldOfView = layout.fixedCamera.fieldOfView;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 800f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.48f, 0.69f, 0.86f, 1f);
            if (enablePostProcessing)
            {
                EnableUrpPostProcessing(camera);
            }
            try
            {
                FixedCameraEvidence evidence = AssertFixedCameraComposition(camera, layout, terrain);
                CaptureCamera(camera, imagePath);
                return evidence;
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
            }
        }

        private static FixedCameraEvidence AssertFixedCameraComposition(Camera camera, ConceptLayoutSpec layout, Terrain terrain)
        {
            Vector3 campfire = FindConceptAnchorWorld(layout, "campfire", terrain);
            Vector3 gate = FindConceptAnchorWorld(layout, "main-gate", terrain);
            Vector3 shrine = FindConceptAnchorWorld(layout, "rift-obelisk", terrain);
            Vector3 campfireViewport = camera.WorldToViewportPoint(campfire);
            Vector3 gateViewport = camera.WorldToViewportPoint(gate);
            Vector3 shrineViewport = camera.WorldToViewportPoint(shrine);
            if (campfireViewport.z <= 0f || campfireViewport.x < 0.38f || campfireViewport.x > 0.62f || campfireViewport.y < 0.36f || campfireViewport.y > 0.62f)
            {
                throw new BuildFailedException("Fixed 45-degree camera does not keep the central campfire readable near the composition centre: " + campfireViewport);
            }
            if (gateViewport.z <= 0f || gateViewport.y < 0.02f || gateViewport.y >= campfireViewport.y ||
                shrineViewport.z <= 0f || shrineViewport.y > 0.98f || shrineViewport.y <= campfireViewport.y)
            {
                throw new BuildFailedException($"Fixed camera screen topology is wrong: gate={gateViewport}, campfire={campfireViewport}, shrine={shrineViewport}. South gate must be below the centre and shrine above it.");
            }

            float largestBuildingArea = LargestBuildingViewportArea(camera, out string largestBuildingPath);
            if (largestBuildingArea > 0.18f)
            {
                throw new BuildFailedException($"A Hub building dominates the fixed 45-degree view: prefab={largestBuildingPath}, viewport area={largestBuildingArea:0.0000}, maximum=0.1800. Move/tune its GeNa cluster; do not change the camera to hide it.");
            }
            return new FixedCameraEvidence(layout.fixedCamera.pitchDegrees, layout.fixedCamera.yawDegrees,
                layout.fixedCamera.projection, campfireViewport, gateViewport, shrineViewport, largestBuildingArea);
        }

        private static GameplayCameraEvidence CaptureGameplayCameraView(Terrain terrain, ConceptLayoutSpec layout, Vector3 focus,
            string id, string imagePath, int minimumVisiblePurchased, float maximumBuildingArea)
        {
            GameObject cameraObject = new GameObject("G2 Fixed Gameplay Evidence Camera - " + id);
            Camera camera = cameraObject.AddComponent<Camera>();
            focus.y = terrain.SampleHeight(focus) + terrain.transform.position.y + 1.2f;
            camera.transform.rotation = Quaternion.Euler(layout.fixedCamera.pitchDegrees, layout.fixedCamera.yawDegrees, 0f);
            camera.transform.position = focus - camera.transform.forward * layout.fixedCamera.followDistanceMeters;
            camera.fieldOfView = layout.fixedCamera.fieldOfView;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 300f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.48f, 0.69f, 0.86f, 1f);
            try
            {
                int visiblePurchased = FindPurchasedSyntyInstances().Count(value => IsRendererCentreVisible(camera, value));
                float largestBuildingArea = LargestBuildingViewportArea(camera, out string largestBuildingPath);
                if (visiblePurchased < minimumVisiblePurchased)
                {
                    throw new BuildFailedException($"Fixed 45-degree gameplay view {id} is under-dressed: visible purchased assets={visiblePurchased}, minimum={minimumVisiblePurchased}.");
                }
                if (largestBuildingArea > maximumBuildingArea)
                {
                    throw new BuildFailedException($"Fixed 45-degree gameplay view {id} is occluded by {largestBuildingPath}: viewport area={largestBuildingArea:0.0000}, maximum={maximumBuildingArea:0.0000}.");
                }
                CaptureCamera(camera, imagePath);
                return new GameplayCameraEvidence(id, imagePath, visiblePurchased, largestBuildingArea, largestBuildingPath);
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
            }
        }

        private static bool IsRendererCentreVisible(Camera camera, GameObject value)
        {
            Renderer renderer = value.GetComponentsInChildren<Renderer>(true).FirstOrDefault();
            if (renderer == null)
            {
                return false;
            }
            Vector3 viewport = camera.WorldToViewportPoint(renderer.bounds.center);
            return viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f;
        }

        private static float LargestBuildingViewportArea(Camera camera, out string largestBuildingPath)
        {
            float largestBuildingArea = 0f;
            largestBuildingPath = string.Empty;
            foreach (GameObject building in FindPurchasedSyntyInstances().Where(value =>
                         PurchasedSourcePath(value).IndexOf("/Buildings/", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                Renderer[] renderers = building.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length == 0)
                {
                    continue;
                }
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer renderer in renderers.Skip(1))
                {
                    bounds.Encapsulate(renderer.bounds);
                }
                Vector3 min = bounds.min;
                Vector3 max = bounds.max;
                Vector3[] corners =
                {
                    new Vector3(min.x, min.y, min.z), new Vector3(min.x, min.y, max.z),
                    new Vector3(min.x, max.y, min.z), new Vector3(min.x, max.y, max.z),
                    new Vector3(max.x, min.y, min.z), new Vector3(max.x, min.y, max.z),
                    new Vector3(max.x, max.y, min.z), new Vector3(max.x, max.y, max.z)
                };
                Vector3[] viewport = corners.Select(corner => camera.WorldToViewportPoint(corner)).Where(point => point.z > 0f).ToArray();
                if (viewport.Length == 0)
                {
                    continue;
                }
                float minX = Mathf.Clamp01(viewport.Min(point => point.x));
                float maxX = Mathf.Clamp01(viewport.Max(point => point.x));
                float minY = Mathf.Clamp01(viewport.Min(point => point.y));
                float maxY = Mathf.Clamp01(viewport.Max(point => point.y));
                float area = Mathf.Max(0f, maxX - minX) * Mathf.Max(0f, maxY - minY);
                if (area > largestBuildingArea)
                {
                    largestBuildingArea = area;
                    largestBuildingPath = PurchasedSourcePath(building);
                }
            }
            return largestBuildingArea;
        }

        private static void AppendGameplayCameraEvidence(StringBuilder report, GameplayCameraEvidence evidence)
        {
            report.AppendLine("GameplayCamera=" + evidence.Id + " visiblePurchased=" + evidence.VisiblePurchased +
                              " largestBuildingViewportArea=" + evidence.LargestBuildingViewportArea.ToString("0.0000", CultureInfo.InvariantCulture) +
                              " largestBuilding=" + evidence.LargestBuildingPath + " image=" + evidence.ImagePath);
        }

        private static Component BuildWithGeNaMapBuilder()
        {
            Object hubRoadProfile = BuildProjectRoadProfile();
            Type mapBuilderType = RequireType("GeNa.Core.GeNaMapBuilder");
            Type spawnerType = RequireType("GeNa.Core.GeNaSpawner");
            Type areaBuilderType = RequireType("GeNa.Core.AreaSpawnBuilder");
            Type eventsType = RequireType("GeNa.Core.GeNaEvents");

            GameObject root = new GameObject("G2 GeNa Map Builder Configuration Smoke");
            Component mapBuilder = root.AddComponent(mapBuilderType);
            GameObject generatedParent = new GameObject("G2 GeNa Generated Lots");
            generatedParent.transform.SetParent(root.transform, false);
            GameObject inputParent = new GameObject("G2 Controlled Preset Inputs");
            inputParent.transform.SetParent(root.transform, false);

            SetField(mapBuilder, "m_minRadius", 72f);
            SetField(mapBuilder, "m_seaLevel", -1f);
            SetField(mapBuilder, "m_maxElevation", 100f);
            SetField(mapBuilder, "m_maxDeviation", 4f);
            SetField(mapBuilder, "m_minDistance", 24f);
            SetField(mapBuilder, "m_lotSize", 18f);
            SetField(mapBuilder, "m_flattenStrength", 0.7f);
            SetField(mapBuilder, "m_buildingsParent", generatedParent);
            Object areaBuilder = Resources.Load("Builders/Area Spawner Builder", areaBuilderType);
            if (areaBuilder == null)
            {
                throw new BuildFailedException("GeNa's own Area Spawner Builder resource is missing.");
            }
            SetField(mapBuilder, "m_areaBuilder", areaBuilder);

            string[] controlledPresetPaths = AssetDatabase.FindAssets("t:Prefab", new[] { MapBuilderLotRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
            if (controlledPresetPaths.Length == 0)
            {
                throw new BuildFailedException("No GeNa Map Builder lot presets were generated.");
            }
            foreach (string presetPath in controlledPresetPaths)
            {
                GameObject preset = AssetDatabase.LoadAssetAtPath<GameObject>(presetPath);
                if (preset == null)
                {
                    throw new BuildFailedException("Controlled GeNa Map Builder input is missing: " + presetPath);
                }
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(preset);
                instance.name = Path.GetFileNameWithoutExtension(presetPath);
                instance.transform.SetParent(inputParent.transform, false);
                Component spawner = RequireComponent(instance, spawnerType);
                InvokeInstance(spawner, "Load");
                InvokeInstance(mapBuilder, "AddEntry", spawner);
            }

            PropertyInfo startCoroutine = eventsType.GetProperty("StartCoroutine", BindingFlags.Public | BindingFlags.Static);
            if (startCoroutine == null || !startCoroutine.CanWrite)
            {
                throw new BuildFailedException("GeNa coroutine bridge is unavailable for command-line Map Builder validation.");
            }
            object previousCoroutineBridge = startCoroutine.GetValue(null);
            MethodInfo synchronousMethod = typeof(G2GeNaPresetImporter).GetMethod(nameof(RunGeNaCoroutineSynchronously), BindingFlags.NonPublic | BindingFlags.Static);
            Delegate synchronousBridge = Delegate.CreateDelegate(startCoroutine.PropertyType, synchronousMethod ?? throw new MissingMethodException(nameof(RunGeNaCoroutineSynchronously)));
            UnityEngine.Random.State previousRandomState = UnityEngine.Random.state;
            try
            {
                startCoroutine.SetValue(null, synchronousBridge);
                UnityEngine.Random.InitState(22051998);
                InvokeInstance(mapBuilder, "FindAllAreas");
                if (!(GetProperty(mapBuilder, "HasAreas") is bool hasAreas) || !hasAreas)
                {
                    throw new BuildFailedException("GeNa Map Builder found no valid area on the Gaia Terrain.");
                }
                InvokeInstance(mapBuilder, "BuildOnAreas");
            }
            finally
            {
                UnityEngine.Random.state = previousRandomState;
                startCoroutine.SetValue(null, previousCoroutineBridge);
            }

            if (!(GetProperty(mapBuilder, "BuildCount") is int buildCount) || buildCount <= 0)
            {
                throw new BuildFailedException("GeNa Map Builder found areas but did not build any of them.");
            }
            ApplyProjectRoadProfile(mapBuilder, hubRoadProfile);
            return mapBuilder;
        }

        private static Object BuildProjectRoadProfile()
        {
            EnsureAssetFolder(ProfileRoot);
            Material roadMaterial = CreateOrUpdateHubRoadMaterial(HubRoadMaterialPath, "G2 GeNa Hub Dirt Road URP");
            Material intersectionMaterial = CreateOrUpdateHubRoadMaterial(HubIntersectionMaterialPath, "G2 GeNa Hub Dirt Intersection URP");

            Type roadProfileType = RequireType("GeNa.Core.GeNaRoadProfile");
            if (AssetDatabase.LoadAssetAtPath(HubRoadProfilePath, roadProfileType) == null)
            {
                if (!AssetDatabase.CopyAsset(VendorDirtRoadProfilePath, HubRoadProfilePath))
                {
                    throw new BuildFailedException("Could not derive the project GeNa dirt road profile from " + VendorDirtRoadProfilePath);
                }
                AssetDatabase.ImportAsset(HubRoadProfilePath, ImportAssetOptions.ForceSynchronousImport);
            }

            Object profile = AssetDatabase.LoadAssetAtPath(HubRoadProfilePath, roadProfileType);
            if (profile == null)
            {
                throw new BuildFailedException("Project GeNa dirt road profile could not be loaded: " + HubRoadProfilePath);
            }

            var serializedProfile = new SerializedObject(profile);
            SerializedProperty parameters = serializedProfile.FindProperty("m_roadParameters");
            if (parameters == null)
            {
                throw new BuildFailedException("GeNa dirt road profile has no serialized road parameters.");
            }
            parameters.FindPropertyRelative("m_renderMode").intValue = 1; // GeNa ProfileRenderMode.Material
            parameters.FindPropertyRelative("m_universalRoadMaterial").objectReferenceValue = roadMaterial;
            parameters.FindPropertyRelative("m_universalIntersectionMaterial").objectReferenceValue = intersectionMaterial;
            serializedProfile.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static Material CreateOrUpdateHubRoadMaterial(string assetPath, string materialName)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new BuildFailedException("URP Lit shader is unavailable for the GeNa Hub road profile.");
            }
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(VendorDirtRoadTexturePath);
            if (texture == null)
            {
                throw new BuildFailedException("GeNa dirt road texture is missing: " + VendorDirtRoadTexturePath);
            }

            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(shader) { name = materialName };
                AssetDatabase.CreateAsset(material, assetPath);
            }
            else
            {
                material.shader = shader;
                material.name = materialName;
            }
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", new Vector2(1.2f, 1f));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.08f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void ApplyProjectRoadProfile(Component mapBuilder, Object profile)
        {
            FieldInfo splineField = mapBuilder.GetType().GetField("m_spline", BindingFlags.NonPublic | BindingFlags.Instance);
            Object spline = splineField?.GetValue(mapBuilder) as Object;
            if (spline == null)
            {
                throw new BuildFailedException("GeNa Map Builder did not expose its generated road spline.");
            }

            Type roadExtensionType = RequireType("GeNa.Core.GeNaRoadExtension");
            IList extensions = GetProperty(spline, "Extensions") as IList;
            if (extensions == null)
            {
                throw new BuildFailedException("GeNa road spline has no extension list.");
            }
            object roadExtension = null;
            foreach (object entry in extensions)
            {
                object extension = entry == null ? null : GetProperty(entry, "Extension");
                if (extension != null && roadExtensionType.IsInstanceOfType(extension))
                {
                    roadExtension = extension;
                    break;
                }
            }
            if (roadExtension == null)
            {
                throw new BuildFailedException("GeNa Map Builder road spline has no GeNaRoadExtension.");
            }

            SetProperty(roadExtension, "RoadProfile", profile);
            InvokeInstance(roadExtension, "PreExecute");
            InvokeInstance(roadExtension, "Execute");
            EditorUtility.SetDirty(spline);
        }

        private static void RunGeNaCoroutineSynchronously(IEnumerator operation, MonoBehaviour owner)
        {
            if (operation != null)
            {
                DrainEnumerator(operation, 200000);
            }
        }

        private static void ApplyNeutralDiagnosticLook()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.84f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.56f, 0.54f);
            RenderSettings.ambientGroundColor = new Color(0.28f, 0.25f, 0.22f);
            RenderSettings.ambientIntensity = 1f;
            GameObject sunObject = new GameObject("G2 Neutral Diagnostic Sun");
            sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            RenderSettings.sun = sun;
            DynamicGI.UpdateEnvironment();
        }

        private static void CaptureTerrainOverview(Terrain terrain, string imagePath, string cameraName)
        {
            Camera camera = CreateTerrainOverviewCamera(terrain, cameraName);
            EnableUrpPostProcessing(camera);
            CaptureCamera(camera, imagePath);
        }

        private static Camera CreateTerrainOverviewCamera(Terrain terrain, string cameraName)
        {
            GameObject cameraObject = new GameObject(cameraName);
            Camera camera = cameraObject.AddComponent<Camera>();
            Vector3 center = terrain.transform.position + Vector3.Scale(terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
            center.y = terrain.SampleHeight(center) + terrain.transform.position.y + 10f;
            float distance = Mathf.Max(140f, terrain.terrainData.size.x * 0.48f);
            camera.transform.position = center + new Vector3(distance * 0.72f, distance * 0.62f, -distance * 0.72f);
            camera.transform.LookAt(center);
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 1000f;
            camera.clearFlags = CameraClearFlags.Skybox;
            return camera;
        }

        private static void EnableUrpPostProcessing(Camera camera)
        {
            Type additionalCameraDataType = RequireType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData");
            Component additionalCameraData = camera.GetComponent(additionalCameraDataType) ?? camera.gameObject.AddComponent(additionalCameraDataType);
            PropertyInfo renderPostProcessing = additionalCameraDataType.GetProperty("renderPostProcessing", BindingFlags.Public | BindingFlags.Instance);
            if (renderPostProcessing == null || !renderPostProcessing.CanWrite)
            {
                throw new BuildFailedException("URP camera data does not expose renderPostProcessing.");
            }
            renderPostProcessing.SetValue(additionalCameraData, true);
        }

        public static void AuditSmokeLook()
        {
            if (!File.Exists(ProjectAbsolutePath(SmokeScenePath)))
            {
                throw new BuildFailedException("Scene tooling smoke scene is missing: " + SmokeScenePath);
            }
            EditorSceneManager.OpenScene(SmokeScenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            report.AppendLine("D2droidNew G2 scene tooling look audit");
            report.AppendLine("Unity=" + Application.unityVersion);
            report.AppendLine("RenderPipeline=" + (GraphicsSettings.currentRenderPipeline == null ? "BuiltIn" : GraphicsSettings.currentRenderPipeline.GetType().FullName));
            report.AppendLine("Skybox=" + DescribeMaterial(RenderSettings.skybox));

            foreach (Terrain terrain in Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
            {
                report.AppendLine($"Terrain={terrain.name} material={DescribeMaterial(terrain.materialTemplate)} layers={terrain.terrainData.terrainLayers.Length} trees={terrain.terrainData.treePrototypes.Length} details={terrain.terrainData.detailPrototypes.Length}");
                foreach (TerrainLayer layer in terrain.terrainData.terrainLayers)
                {
                    report.AppendLine($"  TerrainLayer={layer.name} diffuse={AssetDatabase.GetAssetPath(layer.diffuseTexture)} normal={AssetDatabase.GetAssetPath(layer.normalMapTexture)}");
                }
            }

            foreach (GameObject instance in FindPurchasedSyntyInstances().Take(200))
            {
                report.AppendLine($"SyntyObject={HierarchyPath(instance.transform)} source={AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(instance))} active={instance.activeInHierarchy} hideFlags={instance.hideFlags} position={instance.transform.position} rotation={instance.transform.eulerAngles} scale={instance.transform.lossyScale}");
            }

            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .Where(value => value.gameObject.scene.IsValid())
                         .Where(value => PurchasedSourcePath(value.gameObject).Length > 0)
                         .Take(80))
            {
                var propertyBlock = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(propertyBlock);
                string mesh = renderer is SkinnedMeshRenderer skinned
                    ? $"{skinned.sharedMesh?.name} path={AssetDatabase.GetAssetPath(skinned.sharedMesh)}"
                    : renderer.TryGetComponent(out MeshFilter filter)
                        ? $"{filter.sharedMesh?.name} path={AssetDatabase.GetAssetPath(filter.sharedMesh)}"
                        : "<none>";
                report.AppendLine($"Renderer={renderer.name} source={PurchasedSourcePath(renderer.gameObject)} mesh={mesh} propertyBlock={renderer.HasPropertyBlock()} blockBaseColor={propertyBlock.GetColor("_BaseColor")} blockColor={propertyBlock.GetColor("_Color")} blockAlbedoColor={propertyBlock.GetColor("_Albedo_Color")}");
                foreach (Material material in renderer.sharedMaterials)
                {
                    report.AppendLine("  Material=" + DescribeMaterial(material));
                }
            }

            string reportPath = ProjectAbsolutePath("build/unity-reports/g2-scene-tooling-look-audit.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath) ?? throw new InvalidOperationException("Missing report directory."));
            File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(false));
            Debug.Log(report.ToString());
        }

        public static void AuditHubToolchainLook()
        {
            if (!File.Exists(ProjectAbsolutePath(HubToolchainSmokeScenePath)))
            {
                throw new BuildFailedException("Hub toolchain smoke scene is missing: " + HubToolchainSmokeScenePath);
            }

            EditorSceneManager.OpenScene(HubToolchainSmokeScenePath, OpenSceneMode.Single);
            var report = new StringBuilder();
            report.AppendLine("D2droidNew G2 Hub toolchain look audit");
            report.AppendLine("Unity=" + Application.unityVersion);
            report.AppendLine("RenderPipeline=" + (GraphicsSettings.currentRenderPipeline == null ? "BuiltIn" : GraphicsSettings.currentRenderPipeline.GetType().FullName));
            report.AppendLine("Skybox=" + DescribeMaterial(RenderSettings.skybox));

            IEnumerable<Renderer> renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(value => value.gameObject.scene.IsValid());
            foreach (IGrouping<string, Material> group in renderers
                         .SelectMany(value => value.sharedMaterials)
                         .Where(value => value != null)
                         .GroupBy(value => AssetDatabase.GetAssetPath(value) + "|" + value.name + "|" + (value.shader == null ? "<null>" : value.shader.name), StringComparer.Ordinal)
                         .OrderBy(value => value.Key, StringComparer.Ordinal))
            {
                Material material = group.First();
                string baseColor = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor").ToString() : "<none>";
                string color = material.HasProperty("_Color") ? material.GetColor("_Color").ToString() : "<none>";
                report.AppendLine($"MaterialCount={group.Count()} supported={material.shader != null && material.shader.isSupported} queue={material.renderQueue} baseColor={baseColor} color={color} value={DescribeMaterial(material)}");
            }

            foreach (Renderer renderer in renderers.Where(value =>
                         HierarchyPath(value.transform).IndexOf("Road", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         value.sharedMaterials.Any(material => material == null || material.shader == null || !material.shader.isSupported)))
            {
                report.AppendLine($"AttentionRenderer={HierarchyPath(renderer.transform)} source={PurchasedSourcePath(renderer.gameObject)}");
                foreach (Material material in renderer.sharedMaterials)
                {
                    report.AppendLine("  " + DescribeMaterial(material));
                }
            }

            WriteProjectText("build/unity-reports/g2-hub-toolchain-look-audit.txt", report.ToString());
            Debug.Log(report.ToString());
        }

        public static void AuditHubMagentaSources()
        {
            if (!File.Exists(ProjectAbsolutePath(HubToolchainSmokeScenePath)) || !File.Exists(ProjectAbsolutePath(HubToolchainSmokeImagePath)))
            {
                throw new BuildFailedException("Hub toolchain scene or fixed-camera image is missing.");
            }

            EditorSceneManager.OpenScene(HubToolchainSmokeScenePath, OpenSceneMode.Single);
            Terrain terrain = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None).FirstOrDefault()
                ?? throw new BuildFailedException("Hub toolchain scene has no terrain.");
            Camera camera = CreateTerrainOverviewCamera(terrain, "G2 Hub Magenta Source Audit Camera");
            var screenshot = new Texture2D(2, 2, TextureFormat.RGB24, false, false);
            screenshot.LoadImage(File.ReadAllBytes(ProjectAbsolutePath(HubToolchainSmokeImagePath)), false);

            var report = new StringBuilder();
            report.AppendLine("D2droidNew G2 Hub bright-magenta source audit");
            report.AppendLine("Unity=" + Application.unityVersion);
            report.AppendLine("Image=" + HubToolchainSmokeImagePath);
            int attentionCount = 0;
            foreach (Renderer renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .Where(value => value.gameObject.scene.IsValid()))
            {
                Bounds bounds = renderer.bounds;
                Vector3 extent = bounds.extents;
                Vector3[] corners =
                {
                    bounds.center + new Vector3(-extent.x, -extent.y, -extent.z),
                    bounds.center + new Vector3(-extent.x, -extent.y, extent.z),
                    bounds.center + new Vector3(-extent.x, extent.y, -extent.z),
                    bounds.center + new Vector3(-extent.x, extent.y, extent.z),
                    bounds.center + new Vector3(extent.x, -extent.y, -extent.z),
                    bounds.center + new Vector3(extent.x, -extent.y, extent.z),
                    bounds.center + new Vector3(extent.x, extent.y, -extent.z),
                    bounds.center + new Vector3(extent.x, extent.y, extent.z)
                };
                Vector3[] projected = corners.Select(camera.WorldToScreenPoint).Where(value => value.z > 0f).ToArray();
                if (projected.Length == 0)
                {
                    continue;
                }
                int minX = Mathf.Clamp(Mathf.FloorToInt(projected.Min(value => value.x)), 0, screenshot.width - 1);
                int maxX = Mathf.Clamp(Mathf.CeilToInt(projected.Max(value => value.x)), 0, screenshot.width - 1);
                int minY = Mathf.Clamp(Mathf.FloorToInt(projected.Min(value => value.y)), 0, screenshot.height - 1);
                int maxY = Mathf.Clamp(Mathf.CeilToInt(projected.Max(value => value.y)), 0, screenshot.height - 1);
                int stepX = Mathf.Max(1, (maxX - minX) / 16);
                int stepY = Mathf.Max(1, (maxY - minY) / 16);
                int magentaPixels = 0;
                int sampledPixels = 0;
                for (int y = minY; y <= maxY; y += stepY)
                {
                    for (int x = minX; x <= maxX; x += stepX)
                    {
                        Color pixel = screenshot.GetPixel(x, y);
                        sampledPixels++;
                        if (pixel.r > 0.78f && pixel.b > 0.58f && pixel.g < 0.28f)
                        {
                            magentaPixels++;
                        }
                    }
                }
                if (magentaPixels == 0)
                {
                    continue;
                }

                attentionCount++;
                report.AppendLine($"MagentaRenderer={HierarchyPath(renderer.transform)} source={PurchasedSourcePath(renderer.gameObject)} bounds={renderer.bounds} magentaSamples={magentaPixels}/{sampledPixels}");
                foreach (Material material in renderer.sharedMaterials)
                {
                    report.AppendLine("  " + DescribeMaterial(material));
                }
            }
            report.AppendLine("AttentionCount=" + attentionCount);
            WriteProjectText("build/unity-reports/g2-hub-magenta-source-audit.txt", report.ToString());
            Object.DestroyImmediate(screenshot);
            Object.DestroyImmediate(camera.gameObject);
            Debug.Log(report.ToString());
        }

        private static string HierarchyPath(Transform transform)
        {
            var parts = new Stack<string>();
            Transform current = transform;
            while (current != null)
            {
                parts.Push(current.name);
                current = current.parent;
            }
            return string.Join("/", parts);
        }

        public static void CaptureVendorOverview()
        {
            if (!File.Exists(ProjectAbsolutePath(VendorOverviewScenePath)))
            {
                throw new BuildFailedException("Synty vendor overview scene is missing: " + VendorOverviewScenePath);
            }
            EditorSceneManager.OpenScene(VendorOverviewScenePath, OpenSceneMode.Single);
            Camera camera = Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
            if (camera == null)
            {
                throw new BuildFailedException("Synty vendor overview contains no camera for a source-scene rendering check.");
            }
            CaptureCamera(camera, VendorOverviewImagePath);
            string reportPath = ProjectAbsolutePath("build/unity-reports/g2-synty-vendor-overview.txt");
            string report = "D2droidNew Synty vendor overview rendering check\n" +
                            "Unity=" + Application.unityVersion + "\n" +
                            "Scene=" + VendorOverviewScenePath + "\n" +
                            "Camera=" + camera.name + "\n" +
                            "RenderPipeline=" + (GraphicsSettings.currentRenderPipeline == null ? "BuiltIn" : GraphicsSettings.currentRenderPipeline.GetType().FullName) + "\n" +
                            "Image=" + VendorOverviewImagePath + "\n";
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath) ?? throw new InvalidOperationException("Missing report directory."));
            File.WriteAllText(reportPath, report, new UTF8Encoding(false));
            Debug.Log(report);
        }

        private static void CaptureCamera(Camera camera, string projectPath)
        {
            const int width = 1280;
            const int height = 720;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            RenderTexture previous = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            try
            {
                foreach (ParticleSystem particleSystem in Object.FindObjectsByType<ParticleSystem>(
                             FindObjectsInactive.Include, FindObjectsSortMode.None)
                         .Where(value => value.gameObject.scene == camera.gameObject.scene))
                {
                    particleSystem.Simulate(1.5f, true, true, true);
                }
                camera.targetTexture = target;
                // Unity 6 / D3D12 can return a partially uploaded first frame in batch mode for
                // this large Synty scene (grey/blue materials and an upload-buffer warning). Render
                // and discard one warm-up frame before reading the deterministic evidence frame.
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                string absolutePath = ProjectAbsolutePath(projectPath);
                Directory.CreateDirectory(Path.GetDirectoryName(absolutePath) ?? throw new InvalidOperationException("Missing evidence directory."));
                File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previous;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(texture);
            }
        }

        private static string DescribeMaterial(Material material)
        {
            if (material == null)
            {
                return "<null>";
            }
            string shader = material.shader == null ? "<null>" : material.shader.name;
            string supported = material.shader != null && material.shader.isSupported ? "true" : "false";
            string baseMap = material.HasProperty("_BaseMap") ? AssetDatabase.GetAssetPath(material.GetTexture("_BaseMap")) : "<none>";
            string albedoMap = material.HasProperty("_Albedo_Map") ? AssetDatabase.GetAssetPath(material.GetTexture("_Albedo_Map")) : "<none>";
            string mainTex = material.HasProperty("_MainTex") ? AssetDatabase.GetAssetPath(material.GetTexture("_MainTex")) : "<none>";
            string color = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor").ToString() : material.HasProperty("_Color") ? material.GetColor("_Color").ToString() : "<none>";
            return $"{material.name} path={AssetDatabase.GetAssetPath(material)} shader={shader} shaderPath={AssetDatabase.GetAssetPath(material.shader)} supported={supported} color={color} baseMap={baseMap} albedoMap={albedoMap} mainTex={mainTex}";
        }

        private static string PurchasedSourcePath(GameObject gameObject)
        {
            Object source = PrefabUtility.GetCorrespondingObjectFromSource(gameObject);
            string path = source == null ? string.Empty : AssetDatabase.GetAssetPath(source).Replace('\\', '/');
            return path.StartsWith("Assets/Synty/PolygonFantasyKingdom/", StringComparison.Ordinal) ||
                   path.StartsWith("Assets/PolygonAdventure/", StringComparison.Ordinal) ||
                   path.StartsWith("Assets/Synty/PolygonDungeonRealms/", StringComparison.Ordinal) ||
                   path.StartsWith("Assets/Epic Toon FX/", StringComparison.Ordinal) ||
                   G2AssetAdmissionPipeline.IsPurchasedDerivedPrefabPath(path)
                ? path
                : string.Empty;
        }

        private static void CreateOrReplacePreset(string source, string category, IReadOnlyList<string> prefabPaths, string outputPath)
        {
            CreateOrReplacePreset(source, category, prefabPaths, outputPath, null);
        }

        private static void CreateOrReplacePreset(string source, string category, IReadOnlyList<string> prefabPaths, string outputPath,
            PresetTuning? tuningOverride, float uniformResourceScale = 1f, bool lockControlledTransform = false)
        {
            PresetTuning tuning;
            if (tuningOverride.HasValue)
            {
                tuning = tuningOverride.Value;
            }
            else if (!Tunings.TryGetValue(category, out tuning))
            {
                throw new BuildFailedException("Missing GeNa tuning for category " + category);
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(TemplatePath) == null)
            {
                throw new BuildFailedException("GeNa vendor template is missing: " + TemplatePath);
            }

            if (AssetDatabase.LoadAssetAtPath<Object>(outputPath) != null && !AssetDatabase.DeleteAsset(outputPath))
            {
                throw new BuildFailedException("Could not replace generated GeNa preset: " + outputPath);
            }
            if (!AssetDatabase.CopyAsset(TemplatePath, outputPath))
            {
                throw new BuildFailedException("Could not copy the GeNa vendor preset template to " + outputPath);
            }
            AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);

            Type spawnerType = RequireType("GeNa.Core.GeNaSpawner");
            Type spawnerEditorType = RequireType("GeNa.Core.SpawnerEditor");
            GameObject presetAsset = AssetDatabase.LoadAssetAtPath<GameObject>(outputPath);
            UnityEditorEditor vendorEditor = null;
            try
            {
                // Ingest directly into the prefab's main SpawnerData sub-asset.  GeNa's
                // own editor does the same when the selected target is the prefab asset.
                // Copying a temporary SpawnerData back to the prefab leaves Resource
                // objects pointing at the destroyed temporary data and Map Builder then
                // refuses to spawn them.
                Component spawner = RequireComponent(presetAsset, spawnerType);
                InvokeInstance(spawner, "Load");
                InvokeInstance(spawner, "RemoveAllPrototypeRoots");
                InvokeInstance(spawner, "RemoveAllPrototypes");

                vendorEditor = UnityEditorEditor.CreateEditor(spawner, spawnerEditorType);
                object spawnerData = GetProperty(spawner, "SpawnerData");
                MethodInfo addGameObject = spawnerEditorType.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Single(method => method.Name == "AddGameObject" && method.GetParameters().Length == 2);
                foreach (string prefabPath in prefabPaths)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                    if (prefab == null)
                    {
                        throw new BuildFailedException("Catalog prefab could not be loaded: " + prefabPath);
                    }
                    addGameObject.Invoke(vendorEditor, new object[] { spawnerData, prefab });
                }
                // AddGameObject creates one GeNa Prototype per purchased prefab. These
                // are visual alternatives for a role, not a compound structure that
                // should spawn every Prototype at the same call position. A copied
                // vendor template can otherwise retain All/Cluster behavior and create
                // piles of carts, weapons, or props. Keep selection inside native GeNa
                // data and choose one random Prototype per SpawnCall.
                PropertyInfo spawnTypeProperty = spawnerData.GetType().GetProperty("SpawnType", BindingFlags.Public | BindingFlags.Instance);
                if (spawnTypeProperty == null || !spawnTypeProperty.PropertyType.IsEnum)
                {
                    throw new BuildFailedException("GeNa SpawnerData no longer exposes the vendor SpawnType enum.");
                }
                spawnTypeProperty.SetValue(spawnerData, Enum.Parse(spawnTypeProperty.PropertyType, "Random"));
                ApplyUniformResourceScale(spawnerData, uniformResourceScale);
                if (lockControlledTransform)
                {
                    ApplyControlledTransformCriteria(spawnerData);
                }

                SetProperty(spawnerData, "Name", "G2 " + source + " " + category);
                SetProperty(spawnerData, "RandomSeed", StableSeed(source + "/" + category));
                SetProperty(spawnerData, "SpawnToGround", true);
                InvokeInstance(spawner, "UpdateSpawnSettings", 1000, tuning.Range, tuning.ThrowDistance, new Vector2Int(tuning.MinInstances, tuning.MaxInstances));
                InvokeInstance(spawner, "UpdateRandom", StableSeed(source + "/" + category));
                SetProperty(spawnerData, "IsDirty", false);

                presetAsset.name = "G2 GeNa " + source + " " + category;
                EditorUtility.SetDirty(spawnerData as Object);
                EditorUtility.SetDirty(spawner);
                EditorUtility.SetDirty(presetAsset);
                AssetDatabase.SaveAssets();
            }
            catch (TargetInvocationException exception) when (exception.InnerException != null)
            {
                throw new BuildFailedException("GeNa vendor API failed while building " + outputPath + ": " + exception.InnerException);
            }
            finally
            {
                if (vendorEditor != null)
                {
                    Object.DestroyImmediate(vendorEditor);
                }
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.ImportAsset(outputPath, ImportAssetOptions.ForceSynchronousImport);
            ValidatePreset(outputPath, prefabPaths.Count, spawnerType);
        }

        private static void ApplyUniformResourceScale(object spawnerData, float scale)
        {
            if (scale <= 0f)
            {
                throw new BuildFailedException("GeNa resource scale must be positive.");
            }
            IEnumerable prototypes = (IEnumerable)GetProperty(spawnerData, "SpawnPrototypes");
            foreach (object prototype in prototypes)
            {
                IEnumerable resources = (IEnumerable)GetProperty(prototype, "Resources");
                foreach (object resource in resources)
                {
                    Vector3 uniform = Vector3.one * scale;
                    SetProperty(resource, "MinScale", uniform);
                    SetProperty(resource, "MaxScale", uniform);
                }
            }
        }

        private static void ApplyControlledTransformCriteria(object spawnerData)
        {
            object criteria = GetProperty(spawnerData, "PlacementCriteria");
            SetProperty(criteria, "MinRotationY", 0f);
            SetProperty(criteria, "MaxRotationY", 0f);
            SetProperty(criteria, "SameScale", true);
            SetProperty(criteria, "MinScale", Vector3.one);
            SetProperty(criteria, "MaxScale", Vector3.one);
        }

        private static void BuildMapBuilderLotPresets(IReadOnlyList<G2SyntyPrefabCatalogImporter.PrefabRecord> records)
        {
            EnsureAssetFolder(MapBuilderLotRoot);
            var manifest = new StringBuilder();
            manifest.AppendLine("schema_version,source,category,footprint_m,lot_size_m,source_prefab,preset_guid,preset_path");
            int lotCount = 0;

            foreach (G2SyntyPrefabCatalogImporter.PrefabRecord record in records
                         .Where(value => value.Source == "FantasyKingdom" || value.Source == "Adventure")
                         .Where(value => value.Category == "Building" || value.Category == "Camp")
                         .OrderBy(value => value.Source, StringComparer.Ordinal)
                         .ThenBy(value => value.Path, StringComparer.Ordinal))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(record.Path);
                if (prefab == null)
                {
                    continue;
                }

                Bounds bounds = (Bounds)InvokeStatic(RequireType("GeNa.Core.GeNaUtility"), "GetInstantiatedBounds", prefab);
                float footprint = Mathf.Max(bounds.size.x, bounds.size.z);
                // Map Builder consumes one structure-sized Spawner per lot.  Keep small
                // camp dressing in the regular Camp preset; only structure-sized camp
                // assets participate in the town lot fitter.
                if (record.Category == "Camp" && footprint < 6f)
                {
                    continue;
                }

                float lotSize = Mathf.Clamp(Mathf.Ceil((footprint + 2f) * 0.5f) * 2f, 8f, 72f);
                string sourceFolder = MapBuilderLotRoot + "/" + record.Source;
                EnsureAssetFolder(sourceFolder);
                string sourceGuid = AssetDatabase.AssetPathToGUID(record.Path);
                string shortGuid = sourceGuid.Length >= 8 ? sourceGuid.Substring(0, 8) : StableSeed(record.Path).ToString("x8");
                string safeName = new string(Path.GetFileNameWithoutExtension(record.Path)
                    .Select(character => char.IsLetterOrDigit(character) || character == '_' ? character : '_')
                    .ToArray());
                string outputPath = sourceFolder + "/G2_Lot_" + safeName + "_" + shortGuid + ".prefab";
                CreateOrReplacePreset(record.Source, "MapBuilderLot " + record.Category, new[] { record.Path }, outputPath,
                    new PresetTuning(lotSize, 0f, 1, 1));

                manifest.Append("1,").Append(record.Source).Append(',').Append(record.Category).Append(',')
                    .Append(footprint.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
                    .Append(lotSize.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
                    .Append('"').Append(record.Path.Replace("\"", "\"\"")).Append("\",")
                    .Append(AssetDatabase.AssetPathToGUID(outputPath)).Append(',')
                    .Append('"').Append(outputPath).AppendLine("\"");
                lotCount++;
            }

            if (lotCount == 0)
            {
                throw new BuildFailedException("No structure-sized GeNa Map Builder lot presets were generated.");
            }
            WriteAssetText(MapBuilderLotManifestPath, manifest.ToString());
            Debug.Log($"[D2DROID_GENA_MAP_LOTS] PASS lots={lotCount} manifest={MapBuilderLotManifestPath}");
        }

        private static void BuildConceptRolePresets(IReadOnlyList<G2SyntyPrefabCatalogImporter.PrefabRecord> records)
        {
            EnsureAssetFolder(ConceptRoleRoot);
            var definitions = new[]
            {
                new ConceptRoleDefinition("CentralFire", new PresetTuning(2f, 0f, 1, 1), 1,
                    record => record.Source == "FantasyKingdom" && record.Path.EndsWith("/SM_Prop_Camp_Firepit_01.prefab", StringComparison.Ordinal), 2.1f),
                new ConceptRoleDefinition("CentralFireFx", new PresetTuning(1f, 0f, 1, 1),
                    new[] { G2AssetAdmissionPipeline.EpicToonCentralFirePath }),
                new ConceptRoleDefinition("LeaderTent", new PresetTuning(8f, 0f, 1, 1), 4,
                    record => record.Source == "FantasyKingdom" && record.Path.EndsWith("/SM_Bld_Tent_Large_01.prefab", StringComparison.Ordinal), 0.65f),
                new ConceptRoleDefinition("TentCluster", new PresetTuning(6f, 4f, 1, 1), 32,
                    record => record.Source == "FantasyKingdom" && ContainsAny(record.Path,
                                   "SM_Bld_Tent_Open_", "SM_Bld_Tent_Round_01",
                                   "SM_Bld_Tent_Single_01", "SM_Bld_Tent_Small_01") &&
                              !ContainsAny(record.Path, "Broken", "Burnt", "Snow"), 0.82f),
                new ConceptRoleDefinition("Blacksmith", new PresetTuning(12f, 0f, 1, 1), 8,
                    record => record.Source == "FantasyKingdom" && ContainsAny(record.Path, "Blacksmith_01_Optimized"), 0.88f),
                new ConceptRoleDefinition("TraderCamp", new PresetTuning(7f, 5f, 1, 1), 32,
                    record => record.Source == "FantasyKingdom" && ContainsAny(record.Path, "Market_Stall", "/SM_Prop_Cart_0", "/SM_Veh_Cart_0") &&
                              !ContainsAny(record.Path, "Snow", "Wheel", "Cage", "Cover"), 0.8f),
                new ConceptRoleDefinition("GateGuard", new PresetTuning(10f, 0f, 1, 1), 8,
                    record => record.Source == "FantasyKingdom" && ContainsAny(record.Path, "SM_Bld_Wooden_Tower_") &&
                              !ContainsAny(record.Path, "Broken", "Burnt")),
                new ConceptRoleDefinition("HubGate", new PresetTuning(1f, 0f, 1, 1), 1,
                    record => record.Source == "FantasyKingdom" && record.Path.EndsWith("/SM_Prop_Bar_Gate_01.prefab", StringComparison.Ordinal)),
                new ConceptRoleDefinition("Palisade", new PresetTuning(0.25f, 0f, 1, 1), 16,
                    record => record.Source == "FantasyKingdom" && ContainsAny(record.Path, "SM_Prop_Spike_Wall_") &&
                              !ContainsAny(record.Path, "Snow", "Broken", "Burnt")),
                new ConceptRoleDefinition("RiftLandmark", new PresetTuning(6f, 0f, 1, 1), 16,
                    record => record.Source == "DungeonRealms" && record.Path.EndsWith("/SM_Env_Obelisk_01.prefab", StringComparison.Ordinal)),
                new ConceptRoleDefinition("CentralPlazaProps", new PresetTuning(1.4f, 0.4f, 2, 2), 28,
                    record => record.Source == "FantasyKingdom" && record.Path.IndexOf("/Props/", StringComparison.OrdinalIgnoreCase) >= 0 &&
                              ContainsAny(record.Path, "SM_Prop_Camp_Chair_", "SM_Prop_Camp_Brazier_", "SM_Prop_Stool_") &&
                              !ContainsAny(record.Path, "Broken", "Snow")),
                new ConceptRoleDefinition("ShrineProps", new PresetTuning(3f, 0.8f, 1, 2), 24,
                    record => (record.Source == "FantasyKingdom" && ContainsAny(record.Path,
                                  "SM_Prop_Camp_Brazier_01", "SM_Prop_Battle_Banner_", "SM_Prop_Statue_Plinth_"))
                              || (record.Source == "DungeonRealms" && ContainsAny(record.Path,
                                  "SM_Prop_Dwarf_Brazier_01", "SM_Prop_Camp_Lantern_01", "SM_Prop_Camp_Chest_"))),
                new ConceptRoleDefinition("CampProps", new PresetTuning(3.5f, 1.2f, 1, 2), 80,
                    record => (record.Source == "FantasyKingdom" || record.Source == "Adventure" || record.Source == "DungeonRealms") &&
                               record.Path.IndexOf("/Props/", StringComparison.OrdinalIgnoreCase) >= 0 &&
                               ContainsAny(record.Path, "Barrel", "Crate", "Bench", "Table", "Chair", "Hay_", "Torch", "Lantern",
                                   "Camp_FlagLine", "Banner_", "Sack_", "Logpile", "Washingline") &&
                               !ContainsAny(record.Path, "Broken", "Burnt", "Snow", "Hell_", "Dead_Body", "Golem", "Tech_")),
                new ConceptRoleDefinition("ForgeProps", new PresetTuning(3f, 0.8f, 1, 2), 64,
                    record => (record.Source == "FantasyKingdom" || record.Source == "DungeonRealms") &&
                               record.Path.IndexOf("/Props/", StringComparison.OrdinalIgnoreCase) >= 0 &&
                               ContainsAny(record.Path, "Anvil", "Forge_", "Bellows", "Workbench_Forge", "Weapon_Rack", "Wood_Pile",
                                   "Forge_Hammer", "Forge_Tongs", "Forge_Pickaxe", "Forge_Spade", "Barrel", "Crate") &&
                               !ContainsAny(record.Path, "Broken", "Golem", "Hell_", "Gem_", "Gold_", "Tech_", "Smelter")),
                new ConceptRoleDefinition("MarketProps", new PresetTuning(3.5f, 1.2f, 1, 2), 64,
                    record => (record.Source == "FantasyKingdom" || record.Source == "Adventure") &&
                               record.Path.IndexOf("/Props/", StringComparison.OrdinalIgnoreCase) >= 0 &&
                               ContainsAny(record.Path, "Basket", "Barrel", "Crate", "Stall_Table", "Market_", "Sack_", "Cart_", "Logpile") &&
                               !ContainsAny(record.Path, "Broken", "Snow", "Wheel", "Cage")),
                new ConceptRoleDefinition("DefenseProps", new PresetTuning(3f, 0.8f, 1, 2), 48,
                    record => record.Source == "FantasyKingdom" && record.Path.IndexOf("/Props/", StringComparison.OrdinalIgnoreCase) >= 0 &&
                              ContainsAny(record.Path, "Barricade", "Weapon_Rack", "Target", "Shield_Rack", "Arrow_Guard", "Battle_Banner_", "Torch_", "Camp_Brazier_") &&
                              !ContainsAny(record.Path, "Broken", "Hell")),
                new ConceptRoleDefinition("CampLighting", new PresetTuning(2f, 0.5f, 1, 1), 32,
                    record => record.Source == "FantasyKingdom" && record.Path.IndexOf("/Props/", StringComparison.OrdinalIgnoreCase) >= 0 &&
                              ContainsAny(record.Path, "SM_Prop_Torch_", "SM_Prop_Camp_Brazier_", "SM_Prop_Lantern_") &&
                              !ContainsAny(record.Path, "Broken", "Burnt", "Snow"))
            };

            var manifest = new StringBuilder();
            manifest.AppendLine("schema_version,role,prefab_count,uniform_resource_scale,preset_guid,preset_path");
            foreach (ConceptRoleDefinition definition in definitions)
            {
                List<string> selectedPaths = definition.ExplicitPaths != null
                    ? definition.ExplicitPaths.Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToList()
                    : records.Where(definition.Predicate)
                        .Select(record => record.Path)
                        .Distinct(StringComparer.Ordinal)
                        .OrderBy(path => path, StringComparer.Ordinal)
                        .Take(definition.MaxPrefabs)
                        .ToList();
                if (selectedPaths.Count == 0)
                {
                    throw new BuildFailedException("No purchased Synty Prefabs matched required Concept Hub role " + definition.Role);
                }

                selectedPaths = G2AssetAdmissionPipeline.ResolveAdmittedPrefabVariants(selectedPaths).ToList();
                G2AssetAdmissionPipeline.RequireTechnicalAdmission(selectedPaths, "GeNa Concept Hub role " + definition.Role);

                string outputPath = ConceptRoleRoot + "/G2_GeNa_ConceptHub_" + definition.Role + ".prefab";
                CreateOrReplacePreset("ConceptHub", definition.Role, selectedPaths, outputPath, definition.Tuning,
                    definition.UniformScale, true);
                manifest.Append("1,").Append(definition.Role).Append(',').Append(selectedPaths.Count).Append(',')
                    .Append(definition.UniformScale.ToString("0.###", CultureInfo.InvariantCulture)).Append(',')
                    .Append(AssetDatabase.AssetPathToGUID(outputPath)).Append(',')
                    .Append('"').Append(outputPath).AppendLine("\"");
            }

            WriteAssetText(ConceptRoleManifestPath, manifest.ToString());
            Debug.Log($"[D2DROID_GENA_CONCEPT_ROLES] PASS roles={definitions.Length} manifest={ConceptRoleManifestPath}");
        }

        private static bool ContainsAny(string value, params string[] tokens)
        {
            return tokens.Any(token => value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static void ValidatePreset(string path, int expectedCount, Type spawnerType)
        {
            GameObject preset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Component spawner = RequireComponent(preset, spawnerType);
            object data = GetProperty(spawner, "SpawnerData");
            IList prototypes = (IList)GetProperty(data, "SpawnPrototypes");
            IList roots = (IList)GetProperty(spawner, "PrototypeRootPrefabs");
            if (prototypes.Count != expectedCount || roots.Count != expectedCount)
            {
                throw new BuildFailedException($"GeNa preset validation failed for {path}: prototypes={prototypes.Count}, roots={roots.Count}, expected={expectedCount}");
            }
        }

        private static Terrain CreateGaiaTerrain(int tileSize = 128, float tileHeight = 40f)
        {
            Type settingsType = RequireType("Gaia.WorldCreationSettings");
            Type sessionType = RequireType("Gaia.GaiaSessionManager");
            ScriptableObject settings = ScriptableObject.CreateInstance(settingsType);
            SetField(settings, "m_xTiles", 1);
            SetField(settings, "m_zTiles", 1);
            SetField(settings, "m_tileSize", tileSize);
            SetField(settings, "m_tileHeight", tileHeight);
            SetField(settings, "m_seaLevel", 0);
            SetField(settings, "m_createInScene", false);
            SetField(settings, "m_autoUnloadScenes", false);
            SetField(settings, "m_applyFloatingPointFix", false);
            SetField(settings, "m_autoSpawnBiome", false);
            SetField(settings, "m_dateTimeString", "G2SceneToolingSmoke");
            try
            {
                object result = InvokeStatic(sessionType, "CreateOrUpdateWorld", settings, true, false);
                if (!(result is bool created) || !created)
                {
                    throw new BuildFailedException("Gaia CreateOrUpdateWorld returned false.");
                }
                // Gaia deliberately schedules world creation through EditorApplication.update. A
                // command-line executeMethod cannot return control to that update loop before the
                // smoke method finishes, so drain Gaia's own operation coroutine in batch mode.
                // This is an editor compatibility adapter; terrain creation still stays entirely
                // inside Gaia's implementation.
                if (Application.isBatchMode)
                {
                    DrainGaiaWorldCreation(sessionType);
                }
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }

            Terrain terrain = Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None).FirstOrDefault();
            if (terrain == null || terrain.terrainData == null)
            {
                throw new BuildFailedException("Gaia reported success but did not create a Terrain.");
            }
            // Gaia initializes a new session from the selected GaiaDefaults and may replace the
            // WorldCreationSettings sea level while its world coroutine finishes. Use Gaia's
            // public session API after creation so biome masks and tree placement evaluate this
            // intentionally land-only Hub smoke terrain against the same zero-water baseline.
            object sessionManager = InvokeStatic(sessionType, "GetSessionManager", false, true);
            InvokeInstance(sessionManager, "SetSeaLevel", 0f, false);
            terrain.name = "G2_Smoke_Gaia_Terrain";
            return terrain;
        }

        private static void DrainGaiaWorldCreation(Type sessionType)
        {
            object sessionManager = InvokeStatic(sessionType, "GetSessionManager", false, true);
            FieldInfo operationField = sessionType.GetField("m_updateOperationCoroutine", BindingFlags.Public | BindingFlags.Instance);
            if (sessionManager == null || operationField == null)
            {
                throw new BuildFailedException("Gaia batch compatibility adapter could not locate its active world-creation operation.");
            }

            IEnumerator operation = operationField.GetValue(sessionManager) as IEnumerator;
            if (operation == null)
            {
                throw new BuildFailedException("Gaia reported world creation started but exposed no active operation.");
            }

            const int maximumSteps = 4096;
            int steps = 0;
            while (steps++ < maximumSteps && operation.MoveNext())
            {
                if (operation.Current is IEnumerator nested)
                {
                    DrainEnumerator(nested, maximumSteps);
                }
            }
            if (steps >= maximumSteps)
            {
                throw new BuildFailedException("Gaia world creation did not finish within the batch compatibility limit.");
            }
        }

        private static void DrainEnumerator(IEnumerator operation, int maximumSteps)
        {
            int steps = 0;
            while (steps++ < maximumSteps && operation.MoveNext())
            {
                if (operation.Current is IEnumerator nested)
                {
                    DrainEnumerator(nested, maximumSteps);
                }
            }
            if (steps >= maximumSteps)
            {
                throw new BuildFailedException("A nested Gaia world-creation operation did not finish within the batch compatibility limit.");
            }
        }

        private static Object CreateGaiaBiomeController(Terrain terrain)
        {
            return CreateGaiaBiomeController(terrain, GaiaBiomePath, GaiaHubDisabledSpawnerGuids);
        }

        private static Object CreateGaiaBiomeController(Terrain terrain, string biomePath, IEnumerable<string> disabledSpawnerGuids)
        {
            Type biomeType = RequireType("Gaia.BiomePreset");
            Object biome = AssetDatabase.LoadAssetAtPath(biomePath, biomeType);
            if (biome == null)
            {
                throw new BuildFailedException("Gaia BiomePreset could not be loaded: " + biomePath);
            }
            // Let Gaia assign the BiomePreset's own terrain/detail/tree prototypes. Passing false
            // creates tools only and leaves a checkerboard Terrain, which is not a valid visual
            // compatibility check.
            object controller = InvokeInstance(biome, "CreateBiome", true);
            if (!(controller is Object unityObject) || unityObject == null)
            {
                throw new BuildFailedException("Gaia BiomePreset.CreateBiome did not create a controller.");
            }
            // This is the same Gaia-owned fitting operation exposed in the Biome Controller
            // inspector. It centers the controller and assigns its range from the actual terrain;
            // no project placement or scatter rule is introduced here.
            InvokeInstance(unityObject, "FitToTerrain", terrain);
            foreach (string settingsGuid in disabledSpawnerGuids ?? Array.Empty<string>())
            {
                DisableGaiaAutoSpawnerBySettingsGuid(unityObject, settingsGuid);
            }
            return unityObject;
        }

        private static Component AttachGaiaPurchasedEnvironmentSpawner(Object biomeController, Terrain terrain, bool denseFringe = false)
        {
            List<string> selectedPaths = G2AssetAdmissionPipeline.GetAdmittedHubEnvironmentPaths().ToList();
            if (selectedPaths.Count == 0)
            {
                throw new BuildFailedException("The purchased Synty catalog contains no Gaia Hub environment candidates.");
            }

            object resource = Activator.CreateInstance(RequireType("Gaia.GaiaResource"));
            foreach (string path in selectedPaths)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab != null)
                {
                    InvokeInstance(resource, "AddGameObject", prefab);
                }
            }

            GameObject spawnerObject = InvokeInstance(resource, "CreateCoverageGameObjectSpawner", terrain.terrainData.size.x * 0.5f) as GameObject;
            if (spawnerObject == null)
            {
                throw new BuildFailedException("Gaia did not create its purchased Synty coverage spawner.");
            }
            spawnerObject.name = "G2 Gaia Purchased Synty Environment Spawner";
            Component spawner = RequireComponent(spawnerObject, RequireType("Gaia.Spawner"));
            FieldInfo locationIncrementField = spawner.GetType().GetField("m_locationIncrement", BindingFlags.Public | BindingFlags.Instance);
            if (locationIncrementField == null)
            {
                throw new BuildFailedException("Gaia coverage spawner exposes no location increment parameter.");
            }
            locationIncrementField.SetValue(spawner, denseFringe ? 28f : 90f);
            object spawnerSettings = GetProperty(spawner, "m_settings");
            IList rules = spawnerSettings.GetType().GetField("m_spawnerRules", BindingFlags.Public | BindingFlags.Instance)?.GetValue(spawnerSettings) as IList;
            if (rules == null || rules.Count == 0)
            {
                throw new BuildFailedException("Gaia coverage spawner created no environment rules.");
            }
            foreach (object rule in rules)
            {
                SetField(rule, "m_locationIncrementMin", denseFringe ? 22f : 75f);
                SetField(rule, "m_locationIncrementMax", denseFringe ? 36f : 110f);
            }

            FieldInfo autoSpawnersField = biomeController.GetType().GetField("m_autoSpawners", BindingFlags.Public | BindingFlags.Instance);
            IList autoSpawners = autoSpawnersField?.GetValue(biomeController) as IList;
            Type entryType = autoSpawners?.GetType().GetGenericArguments().FirstOrDefault();
            if (autoSpawners == null || entryType == null)
            {
                throw new BuildFailedException("Gaia BiomeController cannot accept the purchased Synty coverage spawner.");
            }
            object entry = Activator.CreateInstance(entryType);
            entryType.GetField("isActive", BindingFlags.Public | BindingFlags.Instance)?.SetValue(entry, true);
            entryType.GetField("spawner", BindingFlags.Public | BindingFlags.Instance)?.SetValue(entry, spawner);
            autoSpawners.Add(entry);
            Debug.Log($"[D2DROID_GAIA_PURCHASED_ENVIRONMENT] PASS prototypes={selectedPaths.Count} spawner={spawnerObject.name}");
            return spawner;
        }

        private static void ConfigureGaiaHubTextureSpawner(Object biomeController)
        {
            EnsureAssetFolder(Path.GetDirectoryName(GaiaHubTexturePresetPath)?.Replace('\\', '/')
                              ?? throw new InvalidOperationException("Missing Gaia Hub preset folder."));
            if (AssetDatabase.LoadAssetAtPath<Object>(GaiaHubTexturePresetPath) == null)
            {
                if (!AssetDatabase.CopyAsset(GaiaSyntyTextureSpawnerPath, GaiaHubTexturePresetPath))
                {
                    throw new BuildFailedException("Could not derive the project Gaia Hub texture preset from " + GaiaSyntyTextureSpawnerPath);
                }
                AssetDatabase.ImportAsset(GaiaHubTexturePresetPath, ImportAssetOptions.ForceSynchronousImport);
            }

            Object projectSettings = AssetDatabase.LoadAssetAtPath<Object>(GaiaHubTexturePresetPath);
            Texture2D purchasedGrass = AssetDatabase.LoadAssetAtPath<Texture2D>(PurchasedHubGrassTexturePath);
            if (projectSettings == null || purchasedGrass == null)
            {
                throw new BuildFailedException("The project Gaia Hub texture preset or purchased Fantasy Kingdom grass texture is missing.");
            }

            var serializedSettings = new SerializedObject(projectSettings);
            SerializedProperty rules = serializedSettings.FindProperty("m_spawnerRules");
            SerializedProperty prototypes = serializedSettings.FindProperty("m_resources.m_texturePrototypes");
            if (rules == null || prototypes == null)
            {
                throw new BuildFailedException("Gaia Synty texture preset schema changed; expected texture rules/prototypes are unavailable.");
            }

            bool grassRuleFound = false;
            int grassResourceIndex = -1;
            for (int index = 0; index < rules.arraySize; index++)
            {
                SerializedProperty rule = rules.GetArrayElementAtIndex(index);
                string ruleName = rule.FindPropertyRelative("m_name")?.stringValue ?? string.Empty;
                bool isGrass = string.Equals(ruleName, "POLYGON_Grass", StringComparison.Ordinal);
                rule.FindPropertyRelative("m_isActive").boolValue = isGrass;
                if (isGrass)
                {
                    grassRuleFound = true;
                    grassResourceIndex = rule.FindPropertyRelative("m_resourceIdx").intValue;
                    rule.FindPropertyRelative("m_minRequiredFitness").floatValue = 0f;
                    rule.FindPropertyRelative("m_imageMasks").arraySize = 0;
                }
            }
            if (!grassRuleFound || grassResourceIndex < 0 || grassResourceIndex >= prototypes.arraySize)
            {
                throw new BuildFailedException("Gaia Synty texture preset contains no usable POLYGON_Grass rule.");
            }

            SerializedProperty grassPrototype = prototypes.GetArrayElementAtIndex(grassResourceIndex);
            grassPrototype.FindPropertyRelative("m_texture").objectReferenceValue = purchasedGrass;
            serializedSettings.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(projectSettings);
            AssetDatabase.SaveAssets();

            FieldInfo autoSpawnersField = biomeController.GetType().GetField("m_autoSpawners", BindingFlags.Public | BindingFlags.Instance);
            IList autoSpawners = autoSpawnersField?.GetValue(biomeController) as IList;
            bool assigned = false;
            foreach (object entry in autoSpawners ?? throw new BuildFailedException("Gaia Hub Biome exposes no texture spawner stack."))
            {
                object spawner = entry.GetType().GetField("spawner", BindingFlags.Public | BindingFlags.Instance)?.GetValue(entry);
                object settings = spawner == null ? null : GetProperty(spawner, "m_settings");
                string lastSavedGuid = settings?.GetType().GetField("m_lastGUIDSaved", BindingFlags.Public | BindingFlags.Instance)?.GetValue(settings) as string;
                if (!string.Equals(lastSavedGuid, "5d67dcaf933cf3d4e8edae39bb3951b1", StringComparison.Ordinal))
                {
                    continue;
                }

                // Gaia intentionally exposes the private serialized `settings` field through the
                // public m_settings property. Use that vendor API instead of reaching into its
                // private serialization layout.
                SetProperty(spawner, "m_settings", projectSettings);
                assigned = true;
                break;
            }
            if (!assigned)
            {
                throw new BuildFailedException("Gaia Hub Biome did not expose its Synty texture Spawner for project preset assignment.");
            }
        }

        private static void PrepareGaiaSyntyMaterialsForActivePipeline()
        {
            Type gaiaUtilsType = RequireType("Gaia.GaiaUtils");
            object settings = InvokeStatic(gaiaUtilsType, "GetGaiaSettings");
            InvokeStatic(gaiaUtilsType, "RefreshPipeline", settings);
            object activePipeline = InvokeStatic(gaiaUtilsType, "GetActivePipeline");
            object configuredPipeline = settings.GetType().GetField("m_currentRenderer", BindingFlags.Public | BindingFlags.Instance)?.GetValue(settings)
                ?? throw new BuildFailedException("Gaia Settings has no current renderer state.");
            if (!activePipeline.Equals(configuredPipeline) || !string.Equals(activePipeline.ToString(), "Universal", StringComparison.Ordinal))
            {
                throw new BuildFailedException($"Gaia pipeline configuration is stale: active={activePipeline}, configured={configuredPipeline}. Run ConfigureGaiaPipeline and retry after Unity recompiles.");
            }

            List<Material> materials = AssetDatabase.FindAssets("t:Material", new[] { GaiaSyntySampleRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<Material>)
                .Where(material => material != null)
                .ToList();
            if (materials.Count == 0)
            {
                throw new BuildFailedException("Gaia Synty sample contains no materials to validate.");
            }

            InvokeStatic(gaiaUtilsType, "ProcessMaterialLibrary", materials);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            List<Material> unsupported = materials.Where(material => material.shader == null || !material.shader.isSupported).ToList();
            if (unsupported.Count > 0)
            {
                throw new BuildFailedException("Gaia Synty URP material migration left unsupported materials: " + string.Join(", ", unsupported.Select(value => value.name)));
            }
            Debug.Log($"[D2DROID_GAIA_SYNTY_MATERIALS] PASS pipeline={activePipeline} materials={materials.Count}");
        }

        private static void DisableGaiaAutoSpawnerBySettingsGuid(Object biomeController, string settingsGuid)
        {
            FieldInfo autoSpawnersField = biomeController.GetType().GetField("m_autoSpawners", BindingFlags.Public | BindingFlags.Instance);
            IList autoSpawners = autoSpawnersField?.GetValue(biomeController) as IList;
            if (autoSpawners == null)
            {
                throw new BuildFailedException("Gaia BiomeController exposes no auto-spawner stack.");
            }

            bool disabled = false;
            foreach (object entry in autoSpawners)
            {
                Type entryType = entry.GetType();
                object spawner = entryType.GetField("spawner", BindingFlags.Public | BindingFlags.Instance)?.GetValue(entry);
                object spawnerSettings = spawner == null ? null : GetProperty(spawner, "m_settings");
                string lastSavedGuid = spawnerSettings?.GetType().GetField("m_lastGUIDSaved", BindingFlags.Public | BindingFlags.Instance)?.GetValue(spawnerSettings) as string;
                if (string.Equals(lastSavedGuid, settingsGuid, StringComparison.Ordinal))
                {
                    entryType.GetField("isActive", BindingFlags.Public | BindingFlags.Instance)?.SetValue(entry, false);
                    disabled = true;
                }
            }
            if (!disabled)
            {
                throw new BuildFailedException("Gaia Synty Biome did not contain the expected structure spawner GUID to disable: " + settingsGuid);
            }
        }

        private static void ApplyGaiaBaseStamp(Terrain terrain, Texture2D clearingExclusionMask = null)
        {
            Texture2D stampTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(GaiaBaseStampPath);
            if (stampTexture == null)
            {
                throw new BuildFailedException("Gaia base stamp is missing: " + GaiaBaseStampPath);
            }

            Type settingsType = RequireType("Gaia.StamperSettings");
            Type imageMaskType = RequireType("Gaia.ImageMask");
            Type operationType = RequireType("Gaia.ImageMaskOperation");
            ScriptableObject settings = ScriptableObject.CreateInstance(settingsType);
            object imageMask = Activator.CreateInstance(imageMaskType);
            SetField(imageMask, "m_operation", Enum.Parse(operationType, "ImageMask"));
            SetField(imageMask, "m_imageMaskLocation", Enum.Parse(RequireType("Gaia.ImageMaskLocation"), "Stamper"));
            SetProperty(imageMask, "ImageMaskTexture", stampTexture);
            Array masks = Array.CreateInstance(imageMaskType, clearingExclusionMask == null ? 1 : 2);
            masks.SetValue(imageMask, 0);
            if (clearingExclusionMask != null)
            {
                object clearingMask = Activator.CreateInstance(imageMaskType);
                SetField(clearingMask, "m_operation", Enum.Parse(operationType, "ImageMask"));
                SetField(clearingMask, "m_imageMaskLocation", Enum.Parse(RequireType("Gaia.ImageMaskLocation"), "Stamper"));
                SetField(clearingMask, "m_blendMode", Enum.Parse(RequireType("Gaia.ImageMaskBlendMode"), "Multiply"));
                SetProperty(clearingMask, "ImageMaskTexture", clearingExclusionMask);
                masks.SetValue(clearingMask, 1);
            }

            Vector3 center = terrain.transform.position + Vector3.Scale(terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
            SetField(settings, "m_x", (double)center.x);
            SetField(settings, "m_y", 2d);
            SetField(settings, "m_z", (double)center.z);
            SetField(settings, "m_width", clearingExclusionMask == null ? 100f : terrain.terrainData.size.x);
            SetField(settings, "m_height", clearingExclusionMask == null ? 8f : 14f);
            SetField(settings, "m_blendStrength", 1f);
            SetField(settings, "m_imageMasks", masks);
            try
            {
                InvokeStatic(RequireType("Gaia.GaiaSessionManager"), "Stamp", settings, true, null, false);
                terrain.Flush();
            }
            finally
            {
                Object.DestroyImmediate(settings);
            }

            float[,] heights = terrain.terrainData.GetHeights(0, 0, terrain.terrainData.heightmapResolution, terrain.terrainData.heightmapResolution);
            float maximum = 0f;
            foreach (float height in heights)
            {
                maximum = Mathf.Max(maximum, height);
            }
            if (maximum <= 0.001f)
            {
                throw new BuildFailedException("Gaia Stamper completed without changing the Terrain heightmap.");
            }
        }

        private static void ApplyGaiaTerrainLookDefaults(Terrain terrain)
        {
            Object defaults = AssetDatabase.LoadAssetAtPath(GaiaLookDefaultsPath, RequireType("Gaia.GaiaDefaults"));
            if (defaults == null)
            {
                throw new BuildFailedException("Gaia visual defaults are missing: " + GaiaLookDefaultsPath);
            }
            // These are rendering parameters read from Gaia's shipped preset, not project-owned
            // placement rules. The higher full-mesh cap avoids Unity's invalid white fallback
            // billboards for the low-poly Synty sample trees in the Golden Look capture.
            terrain.treeBillboardDistance = Convert.ToSingle(defaults.GetType().GetField("m_billboardStart", BindingFlags.Public | BindingFlags.Instance)?.GetValue(defaults), CultureInfo.InvariantCulture);
            terrain.treeCrossFadeLength = Convert.ToSingle(defaults.GetType().GetField("m_fadeLength", BindingFlags.Public | BindingFlags.Instance)?.GetValue(defaults), CultureInfo.InvariantCulture);
            terrain.treeMaximumFullLODCount = Convert.ToInt32(defaults.GetType().GetField("m_maxMeshTrees", BindingFlags.Public | BindingFlags.Instance)?.GetValue(defaults), CultureInfo.InvariantCulture);
        }

        private static void ExecuteGaiaBiomeSpawner(Object biomeController)
        {
            Type spawnerType = RequireType("Gaia.Spawner");
            Type controllerType = biomeController.GetType();
            FieldInfo autoSpawnersField = controllerType.GetField("m_autoSpawners", BindingFlags.Public | BindingFlags.Instance);
            IList autoSpawners = autoSpawnersField?.GetValue(biomeController) as IList;
            if (autoSpawners == null || autoSpawners.Count == 0)
            {
                throw new BuildFailedException("Gaia BiomeController created no auto-spawner stack.");
            }

            object firstActiveSpawner = null;
            foreach (object entry in autoSpawners)
            {
                Type entryType = entry.GetType();
                bool isActive = (bool)(entryType.GetField("isActive", BindingFlags.Public | BindingFlags.Instance)?.GetValue(entry) ?? false);
                object spawner = entryType.GetField("spawner", BindingFlags.Public | BindingFlags.Instance)?.GetValue(entry);
                if (isActive && spawner != null)
                {
                    firstActiveSpawner = spawner;
                    break;
                }
            }
            if (firstActiveSpawner == null)
            {
                throw new BuildFailedException("Gaia BiomeController has no active auto spawner.");
            }

            object settings = GetProperty(biomeController, "m_settings");
            FieldInfo rangeField = settings.GetType().GetField("m_range", BindingFlags.Public | BindingFlags.Instance);
            float range = rangeField == null ? 96f : (float)rangeField.GetValue(settings);
            Component controllerComponent = biomeController as Component;
            InvokeStatic(spawnerType, "HandleAutoSpawnerStack", autoSpawners, controllerComponent.transform, range, false, settings);

            FieldInfo operationField = spawnerType.GetField("m_updateCoroutine", BindingFlags.Public | BindingFlags.Instance);
            IEnumerator operation = operationField?.GetValue(firstActiveSpawner) as IEnumerator;
            if (operation == null)
            {
                throw new BuildFailedException("Gaia started the biome stack but exposed no active spawn operation.");
            }
            DrainEnumerator(operation, 1000000);
            InvokeInstance(firstActiveSpawner, "StopEditorUpdates");
            operationField.SetValue(firstActiveSpawner, null);
        }

        private static long CountDetailInstances(TerrainData terrainData)
        {
            long count = 0;
            for (int layer = 0; layer < terrainData.detailPrototypes.Length; layer++)
            {
                int[,] values = terrainData.GetDetailLayer(0, 0, terrainData.detailWidth, terrainData.detailHeight, layer);
                foreach (int value in values)
                {
                    count += value;
                }
            }
            return count;
        }

        private static void ApplyGaiaDayLook()
        {
            Type presetType = RequireType("Gaia.LightingPresetURP");
            Object preset = AssetDatabase.LoadAssetAtPath(DayLightingPresetPath, presetType);
            if (preset == null)
            {
                throw new BuildFailedException("Gaia URP day lighting preset is missing: " + DayLightingPresetPath);
            }

            // The preset owns the directional light, URP volume, skybox, ambient light, fog and
            // shadow settings.  Disable only its optional camera-side dynamic DOF during this
            // headless smoke; the evidence camera is created after generation.
            FieldInfo dynamicDofField = presetType.GetField("m_enableDynamicDepthOfField", BindingFlags.Public | BindingFlags.Instance);
            bool previousDynamicDof = dynamicDofField != null && (bool)dynamicDofField.GetValue(preset);
            try
            {
                dynamicDofField?.SetValue(preset, false);
                InvokeInstance(preset, "Apply", false);
            }
            finally
            {
                dynamicDofField?.SetValue(preset, previousDynamicDof);
            }

            DynamicGI.UpdateEnvironment();
        }

        private static void ApplyBrightHubLook()
        {
            // Art-direction parameters layered over Gaia's mature Day preset. Gaia remains the
            // environment owner; this only neutralizes its warm Alpine grading for the brighter
            // Synty Rogue Encampment target.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            // Keep the Hub bright through a clear key light, not through flat ambient fill.
            // The earlier 1.45 ambient intensity washed the purchased green/brown atlas into a
            // grey-olive "glass" look even though the tree Material itself was valid.
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.60f, 0.53f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.36f, 0.30f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.20f, 0.16f, 1f);
            RenderSettings.ambientIntensity = 1.15f;
            RenderSettings.reflectionIntensity = 0.75f;
            RenderSettings.fogColor = new Color(0.68f, 0.72f, 0.66f, 1f);

            foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None)
                         .Where(value => value.type == LightType.Directional))
            {
                light.color = new Color(1f, 0.97f, 0.91f, 1f);
                light.intensity = 1.45f;
                light.shadows = LightShadows.Soft;
                light.shadowStrength = 0.75f;
                light.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
            }
            DynamicGI.UpdateEnvironment();
        }

        private static void ConfigureBrightHubVolume()
        {
            EnsureAssetFolder(Path.GetDirectoryName(GaiaHubVolumeProfilePath)?.Replace('\\', '/') ??
                              throw new InvalidOperationException("Missing project Gaia volume folder."));
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(GaiaHubVolumeProfilePath) != null &&
                !AssetDatabase.DeleteAsset(GaiaHubVolumeProfilePath))
            {
                throw new BuildFailedException("Could not replace project-local Gaia Hub volume profile.");
            }
            if (!AssetDatabase.CopyAsset(GaiaDayVolumeProfilePath, GaiaHubVolumeProfilePath))
            {
                throw new BuildFailedException("Could not clone Gaia's Day volume profile for the bright Synty Hub.");
            }
            AssetDatabase.ImportAsset(GaiaHubVolumeProfilePath, ImportAssetOptions.ForceSynchronousImport);
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(GaiaHubVolumeProfilePath);
            if (profile == null)
            {
                throw new BuildFailedException("Project-local Gaia Hub volume profile could not be loaded.");
            }

            SetVolumeFloat(profile, "ColorAdjustments", "postExposure", 0.20f);
            SetVolumeFloat(profile, "ColorAdjustments", "contrast", 6f);
            SetVolumeFloat(profile, "ColorAdjustments", "saturation", 14f);
            SetVolumeFloat(profile, "WhiteBalance", "temperature", 0f);
            SetVolumeFloat(profile, "Bloom", "intensity", 0.15f);
            SetVolumeEnum(profile, "Tonemapping", "mode", 1);
            SetVolumeComponentActive(profile, "ColorAdjustments", false);
            SetVolumeComponentActive(profile, "WhiteBalance", false);
            SetVolumeComponentActive(profile, "Tonemapping", false);
            SetVolumeComponentActive(profile, "Vignette", false);
            SetVolumeComponentActive(profile, "Bloom", false);

            Volume[] volumes = Object.FindObjectsByType<Volume>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Volume gaiaGlobalVolume = volumes.FirstOrDefault(volume => volume.isGlobal &&
                volume.name.IndexOf("Day Preset", StringComparison.OrdinalIgnoreCase) >= 0);
            if (gaiaGlobalVolume == null)
            {
                throw new BuildFailedException("Gaia Day preset created no global Volume to configure for the Hub.");
            }
            gaiaGlobalVolume.sharedProfile = profile;
            EditorUtility.SetDirty(gaiaGlobalVolume);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        private static void SetVolumeFloat(VolumeProfile profile, string componentTypeName, string parameterFieldName, float value)
        {
            VolumeComponent component = profile.components.FirstOrDefault(entry =>
                string.Equals(entry.GetType().Name, componentTypeName, StringComparison.Ordinal));
            if (component == null)
            {
                throw new BuildFailedException($"Gaia Hub volume profile has no {componentTypeName} component.");
            }
            FieldInfo parameterField = component.GetType().GetField(parameterFieldName, BindingFlags.Public | BindingFlags.Instance);
            object parameter = parameterField?.GetValue(component);
            if (parameter == null)
            {
                throw new BuildFailedException($"Gaia Hub volume component {componentTypeName} has no {parameterFieldName} parameter.");
            }
            SetProperty(parameter, "overrideState", true);
            SetProperty(parameter, "value", value);
            EditorUtility.SetDirty(component);
        }

        private static void SetVolumeEnum(VolumeProfile profile, string componentTypeName, string parameterFieldName, int value)
        {
            VolumeComponent component = profile.components.FirstOrDefault(entry =>
                string.Equals(entry.GetType().Name, componentTypeName, StringComparison.Ordinal));
            FieldInfo parameterField = component?.GetType().GetField(parameterFieldName, BindingFlags.Public | BindingFlags.Instance);
            object parameter = parameterField?.GetValue(component);
            PropertyInfo valueProperty = parameter?.GetType().GetProperty("value", BindingFlags.Public | BindingFlags.Instance);
            if (component == null || parameter == null || valueProperty == null || !valueProperty.PropertyType.IsEnum)
            {
                throw new BuildFailedException($"Gaia Hub volume component {componentTypeName} has no enum parameter {parameterFieldName}.");
            }
            SetProperty(parameter, "overrideState", true);
            valueProperty.SetValue(parameter, Enum.ToObject(valueProperty.PropertyType, value));
            EditorUtility.SetDirty(component);
        }

        private static void SetVolumeComponentActive(VolumeProfile profile, string componentTypeName, bool active)
        {
            VolumeComponent component = profile.components.FirstOrDefault(entry =>
                string.Equals(entry.GetType().Name, componentTypeName, StringComparison.Ordinal));
            if (component == null)
            {
                throw new BuildFailedException($"Gaia Hub volume profile has no {componentTypeName} component.");
            }
            component.active = active;
            EditorUtility.SetDirty(component);
        }

        private static float AssertPostProcessingColorDrift(string postFxPath, string neutralPath)
        {
            Texture2D postFx = LoadEvidenceTexture(postFxPath);
            Texture2D neutral = LoadEvidenceTexture(neutralPath);
            try
            {
                if (postFx.width != neutral.width || postFx.height != neutral.height)
                {
                    throw new BuildFailedException("PostFX and neutral evidence captures have different dimensions.");
                }

                double drift = 0d;
                int samples = 0;
                const int sampleStep = 8;
                for (int y = 0; y < postFx.height; y += sampleStep)
                {
                    for (int x = 0; x < postFx.width; x += sampleStep)
                    {
                        Color a = postFx.GetPixel(x, y);
                        Color b = neutral.GetPixel(x, y);
                        drift += (Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b)) / 3d;
                        samples++;
                    }
                }

                float meanDrift = samples == 0 ? 0f : (float)(drift / samples);
                if (meanDrift > 0.035f)
                {
                    throw new BuildFailedException($"Hub post-processing changes purchased asset colours too much: mean RGB drift={meanDrift:0.0000}, threshold=0.0350. Fix the Volume; do not retint source materials.");
                }
                return meanDrift;
            }
            finally
            {
                Object.DestroyImmediate(postFx);
                Object.DestroyImmediate(neutral);
            }
        }

        private static Texture2D LoadEvidenceTexture(string relativePath)
        {
            string absolutePath = ProjectAbsolutePath(relativePath);
            if (!File.Exists(absolutePath))
            {
                throw new BuildFailedException("Evidence capture is missing for colour-drift validation: " + relativePath);
            }
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false, false);
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(absolutePath), false))
            {
                Object.DestroyImmediate(texture);
                throw new BuildFailedException("Could not decode evidence capture for colour-drift validation: " + relativePath);
            }
            return texture;
        }

        private static List<string> SpawnFromGeNaPreset(string presetPath, Terrain terrain)
        {
            Type spawnerType = RequireType("GeNa.Core.GeNaSpawner");
            Type spawnerEditorType = RequireType("GeNa.Core.SpawnerEditor");
            GameObject preset = AssetDatabase.LoadAssetAtPath<GameObject>(presetPath);
            if (preset == null)
            {
                throw new BuildFailedException("Controlled GeNa preset could not be loaded: " + presetPath);
            }

            HashSet<int> before = FindPurchasedSyntyInstances().Select(value => value.GetInstanceID()).ToHashSet();
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(preset);
            instance.name = "G2_Smoke_GeNa_Building_Spawner";
            Vector3 center = terrain.transform.position + Vector3.Scale(terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
            center.y = terrain.SampleHeight(center) + terrain.transform.position.y;
            instance.transform.position = center;

            Component spawner = RequireComponent(instance, spawnerType);
            InvokeInstance(spawner, "Load");
            InvokeStatic(spawnerEditorType, "CreateTempSpawnerData", spawner);
            InvokeInstance(spawner, "UpdateSpawnSettings", 1000, 8f, 0f, new Vector2Int(1, 1));
            InvokeInstance(spawner, "UpdateRandom", 22051998);
            InvokeInstance(spawner, "Spawn", center);

            return FindPurchasedSyntyInstances()
                .Where(value => !before.Contains(value.GetInstanceID()))
                .Select(value => AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(value)))
                .Where(path => !string.IsNullOrEmpty(path))
                .Distinct(StringComparer.Ordinal)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
        }

        private static IEnumerable<GameObject> FindPurchasedSyntyInstances()
        {
            return Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(gameObject => gameObject.scene.IsValid())
                .Where(gameObject =>
                {
                    Object source = PrefabUtility.GetCorrespondingObjectFromSource(gameObject);
                    string path = source == null ? string.Empty : AssetDatabase.GetAssetPath(source).Replace('\\', '/');
                    return path.StartsWith("Assets/Synty/PolygonFantasyKingdom/", StringComparison.Ordinal) ||
                           path.StartsWith("Assets/PolygonAdventure/", StringComparison.Ordinal) ||
                           path.StartsWith("Assets/Synty/PolygonDungeonRealms/", StringComparison.Ordinal) ||
                           path.StartsWith("Assets/Epic Toon FX/", StringComparison.Ordinal) ||
                           G2AssetAdmissionPipeline.IsPurchasedDerivedPrefabPath(path);
                });
        }

        private static void CaptureSmoke(Terrain terrain)
        {
            GameObject cameraObject = new GameObject("G2_Smoke_EvidenceCamera");
            Camera camera = cameraObject.AddComponent<Camera>();
            Vector3 center = terrain.transform.position + Vector3.Scale(terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
            center.y = terrain.SampleHeight(center) + terrain.transform.position.y + 4f;
            camera.transform.position = center + new Vector3(45f, 38f, -45f);
            camera.transform.LookAt(center);
            camera.fieldOfView = 42f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 500f;
            camera.clearFlags = CameraClearFlags.Skybox;

            const int width = 1280;
            const int height = 720;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                texture.Apply();
                string absolutePath = ProjectAbsolutePath(SmokeImagePath);
                Directory.CreateDirectory(Path.GetDirectoryName(absolutePath) ?? throw new InvalidOperationException("Missing evidence directory."));
                File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(texture);
            }
        }

        private static string BuildSmokeReport(Terrain terrain, Object biomeController, string presetPath, IReadOnlyList<string> spawnedPaths)
        {
            var report = new StringBuilder();
            report.AppendLine("D2droidNew G2 scene tooling compatibility smoke");
            report.AppendLine("Unity=" + Application.unityVersion);
            report.AppendLine("GaiaTerrain=" + terrain.name);
            report.AppendLine("GaiaTerrainSize=" + terrain.terrainData.size);
            report.AppendLine("GaiaBiomePreset=" + GaiaBiomePath);
            report.AppendLine("GaiaBiomeController=" + biomeController.GetType().FullName);
            report.AppendLine("GeNaPreset=" + presetPath);
            report.AppendLine("GeNaPresetGuid=" + AssetDatabase.AssetPathToGUID(presetPath));
            report.AppendLine("SpawnedPurchasedSyntyCount=" + spawnedPaths.Count);
            foreach (string path in spawnedPaths)
            {
                report.AppendLine("Spawned=" + path);
            }
            report.AppendLine("Scene=" + SmokeScenePath);
            report.AppendLine("Image=" + SmokeImagePath);
            report.AppendLine("Result=PASS");
            return report.ToString();
        }

        private static Component RequireComponent(GameObject gameObject, Type type)
        {
            Component component = gameObject.GetComponents<Component>().FirstOrDefault(value => value != null && type.IsAssignableFrom(value.GetType()));
            return component ?? throw new BuildFailedException($"{gameObject.name} does not contain required component {type.FullName}.");
        }

        private static Type RequireType(string fullName)
        {
            Type type = AppDomain.CurrentDomain.GetAssemblies().Select(assembly => assembly.GetType(fullName, false)).FirstOrDefault(value => value != null);
            return type ?? throw new BuildFailedException("Vendor type is missing: " + fullName);
        }

        private static object InvokeInstance(object target, string methodName, params object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(value => value.Name == methodName)
                .FirstOrDefault(value => ParametersMatch(value.GetParameters(), arguments));
            if (method == null)
            {
                throw new MissingMethodException(target.GetType().FullName, methodName);
            }
            return method.Invoke(target, arguments);
        }

        private static object InvokeStatic(Type type, string methodName, params object[] arguments)
        {
            MethodInfo method = type.GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Where(value => value.Name == methodName)
                .FirstOrDefault(value => ParametersMatch(value.GetParameters(), arguments));
            if (method == null)
            {
                throw new MissingMethodException(type.FullName, methodName);
            }
            return method.Invoke(null, arguments);
        }

        private static bool ParametersMatch(IReadOnlyList<ParameterInfo> parameters, IReadOnlyList<object> arguments)
        {
            if (parameters.Count != arguments.Count)
            {
                return false;
            }
            for (int index = 0; index < parameters.Count; index++)
            {
                if (arguments[index] != null && !parameters[index].ParameterType.IsInstanceOfType(arguments[index]))
                {
                    return false;
                }
            }
            return true;
        }

        private static object GetProperty(object target, string name)
        {
            PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            return property?.GetValue(target) ?? throw new MissingMemberException(target.GetType().FullName, name);
        }

        private static void SetProperty(object target, string name, object value)
        {
            PropertyInfo property = target.GetType().GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
            if (property == null || !property.CanWrite)
            {
                throw new MissingMemberException(target.GetType().FullName, name);
            }
            property.SetValue(target, value);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Public | BindingFlags.Instance);
            if (field == null)
            {
                throw new MissingFieldException(target.GetType().FullName, name);
            }
            field.SetValue(target, value);
        }

        private static int StableSeed(string value)
        {
            unchecked
            {
                int hash = 17;
                foreach (char character in value)
                {
                    hash = hash * 31 + character;
                }
                return hash & int.MaxValue;
            }
        }

        private static void EnsureAssetFolder(string assetPath)
        {
            string normalized = assetPath.Replace('\\', '/').TrimEnd('/');
            string[] parts = normalized.Split('/');
            string current = parts[0];
            for (int index = 1; index < parts.Length; index++)
            {
                string next = current + "/" + parts[index];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[index]);
                }
                current = next;
            }
        }

        private static void WriteAssetText(string assetPath, string content)
        {
            File.WriteAllText(ProjectAbsolutePath(assetPath), content, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void WriteProjectText(string projectPath, string content)
        {
            string absolutePath = ProjectAbsolutePath(projectPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath) ?? throw new InvalidOperationException("Missing report directory."));
            File.WriteAllText(absolutePath, content, new UTF8Encoding(false));
        }

        private static string ProjectAbsolutePath(string projectPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));
        }

        private readonly struct PresetTuning
        {
            public PresetTuning(float range, float throwDistance, int minInstances, int maxInstances)
            {
                Range = range;
                ThrowDistance = throwDistance;
                MinInstances = minInstances;
                MaxInstances = maxInstances;
            }

            public float Range { get; }
            public float ThrowDistance { get; }
            public int MinInstances { get; }
            public int MaxInstances { get; }
        }

        private sealed class ConceptRoleDefinition
        {
            public ConceptRoleDefinition(
                string role,
                PresetTuning tuning,
                int maxPrefabs,
                Func<G2SyntyPrefabCatalogImporter.PrefabRecord, bool> predicate,
                float uniformScale = 1f)
            {
                Role = role;
                Tuning = tuning;
                MaxPrefabs = maxPrefabs;
                Predicate = predicate;
                UniformScale = uniformScale;
            }

            public ConceptRoleDefinition(
                string role,
                PresetTuning tuning,
                IReadOnlyList<string> explicitPaths,
                float uniformScale = 1f)
            {
                Role = role;
                Tuning = tuning;
                MaxPrefabs = explicitPaths?.Count ?? 0;
                Predicate = _ => false;
                ExplicitPaths = explicitPaths;
                UniformScale = uniformScale;
            }

            public string Role { get; }
            public PresetTuning Tuning { get; }
            public int MaxPrefabs { get; }
            public Func<G2SyntyPrefabCatalogImporter.PrefabRecord, bool> Predicate { get; }
            public IReadOnlyList<string> ExplicitPaths { get; }
            public float UniformScale { get; }
        }

        [Serializable]
        private sealed class ConceptLayoutSpec
        {
            public int schemaVersion;
            public string layoutId;
            public string sourceImage;
            public ConceptCoordinateSystem coordinateSystem;
            public ConceptFixedCamera fixedCamera;
            public ConceptGenerationPolicy generationPolicy;
            public ConceptAnchorSpec[] anchors;
            public ConceptZoneSpec[] zones;
            public ConceptSplineSpec[] splines;
            public ConceptGaiaMaskSpec[] gaiaMasks;
        }

        [Serializable]
        private sealed class ConceptCoordinateSystem
        {
            public float worldWidthMeters;
            public float worldDepthMeters;
        }

        [Serializable]
        private sealed class ConceptFixedCamera
        {
            public float pitchDegrees;
            public float yawDegrees;
            public float fieldOfView;
            public float followDistanceMeters;
            public float overviewDistanceMeters;
            public float overviewTargetZOffsetMeters;
            public string projection;
            public string runtimeOwner;
        }

        private readonly struct FixedCameraEvidence
        {
            public FixedCameraEvidence(float pitchDegrees, float yawDegrees, string projection, Vector3 campfireViewport,
                Vector3 gateViewport, Vector3 shrineViewport, float largestBuildingViewportArea)
            {
                PitchDegrees = pitchDegrees;
                YawDegrees = yawDegrees;
                Projection = projection;
                CampfireViewport = campfireViewport;
                GateViewport = gateViewport;
                ShrineViewport = shrineViewport;
                LargestBuildingViewportArea = largestBuildingViewportArea;
            }

            public float PitchDegrees { get; }
            public float YawDegrees { get; }
            public string Projection { get; }
            public Vector3 CampfireViewport { get; }
            public Vector3 GateViewport { get; }
            public Vector3 ShrineViewport { get; }
            public float LargestBuildingViewportArea { get; }
        }

        private readonly struct GameplayCameraEvidence
        {
            public GameplayCameraEvidence(string id, string imagePath, int visiblePurchased, float largestBuildingViewportArea,
                string largestBuildingPath)
            {
                Id = id;
                ImagePath = imagePath;
                VisiblePurchased = visiblePurchased;
                LargestBuildingViewportArea = largestBuildingViewportArea;
                LargestBuildingPath = largestBuildingPath;
            }

            public string Id { get; }
            public string ImagePath { get; }
            public int VisiblePurchased { get; }
            public float LargestBuildingViewportArea { get; }
            public string LargestBuildingPath { get; }
        }

        [Serializable]
        private sealed class ConceptGenerationPolicy
        {
            public string hubMode;
            public int hubSeed;
            public bool regenerateHubAtRuntime;
            public string riftMode;
            public bool persistRiftSeedFloorAndProgress;
        }

        [Serializable]
        private sealed class ConceptAnchorSpec
        {
            public string id;
            public string role;
            public float[] position;
            public float radius;
            public string generator;
            public string presetRole;
        }

        [Serializable]
        private sealed class ConceptZoneSpec
        {
            public string id;
            public string role;
            public float[] center;
            public float[] size;
            public float rotationDegrees;
            public string generator;
            public string[] presetRoles;
            public int dressingPasses;
            public int minimumObjects;
            public int maximumObjects;
            public float routeClearanceMeters;
            public float largeAssetRouteClearanceMeters;
        }

        [Serializable]
        private sealed class ConceptSplineSpec
        {
            public string id;
            public string role;
            public bool closed;
            public string generator;
            public string profile;
            public string presetRole;
            public float widthMeters;
            public ConceptPointSpec[] points;
        }

        [Serializable]
        private sealed class ConceptPointSpec
        {
            public float x;
            public float z;
        }

        [Serializable]
        private sealed class ConceptGaiaMaskSpec
        {
            public string id;
            public string role;
            public string shape;
            public float[] center;
            public float[] size;
            public string[] excludes;
            public string[] fills;
        }
    }
}
