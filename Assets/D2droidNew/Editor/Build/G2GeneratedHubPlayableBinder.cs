using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using D2droidNew.Rift;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Editor-only adapter that binds ORK and Unity gameplay components to the
    /// fixed Gaia/GeNa Hub output.  It never places environment Prefabs or owns
    /// the camp layout; positions are consumed from semantic Blueprint anchors.
    /// </summary>
    public static class G2GeneratedHubPlayableBinder
    {
        private const string ReportPath = "build/unity-reports/g2-production-camp-binding.txt";
        private const string GeneratorReportPath = "build/unity-reports/g2-rogue-encampment-concept-hub-v1.txt";
        private const string GameplayRootName = "G2 Playable Bindings - ORK and Unity Components";
        private const string GeneratedRootName = "G2 Fixed Rogue Encampment - GeNa Generated";
        private const string LegacyRootName = "G2_ROGUE_ENCAMPMENT_SYNTY";
        private const string CampfireAnchorName = "G2 Anchor - campfire - CentralFire";
        private const string GateAnchorName = "G2 Anchor - main-gate - HubEntrance";
        private const string RiftAnchorName = "G2 Anchor - rift-obelisk - RiftObelisk";

        [Serializable]
        private sealed class LayoutContract
        {
            public FixedCameraContract fixedCamera;
        }

        [Serializable]
        private sealed class FixedCameraContract
        {
            public float pitchDegrees = 45f;
            public float yawDegrees;
            public float fieldOfView = 34f;
            public float followDistanceMeters = 22f;
            public string projection = "perspective";
            public string runtimeOwner = "Cinemachine";
        }

        [MenuItem("D2droidNew/G2/Bind Generated Hub As Playable Camp")]
        public static void BindProductionCamp()
        {
            RequireSceneAsset(G2GeNaPresetImporter.ConceptHubScenePath);
            LayoutContract layout = LoadLayoutContract();
            if (layout.fixedCamera == null ||
                !string.Equals(layout.fixedCamera.runtimeOwner, "Cinemachine", StringComparison.Ordinal) ||
                !string.Equals(layout.fixedCamera.projection, "perspective", StringComparison.OrdinalIgnoreCase))
            {
                throw new BuildFailedException("The Hub Blueprint must declare a perspective Cinemachine fixed-camera contract.");
            }

            Scene generated = EditorSceneManager.OpenScene(
                G2GeNaPresetImporter.ConceptHubScenePath, OpenSceneMode.Single);
            ValidateGeneratorOwnedSource(generated);
            if (!EditorSceneManager.SaveScene(generated, G2ProjectSetup.CampScenePath, true))
            {
                throw new BuildFailedException("Could not copy the Gaia/GeNa Hub output to the production camp scene.");
            }

            Scene camp = EditorSceneManager.OpenScene(G2ProjectSetup.CampScenePath, OpenSceneMode.Single);
            if (FindTransform(camp, LegacyRootName) != null)
            {
                throw new BuildFailedException("The production camp copy still contains the prohibited legacy hand-placed root.");
            }

            Transform campfireAnchor = RequireTransform(camp, CampfireAnchorName);
            Transform gateAnchor = RequireTransform(camp, GateAnchorName);
            Transform riftAnchor = RequireTransform(camp, RiftAnchorName);
            GameObject obeliskVisual = FindGeneratedObelisk(camp, riftAnchor.position);
            obeliskVisual.name = "[INTERACT] Standard Rift Obelisk";

            G2ComponentSetup.VerifyProductionComponents();
            G2OrkProjectSetup.Result ork = G2OrkProjectSetup.Configure();

            GameObject gameplayRoot = new GameObject(GameplayRootName);
            Transform heroSpawn = new GameObject("[ANCHOR] ORK Player Spawn").transform;
            heroSpawn.SetParent(gameplayRoot.transform, false);
            heroSpawn.position = gateAnchor.position + Vector3.up * 0.2f;

            NavMeshSurface navigation = gameplayRoot.AddComponent<NavMeshSurface>();
            navigation.collectObjects = CollectObjects.Volume;
            navigation.center = gameplayRoot.transform.InverseTransformPoint(campfireAnchor.position) + Vector3.up * 3f;
            navigation.size = new Vector3(90f, 14f, 76f);
            navigation.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            G2ProjectSetup.CreateGameStarter(ork);
            G2OrkCombatBridge combat = G2ProjectSetup.CreateCombatBridge(
                gameplayRoot.transform, ork, heroSpawn);
            G2CampController controller = gameplayRoot.AddComponent<G2CampController>();

            Canvas canvas = G2ProjectSetup.CreateCanvas("Camp HUD");
            Text hint = G2ProjectSetup.CreateText(
                canvas.transform, "Camp Hint", "罗格营地", new Vector2(0f, 430f), new Vector2(920f, 80f), 28);
            Button enter = G2ProjectSetup.CreateButton(
                canvas.transform, "Enter Standard Rift", "进入标准秘境", new Vector2(0f, -430f), new Vector2(360f, 76f));

            CinemachineCamera virtualCamera = CreateFixedGameplayCamera(layout.fixedCamera, campfireAnchor.position);
            G2ProjectSetup.CreateCameraBinder(gameplayRoot.transform, virtualCamera, combat);
            G2ProjectSetup.AddPresentationComponents(obeliskVisual);

            G2ProjectSetup.SetReference(controller, "obelisk", riftAnchor);
            G2ProjectSetup.SetReference(controller, "playerAnchor", heroSpawn);
            G2ProjectSetup.SetReference(controller, "enterRiftButton", enter);
            G2ProjectSetup.SetReference(controller, "hintText", hint);
            G2ProjectSetup.SetReference(controller, "feedbackHost", obeliskVisual);
            G2ProjectSetup.SetReference(controller, "navMeshSurface", navigation);
            G2ProjectSetup.SetReference(controller, "combat", combat);

            Dictionary<string, int> strippedGeNaAuthoring = StripGeNaAuthoring(camp);
            Dictionary<string, int> strippedGaiaAuthoring = StripGaiaAuthoring(camp);
            int rendererCountBeforeBake = FindComponents<Renderer>(camp).Count;
            int colliderCountBeforeBake = FindComponents<Collider>(camp).Count;
            navigation.BuildNavMesh();
            if (navigation.navMeshData == null)
            {
                throw new BuildFailedException("Unity AI Navigation did not serialize a baked NavMesh for the fixed Hub.");
            }
            if (!NavMesh.SamplePosition(heroSpawn.position, out NavMeshHit _, 8f, NavMesh.AllAreas))
            {
                throw new BuildFailedException("The Blueprint gate/player anchor is not covered by the fixed Hub NavMesh.");
            }
            if (FindComponents<Renderer>(camp).Count != rendererCountBeforeBake ||
                FindComponents<Collider>(camp).Count != colliderCountBeforeBake)
            {
                throw new BuildFailedException("Stripping Gaia/GeNa authoring changed generated renderers or colliders.");
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(G2ProjectSetup.CampScenePath, true),
                new EditorBuildSettingsScene(G2ProjectSetup.RiftScenePath, true),
            };
            PlayerSettings.companyName = "D2droidNew";
            PlayerSettings.productName = "D2droidNew G2";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "org.d2droidnew.g2");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            EditorSceneManager.MarkSceneDirty(camp);
            if (!EditorSceneManager.SaveScene(camp, G2ProjectSetup.CampScenePath))
            {
                throw new BuildFailedException("Could not save the generator-owned playable camp scene.");
            }
            AssetDatabase.SaveAssets();

            int serializedSyntyPrefabConnections = CountSyntyInstances(camp);
            int generatorPurchasedObjects = ReadGeneratorReportInt("TotalPurchasedSyntyObjects");
            int genaSpawners = AllTransforms(camp).Count(value =>
                value.name.StartsWith("GeNa Spawner - G2 ConceptHub", StringComparison.Ordinal));
            int semanticAnchors = AllTransforms(camp).Count(value =>
                value.name.StartsWith("G2 Anchor - ", StringComparison.Ordinal));
            if (generatorPurchasedObjects < 900 || serializedSyntyPrefabConnections < 400 ||
                genaSpawners < 10 || semanticAnchors < 6)
            {
                throw new BuildFailedException(
                    $"Playable Hub lost generator provenance: GeneratedSynty={generatorPurchasedObjects}, " +
                    $"SerializedPrefabConnections={serializedSyntyPrefabConnections}, " +
                    $"GeNaSpawners={genaSpawners}, Anchors={semanticAnchors}.");
            }

            var report = new StringBuilder();
            report.AppendLine("G2 generator-owned production camp binding");
            report.AppendLine("SourceScene=" + G2GeNaPresetImporter.ConceptHubScenePath);
            report.AppendLine("ProductionScene=" + G2ProjectSetup.CampScenePath);
            report.AppendLine("EnvironmentOwner=Gaia");
            report.AppendLine("LayoutOwner=GeNa");
            report.AppendLine("GameplayOwner=ORK3+UnityOfficialPackages");
            report.AppendLine("DirectPurchasedPrefabPlacement=false");
            report.AppendLine("LegacyHandPlacedRootPresent=false");
            report.AppendLine("PlayerSpawnSource=" + GateAnchorName);
            report.AppendLine("RiftInteractionSource=" + RiftAnchorName);
            report.AppendLine("CameraTargetSource=" + CampfireAnchorName);
            report.AppendLine($"FixedCamera={layout.fixedCamera.pitchDegrees:F1}deg FOV={layout.fixedCamera.fieldOfView:F1} Distance={layout.fixedCamera.followDistanceMeters:F1} Owner={layout.fixedCamera.runtimeOwner}");
            report.AppendLine("GeneratorPurchasedSyntyObjects=" + generatorPurchasedObjects);
            report.AppendLine("SerializedSyntyPrefabConnections=" + serializedSyntyPrefabConnections);
            report.AppendLine("GeNaConceptSpawners=" + genaSpawners);
            report.AppendLine("SemanticAnchors=" + semanticAnchors);
            report.AppendLine("NavMeshOwner=Unity.AI.Navigation.NavMeshSurface");
            report.AppendLine("NavMeshLifecycle=EditorBakedFixedHub");
            report.AppendLine("RuntimeHubRegeneration=false");
            report.AppendLine("StrippedGeNaAuthoringComponents=" + strippedGeNaAuthoring.Values.Sum());
            foreach (KeyValuePair<string, int> entry in strippedGeNaAuthoring.OrderBy(entry => entry.Key))
            {
                report.AppendLine($"StrippedGeNaType[{entry.Key}]={entry.Value}");
            }
            report.AppendLine("StrippedGaiaAuthoringComponents=" + strippedGaiaAuthoring.Values.Sum());
            foreach (KeyValuePair<string, int> entry in strippedGaiaAuthoring.OrderBy(entry => entry.Key))
            {
                report.AppendLine($"StrippedGaiaType[{entry.Key}]={entry.Value}");
            }
            report.AppendLine("Result=PASS");
            WriteReport(report.ToString());
            Debug.Log("[D2DROID_G2_PRODUCTION_HUB] " + report.ToString().Replace(Environment.NewLine, " "));
        }

        private static CinemachineCamera CreateFixedGameplayCamera(FixedCameraContract contract, Vector3 center)
        {
            Vector3 target = center + Vector3.up * 1.2f;
            Quaternion yaw = Quaternion.Euler(0f, contract.yawDegrees, 0f);
            float radians = contract.pitchDegrees * Mathf.Deg2Rad;
            Vector3 offset = yaw * new Vector3(
                0f,
                Mathf.Sin(radians) * contract.followDistanceMeters,
                -Mathf.Cos(radians) * contract.followDistanceMeters);

            GameObject cameraObject = new GameObject(
                "Main Camera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetPositionAndRotation(
                target + offset, Quaternion.LookRotation(-offset, Vector3.up));
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.fieldOfView = contract.fieldOfView;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 600f;
            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = false;
            cameraData.antialiasing = AntialiasingMode.None;

            GameObject virtualObject = new GameObject("[Cinemachine] Camp Fixed 45 ARPG Camera");
            virtualObject.transform.SetPositionAndRotation(cameraObject.transform.position, cameraObject.transform.rotation);
            CinemachineCamera virtualCamera = virtualObject.AddComponent<CinemachineCamera>();
            virtualCamera.Lens.FieldOfView = contract.fieldOfView;
            CinemachinePositionComposer position = virtualObject.AddComponent<CinemachinePositionComposer>();
            position.CameraDistance = contract.followDistanceMeters;
            position.TargetOffset = new Vector3(0f, 1.2f, 0f);
            virtualObject.AddComponent<CinemachineRotationComposer>().TargetOffset = new Vector3(0f, 1.2f, 0f);
            return virtualCamera;
        }

        private static void ValidateGeneratorOwnedSource(Scene scene)
        {
            if (FindTransform(scene, GeneratedRootName) == null ||
                FindTransform(scene, "G2 Rogue Encampment Gaia Terrain") == null ||
                FindTransform(scene, CampfireAnchorName) == null ||
                FindTransform(scene, GateAnchorName) == null ||
                FindTransform(scene, RiftAnchorName) == null)
            {
                throw new BuildFailedException("The fixed Hub source is missing Gaia/GeNa output or semantic Blueprint anchors.");
            }
            if (FindTransform(scene, LegacyRootName) != null)
            {
                throw new BuildFailedException("The fixed Hub source contains the prohibited legacy direct-placement root.");
            }
        }

        private static GameObject FindGeneratedObelisk(Scene scene, Vector3 anchorPosition)
        {
            GameObject result = AllTransforms(scene)
                .Select(value => value.gameObject)
                .Where(value =>
                {
                    GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(value);
                    string path = source != null ? AssetDatabase.GetAssetPath(source) : string.Empty;
                    return path.EndsWith("/SM_Env_Obelisk_01.prefab", StringComparison.OrdinalIgnoreCase);
                })
                .OrderBy(value => Vector3.Distance(value.transform.position, anchorPosition))
                .FirstOrDefault();
            if (result == null || Vector3.Distance(result.transform.position, anchorPosition) > 12f)
            {
                throw new BuildFailedException("The GeNa RiftLandmark output did not provide an obelisk near its semantic anchor.");
            }
            return result;
        }

        private static LayoutContract LoadLayoutContract()
        {
            string absolute = Path.GetFullPath(G2GeNaPresetImporter.ConceptLayoutSpecPath);
            if (!File.Exists(absolute))
            {
                throw new BuildFailedException("The fixed Hub Blueprint is missing: " + absolute);
            }
            LayoutContract contract = JsonUtility.FromJson<LayoutContract>(File.ReadAllText(absolute));
            if (contract == null)
            {
                throw new BuildFailedException("The fixed Hub Blueprint could not be parsed.");
            }
            return contract;
        }

        private static void RequireSceneAsset(string path)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                throw new BuildFailedException("Required generated Hub scene is missing: " + path);
            }
        }

        private static Transform RequireTransform(Scene scene, string name)
        {
            Transform result = FindTransform(scene, name);
            if (result == null)
            {
                throw new BuildFailedException("Required semantic Hub anchor is missing: " + name);
            }
            return result;
        }

        private static Transform FindTransform(Scene scene, string name)
        {
            return AllTransforms(scene).FirstOrDefault(value => value.name == name);
        }

        private static List<Transform> AllTransforms(Scene scene)
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .ToList();
        }

        private static int CountSyntyInstances(Scene scene)
        {
            return AllTransforms(scene).Count(value =>
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(value.gameObject);
                string path = source != null ? AssetDatabase.GetAssetPath(source) : string.Empty;
                return path.StartsWith("Assets/Synty/", StringComparison.Ordinal);
            });
        }

        private static Dictionary<string, int> StripGeNaAuthoring(Scene scene)
        {
            var stripped = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (MonoBehaviour behaviour in FindComponents<MonoBehaviour>(scene))
            {
                if (behaviour == null || !IsGeNaAuthoringType(behaviour.GetType()))
                {
                    continue;
                }
                string name = behaviour.GetType().FullName ?? behaviour.GetType().Name;
                stripped[name] = stripped.TryGetValue(name, out int count) ? count + 1 : 1;
                MethodInfo stopEditorUpdates = behaviour.GetType().GetMethod(
                    "StopEditorUpdates", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                    null, Type.EmptyTypes, null);
                stopEditorUpdates?.Invoke(behaviour, Array.Empty<object>());
                UnityEngine.Object.DestroyImmediate(behaviour, true);
            }
            if (stripped.Count == 0)
            {
                throw new BuildFailedException("The generated Hub had no GeNa authoring components to strip.");
            }
            return stripped;
        }

        private static bool IsGeNaAuthoringType(Type type)
        {
            while (type != null && type != typeof(MonoBehaviour))
            {
                string name = type.FullName ?? string.Empty;
                if (name == "GeNa.Core.GeNaSpawner" ||
                    name == "GeNa.Core.GeNaSpline" ||
                    name == "GeNa.Core.GeNaSplineExtension" ||
                    name == "GeNa.Core.GeNaDecorator" ||
                    name == "GeNa.Core.GeNaMapBuilder")
                {
                    return true;
                }
                type = type.BaseType;
            }
            return false;
        }

        private static Dictionary<string, int> StripGaiaAuthoring(Scene scene)
        {
            var stripped = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (MonoBehaviour behaviour in FindComponents<MonoBehaviour>(scene))
            {
                if (behaviour == null || !IsGaiaAuthoringType(behaviour.GetType()))
                {
                    continue;
                }

                MethodInfo stopEditorUpdates = behaviour.GetType().GetMethod(
                    "StopEditorUpdates", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
                    null, Type.EmptyTypes, null);
                stopEditorUpdates?.Invoke(behaviour, Array.Empty<object>());

                foreach (string fieldName in new[]
                         {
                             "m_drawPreview",
                             "m_showGizmos",
                             "m_showBoundingBox",
                             "m_drawWorldDesignerSampleObjects",
                             "m_showSeaLevelPlane",
                             "m_showSeaLevelinStampPreview",
                         })
                {
                    FieldInfo field = behaviour.GetType().GetField(
                        fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (field?.FieldType == typeof(bool))
                    {
                        field.SetValue(behaviour, false);
                    }
                }

                FieldInfo previewRules = behaviour.GetType().GetField(
                    "m_previewRuleIds", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (previewRules?.GetValue(behaviour) is System.Collections.IList list)
                {
                    list.Clear();
                }

                string name = behaviour.GetType().FullName ?? behaviour.GetType().Name;
                stripped[name] = stripped.TryGetValue(name, out int count) ? count + 1 : 1;
                UnityEngine.Object.DestroyImmediate(behaviour, true);
            }
            if (stripped.Count == 0)
            {
                throw new BuildFailedException("The generated Hub had no Gaia authoring components to strip.");
            }
            return stripped;
        }

        private static bool IsGaiaAuthoringType(Type type)
        {
            while (type != null && type != typeof(MonoBehaviour))
            {
                string name = type.FullName ?? string.Empty;
                if (name == "Gaia.Spawner" ||
                    name == "Gaia.BiomeController" ||
                    name == "Gaia.Stamper" ||
                    name == "Gaia.SpawnerGroup")
                {
                    return true;
                }
                type = type.BaseType;
            }
            return false;
        }

        private static List<T> FindComponents<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .ToList();
        }

        private static int ReadGeneratorReportInt(string key)
        {
            string absolute = Path.GetFullPath(GeneratorReportPath);
            if (!File.Exists(absolute))
            {
                throw new BuildFailedException("The fixed Hub generator report is missing: " + absolute);
            }
            string prefix = key + "=";
            string line = File.ReadLines(absolute).FirstOrDefault(value =>
                value.StartsWith(prefix, StringComparison.Ordinal));
            if (line == null || !int.TryParse(line.Substring(prefix.Length), out int value))
            {
                throw new BuildFailedException("The fixed Hub generator report has no numeric " + key + " value.");
            }
            return value;
        }

        private static void WriteReport(string text)
        {
            string absolute = Path.GetFullPath(ReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute) ?? "build/unity-reports");
            File.WriteAllText(absolute, text, new UTF8Encoding(false));
        }
    }
}
