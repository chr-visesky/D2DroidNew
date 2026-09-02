using System;
using System.IO;
using System.Linq;
using System.Text;
using D2droidNew.Rift;
using DungeonArchitect;
using DungeonArchitect.Builders.SnapGridFlow;
using DungeonArchitect.Builders.SnapGridFlow.DebugVisuals;
using DungeonArchitect.Flow.Impl.SnapGridFlow;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Narrow Editor adapter that replaces the rejected GridDungeon scene wiring with
    /// the verified Dungeon Architect SnapGridFlow prefab and project configuration.
    /// It does not build room topology or spawn gameplay actors.
    /// </summary>
    public static class G2SnapGridFlowSceneMigrator
    {
        private const string FlowPath = "Assets/D2droidNew/G2/SnapGridFlow/G2_SGF_Flow.asset";
        private const string DatabasePath = "Assets/D2droidNew/G2/SnapGridFlow/G2_SGF_ModuleDB.asset";
        private const string DungeonPrefabPath = "Assets/CodeRespawn/DungeonArchitect/Prefabs/DungeonSnapGridFlow.prefab";
        private const string ReportPath = "build/unity-reports/g2-rift-snapgridflow-scene-migration.txt";

        [MenuItem("D2droidNew/G2/Migrate Rift Scene To SnapGridFlow")]
        public static void ConfigureRiftScene()
        {
            SnapGridFlowAsset flow = RequireAsset<SnapGridFlowAsset>(FlowPath);
            SnapGridFlowModuleDatabase database = RequireAsset<SnapGridFlowModuleDatabase>(DatabasePath);
            GameObject dungeonPrefab = RequireAsset<GameObject>(DungeonPrefabPath);

            Scene scene = EditorSceneManager.OpenScene(G2ProjectSetup.RiftScenePath, OpenSceneMode.Single);
            G2RiftController controller = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<G2RiftController>(true))
                .SingleOrDefault();
            if (controller == null)
            {
                throw new InvalidOperationException("The existing G2 Rift scene has no G2RiftController to adapt.");
            }

            Dungeon[] legacyDungeons = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Dungeon>(true))
                .ToArray();
            foreach (Dungeon legacyDungeon in legacyDungeons)
            {
                UnityEngine.Object.DestroyImmediate(legacyDungeon.gameObject);
            }
            Unity.AI.Navigation.NavMeshSurface legacyNavigation = controller.GetComponent<Unity.AI.Navigation.NavMeshSurface>();
            if (legacyNavigation != null)
            {
                UnityEngine.Object.DestroyImmediate(legacyNavigation);
            }

            var dungeons = new Dungeon[RiftRunState.RequiredFloorCount];
            var models = new SnapGridFlowModel[RiftRunState.RequiredFloorCount];
            float floorVerticalSpacing = Mathf.Max(30.0f, database.ModuleBoundsAsset.chunkSize.y + 10.0f);
            for (int index = 0; index < RiftRunState.RequiredFloorCount; index++)
            {
                GameObject floor = (GameObject)PrefabUtility.InstantiatePrefab(dungeonPrefab, scene);
                floor.name = $"[DA SGF] Continuous Floor {index + 1}";
                floor.transform.SetParent(controller.transform, false);
                floor.transform.localPosition = new Vector3(0, index * floorVerticalSpacing, 0);

                Dungeon dungeon = floor.GetComponent<Dungeon>();
                SnapGridFlowConfig config = floor.GetComponent<SnapGridFlowConfig>();
                SnapGridFlowModel model = floor.GetComponent<SnapGridFlowModel>();
                if (dungeon == null || config == null || model == null)
                {
                    throw new InvalidOperationException("Official Dungeon Architect SnapGridFlow prefab is incomplete.");
                }
                dungeon.debugDraw = false;
                config.flowGraph = flow;
                config.moduleDatabase = database;
                config.numGraphRetries = 200;
                config.maxResolverFrames = 20000;
                config.nonRepeatingRooms = 2;

                DungeonRuntimeNavigation navigation = floor.GetComponent<DungeonRuntimeNavigation>();
                if (navigation == null)
                {
                    navigation = floor.AddComponent<DungeonRuntimeNavigation>();
                }
                navigation.enableRuntimeNavigation = true;
                navigation.boundsPadding = new Vector3(2, 2, 2);
                navigation.bakeTerrain = false;
                var serializedNavigation = new SerializedObject(navigation);
                SerializedProperty sourceType = serializedNavigation.FindProperty("meshSourceType");
                if (sourceType == null)
                {
                    throw new InvalidOperationException("DungeonRuntimeNavigation no longer exposes its serialized source-type setting.");
                }
                sourceType.enumValueIndex = (int)DungeonNavMeshSourceType.Collision;
                serializedNavigation.ApplyModifiedPropertiesWithoutUndo();
                dungeons[index] = dungeon;
                models[index] = model;
            }

            // Clear any authoring visualization left by a prior build. Runtime geometry
            // remains owned by Dungeon Architect; only its optional graph overlay is removed.
            foreach (SnapGridFlowDebugComponent debugComponent in scene.GetRootGameObjects()
                         .SelectMany(root => root.GetComponentsInChildren<SnapGridFlowDebugComponent>(true))
                         .ToArray())
            {
                UnityEngine.Object.DestroyImmediate(debugComponent.gameObject);
            }

            var serializedController = new SerializedObject(controller);
            SetObjectArray(serializedController.FindProperty("floorDungeons"), dungeons.Cast<UnityEngine.Object>().ToArray());
            SetObjectArray(serializedController.FindProperty("floorModels"), models.Cast<UnityEngine.Object>().ToArray());
            serializedController.ApplyModifiedPropertiesWithoutUndo();

            G2OrkCombatBridge combat = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<G2OrkCombatBridge>(true))
                .SingleOrDefault();
            if (combat == null)
            {
                throw new InvalidOperationException("The Rift controller has no ORK combat bridge to defer until Dungeon Architect is ready.");
            }
            var serializedCombat = new SerializedObject(combat);
            SerializedProperty waitForDungeonSpawn = serializedCombat.FindProperty("waitForDungeonSpawn");
            if (waitForDungeonSpawn == null)
            {
                throw new InvalidOperationException("The ORK bridge no longer exposes the Dungeon Architect lifecycle gate.");
            }
            waitForDungeonSpawn.boolValue = true;
            serializedCombat.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(combat);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, G2ProjectSetup.RiftScenePath);

            var report = new StringBuilder();
            report.AppendLine("G2 Rift SnapGridFlow scene migration");
            report.AppendLine($"Scene={G2ProjectSetup.RiftScenePath}");
            report.AppendLine($"RemovedLegacyDungeonObjects={legacyDungeons.Length}");
            report.AppendLine($"SnapGridFlowFloors={dungeons.Length}");
            report.AppendLine($"FloorVerticalSpacing={floorVerticalSpacing:F1}");
            report.AppendLine($"Flow={FlowPath}");
            report.AppendLine($"ModuleDatabase={DatabasePath}");
            report.AppendLine("LayoutOwner=DungeonArchitect.SnapGridFlowBuilder");
            report.AppendLine("NavigationOwner=DungeonArchitect.DungeonRuntimeNavigation");
            report.AppendLine("NavigationSource=Collision (purchased Synty colliders; mesh ReadWrite remains disabled)");
            report.AppendLine("GameplayMarkerConsumer=G2RiftController narrow adapter -> ORK");
            report.AppendLine("DungeonArchitectDebugDraw=false");
            report.AppendLine("Result=PASS");
            string absoluteReportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ReportPath));
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteReportPath));
            File.WriteAllText(absoluteReportPath, report.ToString(), new UTF8Encoding(false));
            Debug.Log($"[D2DROID_G2_SGF_SCENE] {report.ToString().Replace(Environment.NewLine, " ")}");
        }

        private static void SetObjectArray(SerializedProperty property, UnityEngine.Object[] values)
        {
            if (property == null)
            {
                throw new InvalidOperationException("G2RiftController serialized contract is missing a SnapGridFlow array.");
            }
            property.arraySize = values.Length;
            for (int index = 0; index < values.Length; index++)
            {
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
            }
        }

        private static T RequireAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new FileNotFoundException("Required SnapGridFlow asset is missing.", path);
            }
            return asset;
        }
    }
}
