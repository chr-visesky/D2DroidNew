using System.IO;
using D2droidNew.Bootstrap;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace D2droidNew.Editor.Build
{
    public static class G1ProjectSetup
    {
        public const string ScenePath = "Assets/D2droidNew/Scenes/G1Bootstrap.unity";

        [MenuItem("D2droidNew/G1/Configure Project")]
        public static void Configure()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath) ?? "Assets/D2droidNew/Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.fieldOfView = 38f;
            cameraObject.transform.position = new Vector3(12f, 14f, -12f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.25f, 0f));

            GameObject lightObject = new GameObject("Sun", typeof(Light));
            Light sun = lightObject.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.35f, 0.32f, 0.30f);
            RenderSettings.ambientGroundColor = new Color(0.13f, 0.11f, 0.12f);

            GameObject artRoot = new GameObject("Synty_POLYGON_G1_Baseline");
            PlacePrefab(scene, artRoot.transform,
                "Assets/Synty/PolygonFantasyKingdom/Prefabs/Generic/SM_Generic_Ground_01.prefab",
                Vector3.zero, Quaternion.identity);
            PlacePrefab(scene, artRoot.transform,
                "Assets/Synty/PolygonFantasyHeroCharacters/Prefabs/FixedScale/ModularCharacter_01.prefab",
                new Vector3(0f, 0.15f, 0f), Quaternion.Euler(0f, 180f, 0f));
            PlacePrefab(scene, artRoot.transform,
                "Assets/Synty/PolygonFantasyKingdom/Prefabs/Generic/SM_Generic_Tree_01.prefab",
                new Vector3(-4f, 0f, 3f), Quaternion.Euler(0f, 28f, 0f));
            PlacePrefab(scene, artRoot.transform,
                "Assets/Synty/PolygonFantasyKingdom/Prefabs/Generic/SM_Generic_Tree_02.prefab",
                new Vector3(4f, 0f, 3f), Quaternion.Euler(0f, -22f, 0f));
            PlacePrefab(scene, artRoot.transform,
                "Assets/Synty/PolygonDungeonRealms/Prefabs/Buildings/SM_Bld_Ruin_Arch_01.prefab",
                new Vector3(0f, 0f, 6f), Quaternion.Euler(0f, 180f, 0f));

            GameObject bootstrapObject = new GameObject("D2droidNew_G1_Bootstrap", typeof(G1Bootstrap));
            bootstrapObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

            PlayerSettings.companyName = "D2droidNew";
            PlayerSettings.productName = "D2droidNew";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "org.d2droidnew.bootstrap");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Selection.activeGameObject = bootstrapObject;
            Debug.Log($"[D2DROID_G1] Configured scene {ScenePath}; ORK available={OrkAssemblyProbe.IsAvailable()}");
        }

        private static void PlacePrefab(
            Scene scene,
            Transform parent,
            string assetPath,
            Vector3 position,
            Quaternion rotation)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[D2DROID_G1] Missing Synty prefab: {assetPath}");
                return;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (instance == null)
            {
                Debug.LogWarning($"[D2DROID_G1] Could not instantiate Synty prefab: {assetPath}");
                return;
            }

            instance.transform.SetParent(parent, false);
            instance.transform.SetPositionAndRotation(position, rotation);
        }
    }
}
