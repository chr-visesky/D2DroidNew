using System;
using System.Collections.Generic;
using System.Linq;
using D2droidNew.Editor.Build;
using D2droidNew.Rift;
using DungeonArchitect;
using DungeonArchitect.Builders.SnapGridFlow;
using DungeonArchitect.Builders.SnapGridFlow.DebugVisuals;
using NUnit.Framework;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace D2droidNew.Tests.EditMode
{
    public sealed class G2SceneContractTests
    {
        private string originalScenePath;

        [SetUp]
        public void RememberScene()
        {
            originalScenePath = SceneManager.GetActiveScene().path;
        }

        [TearDown]
        public void RestoreScene()
        {
            if (!string.IsNullOrWhiteSpace(originalScenePath))
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void ActiveUrpAssetsUseSyntyCompatibleBatching()
        {
            var assets = new HashSet<UniversalRenderPipelineAsset>();
            AddPipelineAsset(GraphicsSettings.defaultRenderPipeline, assets);
            AddPipelineAsset(GraphicsSettings.currentRenderPipeline, assets);
            for (int index = 0; index < QualitySettings.names.Length; index++)
            {
                AddPipelineAsset(QualitySettings.GetRenderPipelineAssetAt(index), assets);
            }

            Assert.That(assets, Is.Not.Empty);
            foreach (UniversalRenderPipelineAsset asset in assets)
            {
                Assert.That(asset.useSRPBatcher, Is.False,
                    AssetDatabase.GetAssetPath(asset) + " re-enabled the incompatible Synty SRP batching path.");
                Assert.That(asset.supportsDynamicBatching, Is.True,
                    AssetDatabase.GetAssetPath(asset) + " must keep the compatible low-poly batching fallback.");
            }
        }

        [Test]
        public void CampSerializesActOneFunctionalZonesAndProductionComponents()
        {
            Scene scene = EditorSceneManager.OpenScene(G2ProjectSetup.CampScenePath, OpenSceneMode.Single);

            Assert.That(FindByTypeName(scene, "GamingIsLove.ORKFramework.Components.ORKGameStarter"), Has.Count.EqualTo(1));
            List<NavMeshSurface> campNavigation = Find<NavMeshSurface>(scene);
            Assert.That(campNavigation, Has.Count.EqualTo(1));
            Assert.That(campNavigation.Single().navMeshData, Is.Not.Null,
                "The fixed Hub must ship an editor-baked Unity AI Navigation surface.");
            Assert.That(campNavigation.Single().collectObjects, Is.EqualTo(CollectObjects.Volume));
            Assert.That(Find<CinemachineCamera>(scene), Has.Count.EqualTo(1));
            Assert.That(Find<InputSystemUIInputModule>(scene), Has.Count.EqualTo(1));
            Assert.That(Find<G2CampController>(scene), Has.Count.EqualTo(1));

            GameObject heroPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/D2droidNew/G2/Prefabs/G2_Mage_Hero.prefab");
            Assert.That(heroPrefab, Is.Not.Null);
            Assert.That(heroPrefab.GetComponent<NavMeshAgent>(), Is.Not.Null);
            Assert.That(heroPrefab.GetComponent<PlayerInput>(), Is.Not.Null);
            Assert.That(heroPrefab.GetComponent(FindLoadedType(
                "GamingIsLove.ORKFramework.Components.MousePlayerController")), Is.Not.Null);

            string[] requiredNames =
            {
                "G2 Fixed Rogue Encampment - GeNa Generated",
                "G2 Rogue Encampment Gaia Terrain",
                "Generated Purchased Content",
                "Controlled Role Spawners",
                "Semantic Gameplay Anchors",
                "G2 Anchor - campfire - CentralFire",
                "G2 Anchor - main-gate - HubEntrance",
                "G2 Anchor - rift-obelisk - RiftObelisk",
                "[ANCHOR] ORK Player Spawn",
                "[INTERACT] Standard Rift Obelisk",
            };
            foreach (string requiredName in requiredNames)
            {
                Assert.That(FindTransform(scene, requiredName), Is.Not.Null, requiredName);
            }

            Assert.That(FindTransform(scene, "G2_ROGUE_ENCAMPMENT_SYNTY"), Is.Null,
                "The legacy hand-placed camp must not ship as the playable Hub.");
            Assert.That(Find<Terrain>(scene), Has.Count.EqualTo(1));

            Transform gate = FindTransform(scene, "G2 Anchor - main-gate - HubEntrance");
            Transform playerSpawn = FindTransform(scene, "[ANCHOR] ORK Player Spawn");
            Assert.That(Vector2.Distance(
                    new Vector2(gate.position.x, gate.position.z),
                    new Vector2(playerSpawn.position.x, playerSpawn.position.z)),
                Is.LessThan(0.01f));
            Assert.That(playerSpawn.position.y - gate.position.y, Is.EqualTo(0.2f).Within(0.01f));

            Transform riftAnchor = FindTransform(scene, "G2 Anchor - rift-obelisk - RiftObelisk");
            Transform obeliskTransform = FindTransform(scene, "[INTERACT] Standard Rift Obelisk");
            Assert.That(Vector3.Distance(riftAnchor.position, obeliskTransform.position), Is.LessThan(12f));

            int conceptSpawners = AllTransforms(scene).Count(transform =>
                transform.name.StartsWith("GeNa Spawner - G2 ConceptHub", StringComparison.Ordinal));
            Assert.That(conceptSpawners, Is.GreaterThanOrEqualTo(10));

            int syntyInstances = AllTransforms(scene).Count(transform =>
            {
                GameObject source = PrefabUtility.GetCorrespondingObjectFromSource(transform.gameObject);
                string path = source != null ? AssetDatabase.GetAssetPath(source) : string.Empty;
                return path.StartsWith("Assets/Synty/", StringComparison.Ordinal);
            });
            Assert.That(syntyInstances, Is.GreaterThanOrEqualTo(400));

            List<MonoBehaviour> activeGeNaAuthoring = Find<MonoBehaviour>(scene)
                .Where(behaviour => behaviour != null && IsGeNaAuthoringType(behaviour.GetType()))
                .ToList();
            Assert.That(activeGeNaAuthoring, Is.Empty,
                "The fixed production Hub must strip GeNa authoring components after generation.");

            List<MonoBehaviour> activeGaiaAuthoring = Find<MonoBehaviour>(scene)
                .Where(behaviour => behaviour != null && IsGaiaAuthoringType(behaviour.GetType()))
                .ToList();
            Assert.That(activeGaiaAuthoring, Is.Empty,
                "The fixed production Hub must strip Gaia authoring/preview components: " +
                string.Join(", ", activeGaiaAuthoring.Select(value => value.GetType().FullName + "@" + value.name)));

            GameObject obelisk = obeliskTransform.gameObject;
            AssertPresentationComponents(obelisk);
            AssertNoMissingScripts(scene);
        }

        [Test]
        public void RiftSerializesTwoDungeonArchitectFloorsAndComponentOwners()
        {
            Scene scene = EditorSceneManager.OpenScene(G2ProjectSetup.RiftScenePath, OpenSceneMode.Single);
            List<Dungeon> dungeons = Find<Dungeon>(scene);

            Assert.That(dungeons, Has.Count.EqualTo(RiftRunState.RequiredFloorCount));
            Assert.That(Find<SnapGridFlowModel>(scene), Has.Count.EqualTo(RiftRunState.RequiredFloorCount));
            Assert.That(Find<SnapGridFlowConfig>(scene), Has.Count.EqualTo(RiftRunState.RequiredFloorCount));
            Assert.That(Find<DungeonRuntimeNavigation>(scene), Has.Count.EqualTo(RiftRunState.RequiredFloorCount));
            Assert.That(Find<NavMeshSurface>(scene), Is.Empty);
            Assert.That(FindByTypeName(scene, "GamingIsLove.ORKFramework.Components.ORKGameStarter"), Has.Count.EqualTo(1));
            Assert.That(Find<CinemachineCamera>(scene), Has.Count.EqualTo(1));
            Assert.That(Find<G2OrkCombatBridge>(scene), Has.Count.EqualTo(1));
            Assert.That(Find<G2RiftController>(scene), Has.Count.EqualTo(1));
            G2OrkCombatBridge combat = Find<G2OrkCombatBridge>(scene).Single();
            var serializedCombat = new SerializedObject(combat);
            Assert.That(serializedCombat.FindProperty("waitForDungeonSpawn").boolValue, Is.True);

            for (int i = 0; i < dungeons.Count; i++)
            {
                SnapGridFlowConfig config = dungeons[i].GetComponent<SnapGridFlowConfig>();
                DungeonRuntimeNavigation navigation = dungeons[i].GetComponent<DungeonRuntimeNavigation>();
                Assert.That(config.flowGraph, Is.Not.Null);
                Assert.That(config.moduleDatabase, Is.Not.Null);
                Assert.That(dungeons[i].debugDraw, Is.False,
                    "Dungeon Architect's authoring graph overlay must not ship in the playable Rift.");
                Assert.That(AssetDatabase.GetAssetPath(config.flowGraph),
                    Is.EqualTo("Assets/D2droidNew/G2/SnapGridFlow/G2_SGF_Flow.asset"));
                Assert.That(AssetDatabase.GetAssetPath(config.moduleDatabase),
                    Is.EqualTo("Assets/D2droidNew/G2/SnapGridFlow/G2_SGF_ModuleDB.asset"));
                Assert.That(navigation.enableRuntimeNavigation, Is.True);
                var serializedNavigation = new SerializedObject(navigation);
                Assert.That(serializedNavigation.FindProperty("meshSourceType").enumValueIndex,
                    Is.EqualTo((int)DungeonNavMeshSourceType.Collision));
            }

            Assert.That(Find<SnapGridFlowDebugComponent>(scene), Is.Empty,
                "The playable Rift scene must not serialize a Dungeon Architect debug visualization.");

            GameObject reward = FindTransform(scene, "[REWARD] Rift Cache").gameObject;
            AssertPresentationComponents(reward);
            AssertNoMissingScripts(scene);
        }

        private static void AssertPresentationComponents(GameObject host)
        {
            Type feel = FindLoadedType("MoreMountains.Feedbacks.MMF_Player");
            Type dotween = FindLoadedType("DG.Tweening.DOTweenAnimation");
            Assert.That(feel, Is.Not.Null);
            Assert.That(dotween, Is.Not.Null);
            Assert.That(host.GetComponent(feel), Is.Not.Null);
            Assert.That(host.GetComponent(dotween), Is.Not.Null);
        }

        private static Type FindLoadedType(string fullName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(fullName, false))
                .FirstOrDefault(type => type != null);
        }

        private static Transform FindTransform(Scene scene, string name)
        {
            return AllTransforms(scene).FirstOrDefault(transform => transform.name == name);
        }

        private static List<Transform> AllTransforms(Scene scene)
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .ToList();
        }

        private static List<T> Find<T>(Scene scene) where T : Component
        {
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(true))
                .ToList();
        }

        private static void AddPipelineAsset(
            RenderPipelineAsset candidate,
            ISet<UniversalRenderPipelineAsset> assets)
        {
            if (candidate is UniversalRenderPipelineAsset universal)
            {
                assets.Add(universal);
            }
        }

        private static List<Component> FindByTypeName(Scene scene, string fullName)
        {
            Type type = FindLoadedType(fullName);
            Assert.That(type, Is.Not.Null, fullName);
            return scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren(type, true).Cast<Component>())
                .ToList();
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

        private static void AssertNoMissingScripts(Scene scene)
        {
            string[] missing = AllTransforms(scene)
                .Select(transform => new
                {
                    Path = HierarchyPath(transform),
                    Count = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject),
                })
                .Where(entry => entry.Count > 0)
                .Select(entry => $"{entry.Path} ({entry.Count})")
                .ToArray();

            Assert.That(missing, Is.Empty,
                $"Production scene '{scene.path}' contains missing scripts: {string.Join(", ", missing)}");
        }

        private static string HierarchyPath(Transform transform)
        {
            var parts = new Stack<string>();
            for (Transform current = transform; current != null; current = current.parent)
            {
                parts.Push(current.name);
            }
            return string.Join("/", parts);
        }
    }
}
