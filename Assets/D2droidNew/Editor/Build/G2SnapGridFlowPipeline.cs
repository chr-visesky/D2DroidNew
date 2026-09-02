using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using DungeonArchitect;
using DungeonArchitect.Builders.SnapGridFlow;
using DungeonArchitect.Editors.Flow;
using DungeonArchitect.Editors.Flow.Impl;
using DungeonArchitect.Editors.Graphs;
using DungeonArchitect.Flow.Exec;
using DungeonArchitect.Flow.Impl.SnapGridFlow;
using DungeonArchitect.Flow.Impl.SnapGridFlow.Components;
using DungeonArchitect.Flow.Impl.SnapGridFlow.Tasks;
using DungeonArchitect.Flow.Items;
using DungeonArchitect.Frameworks.Snap;
using DungeonArchitect.Graphs;
using DungeonArchitect.UI.Impl.UnityEditor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Editor-only importer and evidence route for the Dungeon Architect-owned Rift pipeline.
    /// It maps admitted Synty modules into SnapGridFlow assets; it is not a runtime layout owner.
    /// </summary>
    public static class G2SnapGridFlowPipeline
    {
        private const string ReportPath = "build/unity-reports/g2-sgf-synty-module-kit-audit.txt";
        private const string ConfigureReportPath = "build/unity-reports/g2-sgf-synty-configuration.txt";
        private const string SmokeReportPath = "build/unity-reports/g2-sgf-synty-component-smoke.txt";
        private const string EnvironmentRoot = "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/";
        private const string PropRoot = "Assets/Synty/PolygonDungeonRealms/Prefabs/Props/";
        private const string OutputRoot = "Assets/D2droidNew/G2/SnapGridFlow";
        private const string ModuleRoot = OutputRoot + "/Modules";
        private const string ConnectionRoot = OutputRoot + "/Connections";
        private const string MarkerRoot = OutputRoot + "/Markers";
        private const string BoundsPath = OutputRoot + "/G2_SGF_ModuleBounds.asset";
        private const string DatabasePath = OutputRoot + "/G2_SGF_ModuleDB.asset";
        private const string FlowPath = OutputRoot + "/G2_SGF_Flow.asset";
        private const string MarkerPath = MarkerRoot + "/G2_SGF_PlaceableMarkers.prefab";
        private const string SampleFlowPath = "Assets/CodeRespawn/DungeonArchitect_Samples/DemoBuilder_SnapGridFlow_Simple/SGFGraph.asset";
        private const string DungeonPrefabPath = "Assets/CodeRespawn/DungeonArchitect/Prefabs/DungeonSnapGridFlow.prefab";

        private static readonly string[] FloorPrefabPaths =
        {
            EnvironmentRoot + "SM_Env_Dwarf_Floor_01.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Floor_02.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Floor_03.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Floor_04.prefab",
        };

        private static readonly string[] WallPrefabPaths =
        {
            EnvironmentRoot + "SM_Env_Dwarf_Wall_01.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_02.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_03.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_04.prefab",
        };

        private static readonly string[] DoorPrefabPaths =
        {
            EnvironmentRoot + "SM_Env_Dwarf_Wall_DoorFrame_Double_01.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_DoorFrame_Double_02.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_Archway_01.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_DoorFrame_Double_02.prefab",
        };

        private static readonly string[] PropPrefabPaths =
        {
            PropRoot + "SM_Prop_Barrel_01.prefab",
            PropRoot + "SM_Prop_Banner_01.prefab",
            PropRoot + "SM_Prop_Camp_Chest_01.prefab",
            PropRoot + "SM_Prop_Crate_Stack_01.prefab",
        };

        private static readonly string[] CandidatePrefabPaths =
        {
            EnvironmentRoot + "SM_Env_Dwarf_Floor_01.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Floor_02.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Floor_03.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Floor_04.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_01.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_02.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_03.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_04.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_DoorFrame_Double_01.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_DoorFrame_Double_02.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Wall_Archway_01.prefab",
            EnvironmentRoot + "SM_Env_Dwarf_Stairs_01.prefab",
            PropRoot + "SM_Prop_Barrel_01.prefab",
            PropRoot + "SM_Prop_Banner_01.prefab",
            PropRoot + "SM_Prop_Camp_Chest_01.prefab",
            PropRoot + "SM_Prop_Crate_Stack_01.prefab",
        };

        private sealed class ModuleSpec
        {
            public ModuleSpec(string name, Vector3Int chunks, string category, int variant, float weight)
            {
                Name = name;
                Chunks = chunks;
                Category = category;
                Variant = variant;
                Weight = weight;
            }

            public string Name { get; }
            public Vector3Int Chunks { get; }
            public string Category { get; }
            public int Variant { get; }
            public float Weight { get; }
        }

        // Mirrors the official DemoBuilder_SnapGridFlow_Simple production
        // pattern: a fixed 40m chunk, multi-chunk Room modules and explicit
        // SpawnRoom / GoalRoom categories.  The project only maps purchased
        // Dungeon Realms art onto that mature module contract.
        private static readonly ModuleSpec[] LargeArenaModuleSpecs =
        {
            new ModuleSpec("SpawnRoom_1x1", new Vector3Int(1, 1, 1), "SpawnRoom", 0, 1.0f),
            new ModuleSpec("Arena_1x1_A", new Vector3Int(1, 1, 1), "Room", 1, 0.35f),
            new ModuleSpec("Arena_2x1_A", new Vector3Int(2, 1, 1), "Room", 2, 1.0f),
            new ModuleSpec("Arena_2x1_B", new Vector3Int(1, 1, 2), "Room", 3, 1.0f),
            new ModuleSpec("Arena_2x2_A", new Vector3Int(2, 1, 2), "Room", 0, 1.4f),
            new ModuleSpec("Arena_2x2_B", new Vector3Int(2, 1, 2), "Room", 1, 1.2f),
            new ModuleSpec("GoalRoom_2x2", new Vector3Int(2, 1, 2), "GoalRoom", 2, 1.0f),
        };

        [MenuItem("D2droidNew/G2/Audit SnapGridFlow Synty Module Kit")]
        public static void AuditSyntyModuleKit()
        {
            var report = new StringBuilder();
            report.AppendLine("G2 SnapGridFlow Synty module-kit audit");
            report.AppendLine("Owner=DungeonArchitectSnapGridFlow");
            report.AppendLine("Source=PurchasedSyntyPolygonDungeonRealms");

            Scene previewScene = EditorSceneManager.NewPreviewScene();
            int admittedCount = 0;
            try
            {
                foreach (string assetPath in CandidatePrefabPaths)
                {
                    GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                    if (prefab == null)
                    {
                        report.AppendLine($"MISSING|{assetPath}");
                        continue;
                    }

                    GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, previewScene);
                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                    if (!TryCombineBounds(renderers, out Bounds bounds))
                    {
                        report.AppendLine($"NO_RENDERER|{assetPath}");
                        UnityEngine.Object.DestroyImmediate(instance);
                        continue;
                    }

                    int colliderCount = instance.GetComponentsInChildren<Collider>(true).Length;
                    int unsupportedPipelineShaderCount = 0;
                    int transparentMaterialCount = 0;
                    foreach (Renderer renderer in renderers)
                    {
                        foreach (Material material in renderer.sharedMaterials)
                        {
                            string shaderName = material == null || material.shader == null
                                ? "<missing>"
                                : material.shader.name;
                            bool builtInShader = shaderName == "Standard" ||
                                                 shaderName.StartsWith("Legacy Shaders/", StringComparison.Ordinal);
                            if (material == null || material.shader == null || !material.shader.isSupported || builtInShader)
                            {
                                unsupportedPipelineShaderCount++;
                            }
                            if (material != null && material.renderQueue >= 3000)
                            {
                                transparentMaterialCount++;
                            }
                        }
                    }

                    bool admitted = unsupportedPipelineShaderCount == 0 && transparentMaterialCount == 0;
                    if (admitted) admittedCount++;
                    report.AppendLine(
                        $"{(admitted ? "ADMIT" : "REJECT")}|{assetPath}|" +
                        $"Center={Format(bounds.center)}|Size={Format(bounds.size)}|" +
                        $"Renderers={renderers.Length}|Colliders={colliderCount}|" +
                        $"UnsupportedPipelineShaders={unsupportedPipelineShaderCount}|TransparentMaterials={transparentMaterialCount}");
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(previewScene);
            }

            report.AppendLine($"Admitted={admittedCount}");
            report.AppendLine($"Candidates={CandidatePrefabPaths.Length}");
            report.AppendLine(admittedCount == CandidatePrefabPaths.Length ? "Result=PASS" : "Result=FAIL");

            string absolutePath = ProjectAbsolutePath(ReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
            File.WriteAllText(absolutePath, report.ToString(), new UTF8Encoding(false));
            Debug.Log($"[D2DROID_G2_SGF_KIT_AUDIT] {report.ToString().Replace(Environment.NewLine, " ")}");
            if (admittedCount != CandidatePrefabPaths.Length)
            {
                throw new InvalidOperationException($"SnapGridFlow Synty kit admission failed. See {ReportPath}.");
            }
        }

        [MenuItem("D2droidNew/G2/Configure Synty SnapGridFlow")]
        public static void ConfigureSyntySnapGridFlow()
        {
            AuditSyntyModuleKit();
            EnsureFolder(OutputRoot);
            EnsureFolder(ModuleRoot);
            EnsureFolder(ConnectionRoot);
            EnsureFolder(MarkerRoot);

            SnapGridFlowModuleBounds bounds = ReplaceScriptableObject<SnapGridFlowModuleBounds>(BoundsPath);
            bounds.mode = SnapGridFlowModuleBoundsMode.Mode3D;
            bounds.chunkSize = new Vector3(40, 20, 40);
            bounds.doorOffsetY = 0;
            bounds.doorDrawSize = 5.0f;
            EditorUtility.SetDirty(bounds);

            GameObject markerPrefab = BuildPlaceableMarkerPrefab();
            var modules = new SnapGridFlowModule[LargeArenaModuleSpecs.Length];
            var report = new StringBuilder();
            report.AppendLine("G2 Synty SnapGridFlow configuration");
            report.AppendLine("LayoutOwner=DungeonArchitect.SnapGridFlow");
            report.AppendLine("ModuleAuthoring=EditorImporterUsingPurchasedSyntyModularPieces");
            report.AppendLine("FlowAuthoring=VendorFlowEditorUtilsAndOfficialSnapGridFlowTasks");
            report.AppendLine($"GoldenStructureReference={SampleFlowPath}");
            report.AppendLine("SpatialStyle=D3GreaterRiftLargeCombatSpaces");
            report.AppendLine($"ChunkSize={Format(bounds.chunkSize)}");

            for (int index = 0; index < modules.Length; index++)
            {
                ModuleSpec spec = LargeArenaModuleSpecs[index];
                int variant = spec.Variant;
                GameObject floorPrefab = RequirePrefab(FloorPrefabPaths[variant]);
                GameObject wallPrefab = RequirePrefab(WallPrefabPaths[variant]);
                GameObject doorPrefab = RequirePrefab(DoorPrefabPaths[variant]);
                GameObject propPrefab = RequirePrefab(PropPrefabPaths[variant]);
                GameObject connectionPrefab = BuildConnectionPrefab(variant, wallPrefab, doorPrefab);
                modules[index] = BuildRoomModulePrefab(
                    spec,
                    bounds,
                    floorPrefab,
                    wallPrefab,
                    connectionPrefab,
                    markerPrefab,
                    propPrefab);
                report.AppendLine(
                    $"MODULE|{AssetDatabase.GetAssetPath(modules[index])}|" +
                    $"Category={spec.Category}|Chunks={spec.Chunks}|Weight={spec.Weight:F2}|" +
                    $"Floor={FloorPrefabPaths[variant]}|Wall={WallPrefabPaths[variant]}|" +
                    $"Door={DoorPrefabPaths[variant]}|Prop={PropPrefabPaths[variant]}");
            }

            SnapGridFlowModuleDatabase database = ReplaceScriptableObject<SnapGridFlowModuleDatabase>(DatabasePath);
            database.ModuleBoundsAsset = bounds;
            database.Modules = modules.Select((module, index) => new SgfModuleDatabaseItem
            {
                ModulePrefab = module,
                Category = LargeArenaModuleSpecs[index].Category,
                allowRotation = true,
                SelectionWeight = LargeArenaModuleSpecs[index].Weight,
            }).ToArray();
            EditorUtility.SetDirty(database);

            if (!SnapGridFlowModuleDBCompiler.Build(database, out SnapGridFlowModuleDBCompiler.CompileResultEntry[] errors))
            {
                string errorText = string.Join(" | ", errors.Select(error => $"Module={error.moduleIndex}:{error.message}"));
                throw new InvalidOperationException("Dungeon Architect rejected the Synty module database: " + errorText);
            }

            if (!AssetDatabase.LoadAssetAtPath<SnapGridFlowAsset>(SampleFlowPath))
            {
                throw new FileNotFoundException("Official Dungeon Architect SnapGridFlow sample is required as the structure reference.", SampleFlowPath);
            }
            SnapGridFlowAsset authoredFlow = BuildProjectFlowAsset();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            SnapGridFlowAsset flow = AssetDatabase.LoadAssetAtPath<SnapGridFlowAsset>(FlowPath);
            int connectionCount = database.Modules.Sum(item => item.Connections == null ? 0 : item.Connections.Length);
            int expectedConnectionCount = LargeArenaModuleSpecs.Sum(spec => ExpectedConnectionCount(spec.Chunks));
            int markerTemplateCount = database.Modules.Sum(item => item.AvailableMarkers == null ? 0 : item.AvailableMarkers.Length);
            report.AppendLine($"ModuleCount={database.Modules.Length}");
            report.AppendLine($"CompiledConnections={connectionCount}");
            report.AppendLine($"ExpectedConnections={expectedConnectionCount}");
            report.AppendLine($"CompiledMarkerTemplates={markerTemplateCount}");
            report.AppendLine($"Flow={FlowPath}");
            report.AppendLine($"FlowLoaded={flow != null && authoredFlow != null}");
            report.AppendLine(errors.Length == 0 && flow != null && connectionCount == expectedConnectionCount
                ? "Result=PASS"
                : "Result=FAIL");
            WriteReport(ConfigureReportPath, report);

            if (flow == null || connectionCount != expectedConnectionCount)
            {
                throw new InvalidOperationException($"SnapGridFlow configuration did not pass. See {ConfigureReportPath}.");
            }
            Debug.Log($"[D2DROID_G2_SGF_CONFIGURE] {report.ToString().Replace(Environment.NewLine, " ")}");
        }

        private static SnapGridFlowAsset BuildProjectFlowAsset()
        {
            AssetDatabase.DeleteAsset(FlowPath);
            var flow = ScriptableObject.CreateInstance<SnapGridFlowAsset>();
            AssetDatabase.CreateAsset(flow, FlowPath);
            var platform = new UnityEditorUIPlatform();
            FlowEditorUtils.InitAsset(flow, platform);
            var graphBuilder = new EditorGraphBuilder(flow.execGraph, flow, platform, null);

            FlowExecRuleGraphNode gridNode = AddTaskNode<SGFLayoutTaskCreateGrid>(flow, graphBuilder, new Vector2(0, 0));
            var gridTask = (SGFLayoutTaskCreateGrid)gridNode.task;
            gridTask.description = "G2 finite 2D topology grid";
            gridTask.resolution = new Vector3Int(8, 1, 9);

            FlowExecRuleGraphNode mainNode = AddTaskNode<SGFLayoutTaskCreateMainPath>(flow, graphBuilder, new Vector2(0, 160));
            var mainTask = (SGFLayoutTaskCreateMainPath)mainNode.task;
            mainTask.description = "G2 continuous Rift route";
            mainTask.pathSize = 12;
            mainTask.pathName = "main";
            mainTask.startMarkerName = "SpawnPoint";
            mainTask.goalMarkerName = "LevelGoal";
            mainTask.snapModuleCategories = new[] { "Room" };
            mainTask.categoryConstraintMode = SGFLayoutTaskCreateMainPath.NodeConstraintType.StartEndNode;
            mainTask.startNodeCategoryConstraints = new[] { "SpawnRoom" };
            mainTask.endNodeCategoryConstraints = new[] { "GoalRoom" };
            mainTask.numParallelSearches = 4;
            mainTask.maxFramesToProcess = 5000;

            FlowExecRuleGraphNode enemyNode = AddTaskNode<SGFLayoutTaskSpawnItems>(flow, graphBuilder, new Vector2(0, 320));
            var enemyTask = (SGFLayoutTaskSpawnItems)enemyNode.task;
            enemyTask.description = "ORK enemy marker intents";
            enemyTask.paths = new[] { "main" };
            enemyTask.itemType = FlowGraphItemType.Enemy;
            enemyTask.markerName = "Grunt";
            enemyTask.minCount = 1;
            enemyTask.maxCount = 4;

            FlowExecRuleGraphNode rewardNode = AddTaskNode<SGFLayoutTaskSpawnItems>(flow, graphBuilder, new Vector2(0, 480));
            var rewardTask = (SGFLayoutTaskSpawnItems)rewardNode.task;
            rewardTask.description = "libd2 reward marker intent";
            rewardTask.paths = new[] { "main_goal" };
            rewardTask.itemType = FlowGraphItemType.Bonus;
            rewardTask.markerName = "Chest";
            rewardTask.minCount = 1;
            rewardTask.maxCount = 1;

            FlowExecRuleGraphNode finalizeNode = AddTaskNode<SGFLayoutTaskFinalizeGraph>(flow, graphBuilder, new Vector2(0, 640));
            finalizeNode.task.description = "Dungeon Architect topology finalization";
            flow.execGraph.resultNode.Position = new Vector2(0, 800);

            Link(graphBuilder, gridNode, mainNode);
            Link(graphBuilder, mainNode, enemyNode);
            Link(graphBuilder, enemyNode, rewardNode);
            Link(graphBuilder, rewardNode, finalizeNode);
            Link(graphBuilder, finalizeNode, flow.execGraph.resultNode);

            EditorUtility.SetDirty(flow);
            EditorUtility.SetDirty(flow.execGraph);
            return flow;
        }

        private static FlowExecRuleGraphNode AddTaskNode<TTask>(
            SnapGridFlowAsset flow,
            EditorGraphBuilder graphBuilder,
            Vector2 position)
            where TTask : FlowExecTask
        {
            FlowExecRuleGraphNode node = graphBuilder.CreateNode<FlowExecRuleGraphNode>();
            node.Position = position;
            TTask task = ScriptableObject.CreateInstance<TTask>();
            task.hideFlags = HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(task, flow);
            node.task = task;
            EditorUtility.SetDirty(node);
            EditorUtility.SetDirty(task);
            return node;
        }

        private static void Link(EditorGraphBuilder graphBuilder, FlowExecGraphNodeBase source, FlowExecGraphNodeBase destination)
        {
            if (graphBuilder.LinkNodes<GraphLink>(source.OutputPin, destination.InputPin) == null)
            {
                throw new InvalidOperationException($"Failed to link Dungeon Architect flow nodes {source.name} -> {destination.name}.");
            }
        }

        [MenuItem("D2droidNew/G2/Smoke Synty SnapGridFlow")]
        public static void SmokeSyntySnapGridFlow()
        {
            SnapGridFlowAsset flow = AssetDatabase.LoadAssetAtPath<SnapGridFlowAsset>(FlowPath);
            SnapGridFlowModuleDatabase database = AssetDatabase.LoadAssetAtPath<SnapGridFlowModuleDatabase>(DatabasePath);
            GameObject dungeonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonPrefabPath);
            if (flow == null || database == null || dungeonPrefab == null)
            {
                throw new InvalidOperationException("Run ConfigureSnapGridFlow before the component smoke.");
            }

            BuildSnapshot first = BuildSnapshotForSeed(197);
            BuildSnapshot repeat = BuildSnapshotForSeed(197);
            BuildSnapshot alternate = BuildSnapshotForSeed(313);
            bool deterministic = first.Signature == repeat.Signature;
            bool seedVaries = first.Signature != alternate.Signature;
            bool navigationOwnedByDungeonArchitect =
                first.NavigationType == typeof(DungeonRuntimeNavigation).FullName && first.RuntimeNavigationEnabled;

            var report = new StringBuilder();
            report.AppendLine("G2 Synty SnapGridFlow component smoke");
            report.AppendLine("LayoutOwner=DungeonArchitect.Builders.SnapGridFlow.SnapGridFlowBuilder");
            report.AppendLine("ModuleResolverOwner=DungeonArchitect.Flow.Impl.SnapGridFlow.SgfLayoutModuleResolver");
            report.AppendLine("NavigationOwner=DungeonArchitect.DungeonRuntimeNavigation");
            AppendSnapshot(report, first);
            AppendSnapshot(report, repeat);
            AppendSnapshot(report, alternate);
            report.AppendLine($"SameSeedDeterministic={deterministic}");
            report.AppendLine($"DifferentSeedVaries={seedVaries}");
            report.AppendLine($"DungeonArchitectNavigationConfigured={navigationOwnedByDungeonArchitect}");
            bool passed = deterministic && seedVaries && navigationOwnedByDungeonArchitect &&
                           first.ModuleCount > 0 && repeat.ModuleCount == first.ModuleCount && alternate.ModuleCount > 0 &&
                           first.OverlappingModuleCenters == 0 && repeat.OverlappingModuleCenters == 0 &&
                           alternate.OverlappingModuleCenters == 0 &&
                           first.OverlappingModuleBounds == 0 && repeat.OverlappingModuleBounds == 0 &&
                           alternate.OverlappingModuleBounds == 0 &&
                           first.LargeCombatModuleRatio >= 0.65f && alternate.LargeCombatModuleRatio >= 0.65f &&
                           first.SpawnRoomCount == 1 && first.GoalRoomCount == 1 &&
                           alternate.SpawnRoomCount == 1 && alternate.GoalRoomCount == 1;
            report.AppendLine(passed ? "Result=PASS" : "Result=FAIL");
            WriteReport(SmokeReportPath, report);
            Debug.Log($"[D2DROID_G2_SGF_SMOKE] {report.ToString().Replace(Environment.NewLine, " ")}");
            if (!passed)
            {
                throw new InvalidOperationException($"SnapGridFlow component smoke failed. See {SmokeReportPath}.");
            }
        }

        private sealed class BuildSnapshot
        {
            public int Seed;
            public int ModuleCount;
            public int SpawnedModuleCount;
            public int MarkerCount;
            public int OverlappingModuleCenters;
            public int OverlappingModuleBounds;
            public int LargeCombatModuleCount;
            public int CombatModuleCount;
            public int SpawnRoomCount;
            public int GoalRoomCount;
            public float LargeCombatModuleRatio;
            public string NavigationType;
            public bool RuntimeNavigationEnabled;
            public string Signature;
        }

        private static BuildSnapshot BuildSnapshotForSeed(int seed)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject dungeonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DungeonPrefabPath);
            SnapGridFlowAsset flow = AssetDatabase.LoadAssetAtPath<SnapGridFlowAsset>(FlowPath);
            SnapGridFlowModuleDatabase database = AssetDatabase.LoadAssetAtPath<SnapGridFlowModuleDatabase>(DatabasePath);
            if (dungeonPrefab == null || flow == null || database == null)
            {
                throw new InvalidOperationException("SnapGridFlow smoke assets were unloaded or are missing after scene reset.");
            }
            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(dungeonPrefab, scene);
            root.name = $"G2_SGF_ComponentSmoke_{seed}";
            Dungeon dungeon = root.GetComponent<Dungeon>();
            SnapGridFlowConfig config = root.GetComponent<SnapGridFlowConfig>();
            SnapGridFlowModel model = root.GetComponent<SnapGridFlowModel>();
            if (dungeon == null || config == null || model == null)
            {
                throw new InvalidOperationException("Dungeon Architect SnapGridFlow prefab is missing its official components.");
            }

            // The official SnapGridFlow prefab ships with debugDraw enabled for authoring.
            // Production and evidence builds must use the component's supported switch,
            // otherwise Dungeon Architect creates a bright green graph overlay.
            dungeon.debugDraw = false;
            config.flowGraph = flow;
            config.moduleDatabase = database;
            config.numGraphRetries = 200;
            config.maxResolverFrames = 20000;
            config.nonRepeatingRooms = 2;
            dungeon.SetSeed(seed);
            DungeonRuntimeNavigation navigation = root.GetComponent<DungeonRuntimeNavigation>();
            if (navigation == null)
            {
                navigation = root.AddComponent<DungeonRuntimeNavigation>();
            }
            navigation.enableRuntimeNavigation = true;
            navigation.boundsPadding = new Vector3(2, 2, 2);
            navigation.bakeTerrain = false;

            SnapGridFlowConfig activeConfig = dungeon.Config as SnapGridFlowConfig;
            if (activeConfig == null)
            {
                throw new InvalidOperationException("Dungeon Architect did not expose its SnapGridFlow config through Dungeon.Config.");
            }
            activeConfig.flowGraph = flow;
            activeConfig.moduleDatabase = database;
            if (activeConfig.flowGraph == null || activeConfig.moduleDatabase == null)
            {
                throw new InvalidOperationException("SnapGridFlow config lost its flow or module database before build.");
            }

            dungeon.Build();
            SgfModuleNode[] modules = model.snapModules ?? Array.Empty<SgfModuleNode>();
            SgfModuleNode[] validModules = modules
                .Where(module => module != null && module.ModuleDBItem != null && module.ModuleDBItem.ModulePrefab != null)
                .ToArray();
            Vector3[] centers = validModules
                .Select(module => module.WorldTransform.MultiplyPoint(module.ModuleDBItem.ModuleBounds.center))
                .ToArray();
            int overlappingModuleCenters = 0;
            int overlappingModuleBounds = 0;
            var worldBounds = new List<Bounds>();
            for (int a = 0; a < centers.Length; a++)
            {
                for (int b = a + 1; b < centers.Length; b++)
                {
                    if (Vector3.Distance(centers[a], centers[b]) < 0.25f)
                    {
                        overlappingModuleCenters++;
                    }
                }

                SgfModuleDatabaseItem item = validModules[a].ModuleDBItem;
                Matrix4x4 matrix = validModules[a].WorldTransform;
                Bounds local = item.ModuleBounds;
                Vector3 worldCenter = matrix.MultiplyPoint(local.center);
                Vector3 axisX = matrix.MultiplyVector(new Vector3(local.size.x, 0, 0));
                Vector3 axisY = matrix.MultiplyVector(new Vector3(0, local.size.y, 0));
                Vector3 axisZ = matrix.MultiplyVector(new Vector3(0, 0, local.size.z));
                Vector3 worldSize = new Vector3(
                    Mathf.Abs(axisX.x) + Mathf.Abs(axisY.x) + Mathf.Abs(axisZ.x),
                    Mathf.Abs(axisX.y) + Mathf.Abs(axisY.y) + Mathf.Abs(axisZ.y),
                    Mathf.Abs(axisX.z) + Mathf.Abs(axisY.z) + Mathf.Abs(axisZ.z));
                worldBounds.Add(new Bounds(worldCenter, worldSize));
            }
            for (int a = 0; a < worldBounds.Count; a++)
            {
                for (int b = a + 1; b < worldBounds.Count; b++)
                {
                    Bounds firstBounds = worldBounds[a];
                    Bounds secondBounds = worldBounds[b];
                    float overlapX = Mathf.Min(firstBounds.max.x, secondBounds.max.x) -
                                     Mathf.Max(firstBounds.min.x, secondBounds.min.x);
                    float overlapZ = Mathf.Min(firstBounds.max.z, secondBounds.max.z) -
                                     Mathf.Max(firstBounds.min.z, secondBounds.min.z);
                    if (overlapX > 0.25f && overlapZ > 0.25f)
                    {
                        overlappingModuleBounds++;
                    }
                }
            }
            int combatModuleCount = validModules.Count(module => module.ModuleDBItem.Category == "Room");
            int largeCombatModuleCount = validModules.Count(module =>
                module.ModuleDBItem.Category == "Room" &&
                module.ModuleDBItem.NumChunks.x * module.ModuleDBItem.NumChunks.z >= 2);
            int spawnRoomCount = validModules.Count(module => module.ModuleDBItem.Category == "SpawnRoom");
            int goalRoomCount = validModules.Count(module => module.ModuleDBItem.Category == "GoalRoom");
            string signature = string.Join(";", validModules
                .Select(module =>
                {
                    Matrix4x4 matrix = module.WorldTransform;
                    Vector3 center = matrix.MultiplyPoint(module.ModuleDBItem.ModuleBounds.center);
                    Vector3 forward = matrix.MultiplyVector(Vector3.forward).normalized;
                    return $"{module.ModuleDBItem.ModulePrefab.name}@" +
                           $"{center.x:F2},{center.y:F2},{center.z:F2}:" +
                           $"{forward.x:F2},{forward.y:F2},{forward.z:F2}";
                })
                .OrderBy(value => value, StringComparer.Ordinal));
            return new BuildSnapshot
            {
                Seed = seed,
                ModuleCount = modules.Length,
                SpawnedModuleCount = modules.Count(module => module != null && module.SpawnedModule != null),
                MarkerCount = dungeon.Markers == null ? 0 : dungeon.Markers.GetMarkerList().Length,
                OverlappingModuleCenters = overlappingModuleCenters,
                OverlappingModuleBounds = overlappingModuleBounds,
                LargeCombatModuleCount = largeCombatModuleCount,
                CombatModuleCount = combatModuleCount,
                SpawnRoomCount = spawnRoomCount,
                GoalRoomCount = goalRoomCount,
                LargeCombatModuleRatio = combatModuleCount == 0 ? 0 : (float)largeCombatModuleCount / combatModuleCount,
                NavigationType = navigation.GetType().FullName,
                RuntimeNavigationEnabled = navigation.enableRuntimeNavigation,
                Signature = signature,
            };
        }

        private static void AppendSnapshot(StringBuilder report, BuildSnapshot snapshot)
        {
            report.AppendLine(
                $"BUILD|Seed={snapshot.Seed}|Modules={snapshot.ModuleCount}|" +
                $"SpawnedModules={snapshot.SpawnedModuleCount}|Markers={snapshot.MarkerCount}|" +
                $"OverlappingModuleCenters={snapshot.OverlappingModuleCenters}|" +
                $"OverlappingModuleBounds={snapshot.OverlappingModuleBounds}|" +
                $"LargeCombatModules={snapshot.LargeCombatModuleCount}/{snapshot.CombatModuleCount}|" +
                $"LargeCombatModuleRatio={snapshot.LargeCombatModuleRatio:F2}|" +
                $"SpawnRooms={snapshot.SpawnRoomCount}|GoalRooms={snapshot.GoalRoomCount}|WideConnection=10m|" +
                $"Navigation={snapshot.NavigationType}|RuntimeNavigationEnabled={snapshot.RuntimeNavigationEnabled}|" +
                $"Signature={snapshot.Signature}");
        }

        private static GameObject BuildPlaceableMarkerPrefab()
        {
            AssetDatabase.DeleteAsset(MarkerPath);
            var root = new GameObject("G2_SGF_PlaceableMarkers");
            try
            {
                PlaceableMarker marker = root.AddComponent<PlaceableMarker>();
                marker.supportedMarkers = new[]
                {
                    "SpawnPoint", "LevelGoal", "Grunt", "Chest",
                    "KeyRed", "KeyGreen", "KeyBlue", "KeyYellow",
                };
                marker.debugColor = new Color(0.85f, 0.15f, 0.1f, 1);
                marker.debugText = "G2 ORK marker binding point";
                return PrefabUtility.SaveAsPrefabAsset(root, MarkerPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static GameObject BuildConnectionPrefab(int variant, GameObject wallPrefab, GameObject doorPrefab)
        {
            string path = $"{ConnectionRoot}/G2_SGF_Connection_{variant + 1:00}.prefab";
            AssetDatabase.DeleteAsset(path);
            var root = new GameObject($"G2_SGF_Connection_{variant + 1:00}");
            try
            {
                SnapConnection connection = root.AddComponent<SnapConnection>();
                GameObject wallState = new GameObject("WallState_10m");
                wallState.transform.SetParent(root.transform, false);
                AddNestedPrefab(wallPrefab, wallState.transform, Vector3.zero, Quaternion.identity, "Wall_Left");
                AddNestedPrefab(wallPrefab, wallState.transform, new Vector3(5, 0, 0), Quaternion.identity, "Wall_Right");

                GameObject doorState = new GameObject("DoorState_10m");
                doorState.transform.SetParent(root.transform, false);
                AddNestedPrefab(doorPrefab, doorState.transform, Vector3.zero, Quaternion.identity, "WideDoor_Left");
                AddNestedPrefab(doorPrefab, doorState.transform, new Vector3(5, 0, 0), Quaternion.identity, "WideDoor_Right");

                wallState.SetActive(true);
                doorState.SetActive(false);
                connection.wallObject = wallState;
                connection.doorObject = doorState;
                connection.category = string.Empty;
                connection.connectionState = SnapConnectionState.Wall;
                return PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static SnapGridFlowModule BuildRoomModulePrefab(
            ModuleSpec spec,
            SnapGridFlowModuleBounds bounds,
            GameObject floorPrefab,
            GameObject wallPrefab,
            GameObject connectionPrefab,
            GameObject markerPrefab,
            GameObject propPrefab)
        {
            string path = $"{ModuleRoot}/G2_SGF_DungeonRealms_{spec.Name}.prefab";
            AssetDatabase.DeleteAsset(path);
            var root = new GameObject($"G2_SGF_DungeonRealms_{spec.Name}");
            try
            {
                SnapGridFlowModule module = root.AddComponent<SnapGridFlowModule>();
                module.moduleBounds = bounds;
                module.numChunks = spec.Chunks;
                module.drawBounds = true;

                int tilesX = spec.Chunks.x * 8;
                int tilesZ = spec.Chunks.z * 8;
                float width = spec.Chunks.x * bounds.chunkSize.x;
                float depth = spec.Chunks.z * bounds.chunkSize.z;
                for (int z = 0; z < tilesZ; z++)
                {
                    for (int x = 0; x < tilesX; x++)
                    {
                        AddNestedPrefab(
                            floorPrefab,
                            root.transform,
                            new Vector3((x + 1) * 5.0f, 0, z * 5.0f),
                            Quaternion.identity,
                            $"Floor_{x}_{z}");
                    }
                }

                AddPerimeter(wallPrefab, connectionPrefab, root.transform, Side.North, width, depth, spec.Chunks.x);
                AddPerimeter(wallPrefab, connectionPrefab, root.transform, Side.South, width, depth, spec.Chunks.x);
                AddPerimeter(wallPrefab, connectionPrefab, root.transform, Side.East, width, depth, spec.Chunks.z);
                AddPerimeter(wallPrefab, connectionPrefab, root.transform, Side.West, width, depth, spec.Chunks.z);

                int markerIndex = 0;
                for (float z = 10; z <= depth - 10; z += 10)
                {
                    for (float x = 10; x <= width - 10; x += 10)
                    {
                        AddNestedPrefab(
                            markerPrefab,
                            root.transform,
                            new Vector3(x, 0.2f, z),
                            Quaternion.Euler(0, markerIndex * 37, 0),
                            $"Marker_{++markerIndex:00}");
                    }
                }

                AddNestedPrefab(
                    propPrefab,
                    root.transform,
                    new Vector3(6.0f + spec.Variant * 0.35f, 0, depth - 6.0f),
                    Quaternion.Euler(0, 45 + spec.Variant * 30, 0),
                    "DungeonRealms_PropClusterSeed");

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
                return saved.GetComponent<SnapGridFlowModule>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private enum Side
        {
            North,
            East,
            South,
            West,
        }

        private static int ExpectedConnectionCount(Vector3Int chunks)
        {
            return chunks.x * 2 + chunks.z * 2;
        }

        private static void AddPerimeter(
            GameObject wallPrefab,
            GameObject connectionPrefab,
            Transform parent,
            Side side,
            float width,
            float depth,
            int connectionCount)
        {
            float sideLength = side == Side.North || side == Side.South ? width : depth;
            var connectionCenters = new HashSet<float>();
            for (int index = 0; index < connectionCount; index++)
            {
                connectionCenters.Add(20.0f + index * 40.0f);
            }

            int segments = Mathf.RoundToInt(sideLength / 5.0f);
            for (int segment = 0; segment < segments; segment++)
            {
                float segmentCenter = segment * 5.0f + 2.5f;
                bool insideWideOpening = connectionCenters.Any(center => Mathf.Abs(segmentCenter - center) < 5.0f);
                if (insideWideOpening)
                {
                    continue;
                }
                GetBoundaryTransform(side, segmentCenter, width, depth, out Vector3 wallPosition, out float wallYaw);
                // Synty wall prefabs have their origin 2.5m to the right of
                // their visual center.  This offset puts each 5m segment on
                // the mature module grid without modifying vendor assets.
                wallPosition += Quaternion.Euler(0, wallYaw, 0) * new Vector3(2.5f, 0, 0);
                AddNestedPrefab(
                    wallPrefab,
                    parent,
                    wallPosition,
                    Quaternion.Euler(0, wallYaw, 0),
                    $"Wall_{side}_{segment:00}");
            }

            foreach (float center in connectionCenters.OrderBy(value => value))
            {
                GetBoundaryTransform(side, center, width, depth, out Vector3 connectionPosition, out float connectionYaw);
                AddConnection(
                    connectionPrefab,
                    parent,
                    connectionPosition,
                    connectionYaw,
                    $"Connection_{side}_{center:00}");
            }
        }

        private static void GetBoundaryTransform(
            Side side,
            float along,
            float width,
            float depth,
            out Vector3 position,
            out float yaw)
        {
            switch (side)
            {
                case Side.North:
                    position = new Vector3(along, 0, depth);
                    yaw = 0;
                    break;
                case Side.East:
                    position = new Vector3(width, 0, along);
                    yaw = 90;
                    break;
                case Side.South:
                    position = new Vector3(along, 0, 0);
                    yaw = 180;
                    break;
                default:
                    position = new Vector3(0, 0, along);
                    yaw = 270;
                    break;
            }
        }

        private static void AddConnection(GameObject prefab, Transform parent, Vector3 position, float yaw, string name)
        {
            AddNestedPrefab(prefab, parent, position, Quaternion.Euler(0, yaw, 0), name);
        }

        private static GameObject AddNestedPrefab(
            GameObject prefab,
            Transform parent,
            Vector3 localPosition,
            Quaternion localRotation,
            string name)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = localRotation;
            instance.transform.localScale = Vector3.one;
            return instance;
        }

        private static GameObject RequirePrefab(string path)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                throw new FileNotFoundException("Required purchased Synty prefab is missing.", path);
            }
            return prefab;
        }

        private static T ReplaceScriptableObject<T>(string path) where T : ScriptableObject
        {
            AssetDatabase.DeleteAsset(path);
            T asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            string normalized = path.Replace('\\', '/');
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

        private static void WriteReport(string projectPath, StringBuilder report)
        {
            string absolutePath = ProjectAbsolutePath(projectPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
            File.WriteAllText(absolutePath, report.ToString(), new UTF8Encoding(false));
        }

        private static bool TryCombineBounds(Renderer[] renderers, out Bounds bounds)
        {
            bounds = default;
            bool initialized = false;
            foreach (Renderer renderer in renderers)
            {
                if (!initialized)
                {
                    bounds = renderer.bounds;
                    initialized = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            return initialized;
        }

        private static string Format(Vector3 value)
        {
            return $"({value.x:F3},{value.y:F3},{value.z:F3})";
        }

        private static string ProjectAbsolutePath(string projectPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));
        }
    }
}
