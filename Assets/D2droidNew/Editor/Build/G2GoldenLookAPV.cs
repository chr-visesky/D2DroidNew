using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Editor-only adapter for Unity's official Adaptive Probe Volume workflow.
    /// The fixed Blueprint supplies volume placement; Unity owns probe placement,
    /// GPU light transport, serialization and runtime sampling.
    /// </summary>
    public static class G2GoldenLookAPV
    {
        private const string RootName = "G2 Lighting - Unity Official APV";
        private const string LightingFolder = "Assets/D2droidNew/Lighting";
        private const string LightingSettingsPath = LightingFolder + "/G2RogueCamp Lighting Settings.asset";
        private const string BakingSetPath = LightingFolder + "/G2RogueCamp APV Baking Set.asset";
        private const string LayoutPath = "Assets/D2droidNew/SceneGeneration/LayoutSpecs/G2RogueEncampmentLayoutV1.json";
        private const string PcPipelinePath = "Assets/Settings3D/PC_RPAsset.asset";
        private const string MobilePipelinePath = "Assets/Settings3D/Mobile_RPAsset.asset";
        private const string ReportRelative = "build/unity-reports/g2-camp-apv-bake.txt";
        private const double BakeTimeoutSeconds = 45d * 60d;

        private static ProbeVolumeBakingSet s_BakingSet;
        private static Scene s_Scene;
        private static double s_BakeStart;
        private static int s_SettleFrames;
        private static bool s_PipelineWarmupRendered;
        private static BakeConfiguration s_Configuration;

        [Serializable]
        private sealed class LayoutContract
        {
            public CoordinateSystem coordinateSystem;
            public Zone[] zones;
        }

        [Serializable]
        private sealed class CoordinateSystem
        {
            public float worldWidthMeters;
            public float worldDepthMeters;
        }

        [Serializable]
        private sealed class Zone
        {
            public string id;
            public string role;
            public float[] center;
            public float[] size;
            public float rotationDegrees;
        }

        private sealed class BakeConfiguration
        {
            public int StaticContributors;
            public int DynamicProbeConsumers;
            public int TerrainContributors;
            public int MixedLights;
            public int LocalVolumes;
            public string[] PipelinePaths;
            public string Lightmapper;
        }

        [MenuItem("D2droidNew/G2/Golden Look/Configure And Bake Official APV")]
        public static void ConfigureAndBake()
        {
            try
            {
                s_Scene = EditorSceneManager.OpenScene(G2ProjectSetup.CampScenePath, OpenSceneMode.Single);
                s_Configuration = ConfigureScene(s_Scene);
                s_BakingSet = ConfigureBakingSet(s_Scene);
                SynchronizeBakingSetSceneData(s_Scene);

                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(s_Scene);
                if (!EditorSceneManager.SaveScene(s_Scene))
                {
                    throw new InvalidOperationException("Could not save the production camp APV configuration.");
                }

                s_BakeStart = EditorApplication.timeSinceStartup;
                s_SettleFrames = 0;
                s_PipelineWarmupRendered = false;
                EditorApplication.update -= BeginBakeWhenRenderingReady;
                EditorApplication.update += BeginBakeWhenRenderingReady;
                Debug.Log("[D2DROID_G2_APV] APV configured; waiting for the URP probe runtime to initialize.");
            }
            catch (Exception exception)
            {
                FinishWithFailure(exception);
                throw;
            }
        }

        private static BakeConfiguration ConfigureScene(Scene scene)
        {
            LayoutContract layout = JsonUtility.FromJson<LayoutContract>(
                File.ReadAllText(Path.GetFullPath(LayoutPath), Encoding.UTF8));
            if (layout?.coordinateSystem == null || layout.zones == null || layout.zones.Length < 6)
            {
                throw new InvalidOperationException("G2 camp APV requires the admitted six-zone Blueprint.");
            }

            Terrain terrain = UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(value => value.gameObject.scene == scene);
            if (terrain == null || terrain.terrainData == null)
            {
                throw new InvalidOperationException("G2 camp APV requires the Gaia-owned production Terrain.");
            }

            string[] pipelinePaths = { PcPipelinePath, MobilePipelinePath };
            foreach (string path in pipelinePaths)
            {
                UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
                if (pipeline == null)
                {
                    throw new InvalidOperationException("Missing G2 URP asset: " + path);
                }
                SerializedObject serialized = new SerializedObject(pipeline);
                RequireProperty(serialized, "m_LightProbeSystem").intValue = 1;
                RequireProperty(serialized, "m_ProbeVolumeMemoryBudget").intValue = 1024;
                RequireProperty(serialized, "m_ProbeVolumeSHBands").intValue = 1;
                RequireProperty(serialized, "m_SupportProbeVolumeScenarios").boolValue = false;
                RequireProperty(serialized, "m_SupportProbeVolumeScenarioBlending").boolValue = false;
                serialized.ApplyModifiedPropertiesWithoutUndo();

                // Preserve the already-admitted Synty material compatibility route.
                pipeline.useSRPBatcher = false;
                pipeline.supportsDynamicBatching = true;
                EditorUtility.SetDirty(pipeline);
            }
            GraphicsSettings.useScriptableRenderPipelineBatching = false;

            GameObject oldRoot = scene.GetRootGameObjects().FirstOrDefault(value => value.name == RootName);
            if (oldRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(oldRoot);
            }
            GameObject root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);

            int staticContributors = 0;
            int dynamicProbeConsumers = 0;
            foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                         .Where(value => value.gameObject.scene == scene && value.enabled && !(value is ParticleSystemRenderer)))
            {
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                if (renderer is MeshRenderer)
                {
                    StaticEditorFlags flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                    flags |= StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic;
                    GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
                    ((MeshRenderer)renderer).receiveGI = ReceiveGI.LightProbes;
                    staticContributors++;
                }
                else
                {
                    dynamicProbeConsumers++;
                }
                EditorUtility.SetDirty(renderer);
            }

            StaticEditorFlags terrainFlags = GameObjectUtility.GetStaticEditorFlags(terrain.gameObject);
            GameObjectUtility.SetStaticEditorFlags(
                terrain.gameObject, terrainFlags | StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic);

            int mixedLights = 0;
            foreach (Light light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                         .Where(value => value.gameObject.scene == scene && value.enabled))
            {
                light.lightmapBakeType = LightmapBakeType.Mixed;
                EditorUtility.SetDirty(light);
                mixedLights++;
            }

            Vector3 terrainCenter = terrain.transform.position + Vector3.Scale(
                terrain.terrainData.size, new Vector3(0.5f, 0f, 0.5f));
            ProbeVolume global = CreateVolume(root.transform, "Global Coarse - Official Pattern", ProbeVolume.Mode.Global,
                terrainCenter, Vector3.one, Quaternion.identity);
            global.overridesSubdivLevels = true;
            global.lowestSubdivLevelOverride = 2;
            global.highestSubdivLevelOverride = 3;

            float midY = terrain.SampleHeight(terrainCenter) + terrain.transform.position.y;
            Vector3 midSize = new Vector3(
                layout.coordinateSystem.worldWidthMeters * 1.22f,
                34f,
                layout.coordinateSystem.worldDepthMeters * 1.25f);
            CreateVolume(root.transform, "Camp Mid Range - Blueprint Boundary", ProbeVolume.Mode.Local,
                new Vector3(terrainCenter.x, midY + midSize.y * 0.5f - 2f, terrainCenter.z), midSize, Quaternion.identity);

            int localVolumes = 1;
            foreach (Zone zone in layout.zones)
            {
                if (zone.center == null || zone.center.Length < 2 || zone.size == null || zone.size.Length < 2)
                {
                    throw new InvalidOperationException("Invalid Blueprint APV zone: " + zone.id);
                }
                Vector3 position = terrainCenter + new Vector3(
                    zone.center[0] * layout.coordinateSystem.worldWidthMeters * 0.5f,
                    0f,
                    zone.center[1] * layout.coordinateSystem.worldDepthMeters * 0.5f);
                float ground = terrain.SampleHeight(position) + terrain.transform.position.y;
                Vector3 size = new Vector3(
                    Mathf.Max(16f, zone.size[0] * layout.coordinateSystem.worldWidthMeters + 8f),
                    18f,
                    Mathf.Max(16f, zone.size[1] * layout.coordinateSystem.worldDepthMeters + 8f));
                position.y = ground + size.y * 0.5f - 2f;
                ProbeVolume high = CreateVolume(root.transform,
                    "High Detail - " + zone.id + " - " + zone.role,
                    ProbeVolume.Mode.Local, position, size, Quaternion.Euler(0f, zone.rotationDegrees, 0f));
                high.overridesSubdivLevels = true;
                high.lowestSubdivLevelOverride = 3;
                high.highestSubdivLevelOverride = 3;
                localVolumes++;
            }

            LightingSettings lighting = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingSettingsPath);
            if (lighting == null)
            {
                EnsureAssetFolder(LightingFolder);
                lighting = new LightingSettings { name = "G2 Rogue Camp GPU APV Lighting Settings" };
                AssetDatabase.CreateAsset(lighting, LightingSettingsPath);
            }
            lighting.realtimeGI = false;
            lighting.bakedGI = true;
            lighting.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            lighting.directSampleCount = 32;
            lighting.indirectSampleCount = 512;
            lighting.environmentSampleCount = 256;
            lighting.lightProbeSampleCountMultiplier = 4f;
            lighting.maxBounces = 2;
            lighting.indirectScale = 1f;
            EditorUtility.SetDirty(lighting);
            Lightmapping.lightingSettings = lighting;

            return new BakeConfiguration
            {
                StaticContributors = staticContributors,
                DynamicProbeConsumers = dynamicProbeConsumers,
                TerrainContributors = 1,
                MixedLights = mixedLights,
                LocalVolumes = localVolumes,
                PipelinePaths = pipelinePaths,
                Lightmapper = lighting.lightmapper.ToString(),
            };
        }

        private static ProbeVolumeBakingSet ConfigureBakingSet(Scene scene)
        {
            EnsureAssetFolder(LightingFolder);
            ProbeVolumeBakingSet set = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(BakingSetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<ProbeVolumeBakingSet>();
                MethodInfo setDefaults = typeof(ProbeVolumeBakingSet).GetMethod(
                    "SetDefaults", BindingFlags.Instance | BindingFlags.NonPublic);
                if (setDefaults == null)
                {
                    throw new InvalidOperationException("Unity APV Baking Set no longer exposes its Editor default initializer.");
                }
                setDefaults.Invoke(set, Array.Empty<object>());
                set.name = "G2 Rogue Camp APV Baking Set";
                AssetDatabase.CreateAsset(set, BakingSetPath);
            }

            string sceneGuid = AssetDatabase.AssetPathToGUID(scene.path);
            if (!set.sceneGUIDs.Contains(sceneGuid) && !set.TryAddScene(sceneGuid))
            {
                throw new InvalidOperationException("The production camp Scene is already owned by another APV Baking Set.");
            }
            set.SetAllSceneBaking(true);
            set.simplificationLevels = 3;
            set.minDistanceBetweenProbes = 4f;
            set.renderersLayerMask = -1;
            set.minRendererVolumeSize = 0.1f;
            set.skyOcclusion = false;
            set.skyOcclusionBakingSamples = 2048;
            set.skyOcclusionBakingBounces = 2;
            set.skyOcclusionAverageAlbedo = 0.6f;
            set.skyOcclusionBackFaceCulling = false;
            set.skyOcclusionShadingDirection = false;

            SerializedObject serialized = new SerializedObject(set);
            RequireProperty(serialized, "singleSceneMode").boolValue = true;
            SetNestedBool(serialized, "settings.virtualOffsetSettings.useVirtualOffset", true);
            SetNestedFloat(serialized, "settings.virtualOffsetSettings.validityThreshold", 0.25f);
            SetNestedFloat(serialized, "settings.virtualOffsetSettings.outOfGeoOffset", 0.01f);
            SetNestedFloat(serialized, "settings.virtualOffsetSettings.searchMultiplier", 0.2f);
            SetNestedFloat(serialized, "settings.virtualOffsetSettings.rayOriginBias", -0.001f);
            SetNestedBool(serialized, "settings.dilationSettings.enableDilation", false);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            return set;
        }

        private static void SynchronizeBakingSetSceneData(Scene scene)
        {
            MethodInfo sync = typeof(ProbeVolumeBakingSet).GetMethod(
                "SyncBakingSets", BindingFlags.Static | BindingFlags.NonPublic);
            MethodInfo onSceneSaving = typeof(ProbeVolumeBakingSet).GetMethod(
                "OnSceneSaving", BindingFlags.Static | BindingFlags.NonPublic);
            if (sync == null || onSceneSaving == null)
            {
                throw new InvalidOperationException(
                    "Unity APV Baking Set Editor synchronization API is unavailable.");
            }
            sync.Invoke(null, Array.Empty<object>());
            onSceneSaving.Invoke(null, new object[] { scene, scene.path });
            EditorUtility.SetDirty(s_BakingSet);

            SerializedObject serialized = new SerializedObject(s_BakingSet);
            SerializedProperty sceneBakeValues = RequireProperty(serialized, "m_SceneBakeData.m_Values");
            bool hasProbeVolume = false;
            for (int index = 0; index < sceneBakeValues.arraySize; index++)
            {
                SerializedProperty entry = sceneBakeValues.GetArrayElementAtIndex(index);
                SerializedProperty hasVolume = entry.FindPropertyRelative("hasProbeVolume");
                hasProbeVolume |= hasVolume != null && hasVolume.boolValue;
            }
            if (!hasProbeVolume)
            {
                throw new InvalidOperationException(
                    "Unity APV Baking Set did not recognize the configured production camp Probe Volumes.");
            }
        }

        private static ProbeVolume CreateVolume(
            Transform parent,
            string name,
            ProbeVolume.Mode mode,
            Vector3 position,
            Vector3 size,
            Quaternion rotation)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.SetPositionAndRotation(position, rotation);
            ProbeVolume volume = gameObject.AddComponent<ProbeVolume>();
            volume.mode = mode;
            volume.size = size;
            volume.overrideRendererFilters = false;
            volume.minRendererVolumeSize = 0.1f;
            volume.objectLayerMask = -1;
            volume.fillEmptySpaces = false;
            return volume;
        }

        private static void MonitorBake()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - s_BakeStart > BakeTimeoutSeconds)
                {
                    CancelAdaptiveProbeVolumeBake();
                    throw new TimeoutException("Unity APV bake exceeded 45 minutes.");
                }
                if (IsAdaptiveProbeVolumeBakeRunning() || Lightmapping.isRunning)
                {
                    return;
                }
                if (++s_SettleFrames < 5)
                {
                    return;
                }

                EditorApplication.update -= MonitorBake;
                CompleteBake();
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (Exception exception)
            {
                EditorApplication.update -= MonitorBake;
                FinishWithFailure(exception);
                Debug.LogException(exception);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void BeginBakeWhenRenderingReady()
        {
            try
            {
                if (EditorApplication.timeSinceStartup - s_BakeStart > 90d)
                {
                    throw new TimeoutException(
                        "URP did not initialize its APV runtime within 90 seconds. " + ProbeRuntimeStatus());
                }
                if (++s_SettleFrames < 3)
                {
                    return;
                }
                if (!s_PipelineWarmupRendered)
                {
                    string warmup = Path.GetFullPath("build/evidence/.g2-apv-pipeline-warmup.png");
                    Directory.CreateDirectory(Path.GetDirectoryName(warmup) ?? "build/evidence");
                    G2EvidenceCapture.CaptureScene(s_Scene, warmup);
                    if (File.Exists(warmup))
                    {
                        File.Delete(warmup);
                    }
                    s_PipelineWarmupRendered = true;
                    Debug.Log("[D2DROID_G2_APV] URP warm-up render complete. " + ProbeRuntimeStatus());
                }
                if (!IsProbeRuntimeReady())
                {
                    return;
                }

                EditorApplication.update -= BeginBakeWhenRenderingReady;
                if (!StartAdaptiveProbeVolumeBake())
                {
                    throw new InvalidOperationException(
                        "Unity's AdaptiveProbeVolumes.BakeAsync did not start after URP initialization. " + ProbeRuntimeStatus());
                }
                s_SettleFrames = 0;
                EditorApplication.update -= MonitorBake;
                EditorApplication.update += MonitorBake;
                Debug.Log("[D2DROID_G2_APV] Unity official APV GPU bake started. " + ProbeRuntimeStatus());
            }
            catch (Exception exception)
            {
                EditorApplication.update -= BeginBakeWhenRenderingReady;
                FinishWithFailure(exception);
                Debug.LogException(exception);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }
            }
        }

        private static void CompleteBake()
        {
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(s_Scene);
            if (!EditorSceneManager.SaveScene(s_Scene))
            {
                throw new InvalidOperationException("Unity APV finished but the production camp Scene could not be saved.");
            }
            AssetDatabase.Refresh();

            ProbeVolumeBakingSet reloaded = AssetDatabase.LoadAssetAtPath<ProbeVolumeBakingSet>(BakingSetPath);
            bool hasBakedData = reloaded != null && reloaded.HasBakedData();
            int perSceneData = UnityEngine.Object.FindObjectsByType<ProbeVolumePerSceneData>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Count(value => value.gameObject.scene == s_Scene);
            string[] dataFiles = FindBakedDataFiles();
            long dataBytes = dataFiles.Sum(path => new FileInfo(path).Length);
            if (!hasBakedData || perSceneData != 1 || dataFiles.Length == 0 || dataBytes == 0)
            {
                throw new InvalidOperationException(
                    $"Unity APV produced incomplete data: hasData={hasBakedData}, perScene={perSceneData}, files={dataFiles.Length}, bytes={dataBytes}.");
            }

            var report = new StringBuilder();
            report.AppendLine("G2 camp Unity official Adaptive Probe Volume bake");
            report.AppendLine("Workflow=BlueprintZones->UnityAPVVolumes->UnityGPUProgressiveLightmapper->BakedProbeData");
            report.AppendLine("RuntimeSystemAdded=false");
            report.AppendLine("GaiaEnvironmentOwner=preserved");
            report.AppendLine("GeNaLayoutOwner=preserved");
            report.AppendLine("SyntyCompatibility=SRPBatcherOff+DynamicBatchingOn");
            report.AppendLine("Scene=" + G2ProjectSetup.CampScenePath);
            report.AppendLine("BakingSet=" + BakingSetPath);
            report.AppendLine("LightingSettings=" + LightingSettingsPath);
            report.AppendLine("Lightmapper=" + s_Configuration.Lightmapper);
            report.AppendLine("StaticContributors=" + s_Configuration.StaticContributors);
            report.AppendLine("DynamicProbeConsumers=" + s_Configuration.DynamicProbeConsumers);
            report.AppendLine("TerrainContributors=" + s_Configuration.TerrainContributors);
            report.AppendLine("MixedLights=" + s_Configuration.MixedLights);
            report.AppendLine("Volumes=" + (s_Configuration.LocalVolumes + 1));
            report.AppendLine("BlueprintLocalVolumes=" + s_Configuration.LocalVolumes);
            report.AppendLine("PerSceneData=" + perSceneData);
            report.AppendLine("HasBakedData=" + hasBakedData);
            report.AppendLine("BakedDataFiles=" + dataFiles.Length);
            report.AppendLine("BakedDataBytes=" + dataBytes);
            foreach (string path in s_Configuration.PipelinePaths)
            {
                report.AppendLine("APVEnabledPipeline=" + path);
            }
            report.AppendLine("Result=PASS");
            WriteReport(report.ToString());
            Debug.Log("[D2DROID_G2_APV] PASS " + ReportRelative);
        }

        private static string[] FindBakedDataFiles()
        {
            string absolute = Path.GetFullPath(LightingFolder);
            if (!Directory.Exists(absolute))
            {
                return Array.Empty<string>();
            }
            return Directory.GetFiles(absolute, "*", SearchOption.AllDirectories)
                .Where(path => path.IndexOf("G2RogueCamp", StringComparison.OrdinalIgnoreCase) >= 0 &&
                               (path.EndsWith(".bytes", StringComparison.OrdinalIgnoreCase) ||
                                path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase)))
                .Where(path => !path.EndsWith("Lighting Settings.asset", StringComparison.OrdinalIgnoreCase) &&
                               !path.EndsWith("APV Baking Set.asset", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static void FinishWithFailure(Exception exception)
        {
            var report = new StringBuilder();
            report.AppendLine("G2 camp Unity official Adaptive Probe Volume bake");
            report.AppendLine("Result=FAIL");
            report.AppendLine("Error=" + exception.GetType().Name + ": " + exception.Message);
            WriteReport(report.ToString());
        }

        private static void WriteReport(string text)
        {
            string absolute = Path.GetFullPath(ReportRelative);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute) ?? "build/unity-reports");
            File.WriteAllText(absolute, text, new UTF8Encoding(false));
        }

        private static void EnsureAssetFolder(string folder)
        {
            string[] parts = folder.Split('/');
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

        private static SerializedProperty RequireProperty(SerializedObject serialized, string path)
        {
            SerializedProperty property = serialized.FindProperty(path);
            return property ?? throw new InvalidOperationException(
                serialized.targetObject.GetType().Name + " is missing serialized property " + path);
        }

        private static void SetNestedBool(SerializedObject serialized, string path, bool value)
        {
            RequireProperty(serialized, path).boolValue = value;
        }

        private static void SetNestedFloat(SerializedObject serialized, string path, float value)
        {
            RequireProperty(serialized, path).floatValue = value;
        }

        private static Type AdaptiveProbeVolumesType()
        {
            Type type = Type.GetType(
                "UnityEngine.Rendering.AdaptiveProbeVolumes, Unity.RenderPipelines.Core.Editor");
            if (type == null)
            {
                type = AppDomain.CurrentDomain.GetAssemblies()
                    .Select(assembly => assembly.GetType("UnityEngine.Rendering.AdaptiveProbeVolumes", false))
                    .FirstOrDefault(candidate => candidate != null);
            }
            return type ?? throw new InvalidOperationException(
                "Unity official AdaptiveProbeVolumes Editor API is unavailable.");
        }

        private static bool StartAdaptiveProbeVolumeBake()
        {
            MethodInfo method = AdaptiveProbeVolumesType().GetMethod(
                "BakeAsync", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            return method != null && method.Invoke(null, Array.Empty<object>()) is bool started && started;
        }

        private static bool IsProbeRuntimeReady()
        {
            ProbeReferenceVolume instance = ProbeReferenceVolume.instance;
            PropertyInfo enabled = typeof(ProbeReferenceVolume).GetProperty(
                "enabledBySRP", BindingFlags.Instance | BindingFlags.NonPublic);
            return instance != null && instance.isInitialized &&
                   enabled != null && enabled.GetValue(instance) is bool value && value;
        }

        private static string ProbeRuntimeStatus()
        {
            RenderPipelineAsset current = GraphicsSettings.currentRenderPipeline;
            string currentPath = current == null ? "none" : AssetDatabase.GetAssetPath(current);
            string lightProbeSystem = current is UniversalRenderPipelineAsset universal
                ? universal.lightProbeSystem.ToString()
                : "not-urp";
            return "CurrentPipeline=" + currentPath +
                   " LightProbeSystem=" + lightProbeSystem +
                   " ProbeReferenceInitialized=" + (ProbeReferenceVolume.instance?.isInitialized ?? false) +
                   " EnabledBySRP=" + IsProbeRuntimeReady();
        }

        private static bool IsAdaptiveProbeVolumeBakeRunning()
        {
            PropertyInfo property = AdaptiveProbeVolumesType().GetProperty(
                "isRunning", BindingFlags.Public | BindingFlags.Static);
            return property != null && property.GetValue(null) is bool running && running;
        }

        private static void CancelAdaptiveProbeVolumeBake()
        {
            MethodInfo method = AdaptiveProbeVolumesType().GetMethod(
                "Cancel", BindingFlags.Public | BindingFlags.Static, null, Type.EmptyTypes, null);
            method?.Invoke(null, Array.Empty<object>());
        }
    }
}
