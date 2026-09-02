using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Editor-only asset preparation and admission gate. Source packages remain immutable.
    /// Any required render-pipeline migration is written as a project-local Material and
    /// Prefab variant, then audited before a generator may consume it.
    /// </summary>
    public static class G2AssetAdmissionPipeline
    {
        internal const string MigratedAdventureTreeRoot = "Assets/D2droidNew/AssetAdmission/Migrated/AdventureTrees";
        internal const string MigratedAdventurePrefabRoot = "Assets/D2droidNew/AssetAdmission/Migrated/AdventurePrefabs";
        internal const string MigratedFantasyKingdomFxRoot = "Assets/D2droidNew/AssetAdmission/Migrated/FantasyKingdomFx";
        private const string MigratedMaterialPath = "Assets/D2droidNew/AssetAdmission/Migrated/Materials/G2_Adventure_URP.mat";
        private const string MigratedParticleMaterialRoot = "Assets/D2droidNew/AssetAdmission/Migrated/Materials/Particles";
        private const string AdventureMaterialPath = "Assets/PolygonAdventure/Materials/PolyAdventureMaterial_01.mat";
        private const string SyntyUrpReferenceMaterialPath = "Assets/Synty/PolygonFantasyKingdom/Materials/Alts/PolygonFantasyKingdom_Mat_01_A.mat";
        private const string FantasyKingdomFireFxPath = "Assets/Synty/PolygonFantasyKingdom/Prefabs/FX/FX_Fire_01.prefab";
        private const string MigratedFantasyKingdomFireFxPath = MigratedFantasyKingdomFxRoot + "/G2_URP_FX_Fire_01.prefab";
        internal const string EpicToonCentralFirePath = "Assets/Epic Toon FX/Prefabs/Environment/Fire/Cartoon/Radial/ToonRadialFireRed.prefab";
        private const string EpicToonUrpUpgradePath = "Assets/Epic Toon FX/Upgrade/ETFX URP Upgrade (2020.3.45f1).unitypackage";
        private const string EpicToonUrpUpgradeSha256 = "C82A0C5830EB682657D7AA3AC352FB709445AB66F8658CB403705EB935DE7C9D";

        // Exact, visually reviewed Hub environment palette. This list is intentionally not derived
        // from filenames or folders: Gaia receives only these admitted assets.
        private static readonly string[] AdmittedHubEnvironmentPaths =
        {
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_Tree_03.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_Tree_04.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_Tree_05.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_Tree_06.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_Tree_09.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_Tree_012.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_Tree_014.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_Tree_016.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_TreePine_01.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_TreePine_02.prefab",
            MigratedAdventureTreeRoot + "/G2_URP_SM_Env_TreePine_03.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Tree_Big_01.prefab",
            "Assets/Synty/PolygonDungeonRealms/Prefabs/Environments/SM_Env_Tree_Big_02.prefab",
            "Assets/Synty/PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Bush_Cluster_01.prefab",
            "Assets/Synty/PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Bush_Cluster_04.prefab",
            "Assets/Synty/PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Rock_01.prefab",
            "Assets/Synty/PolygonFantasyKingdom/Prefabs/Environments/SM_Env_Rock_03.prefab"
        };

        internal static IReadOnlyList<string> GetAdmittedHubEnvironmentPaths()
        {
            foreach (string path in AdmittedHubEnvironmentPaths)
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    throw new BuildFailedException("Visually admitted Hub asset is missing: " + path +
                                                   ". Run PrepareAssetAdmission before generating the Hub.");
                }
            }
            RequireTechnicalAdmission(AdmittedHubEnvironmentPaths, "visually admitted Hub environment palette");
            return AdmittedHubEnvironmentPaths;
        }

        internal static bool IsAdmittedHubEnvironmentPath(string path)
        {
            return AdmittedHubEnvironmentPaths.Contains(path, StringComparer.Ordinal);
        }

        internal static bool IsPurchasedDerivedPrefabPath(string path)
        {
            string normalized = (path ?? string.Empty).Replace('\\', '/');
            return normalized.StartsWith(MigratedAdventureTreeRoot + "/", StringComparison.Ordinal) ||
                   normalized.StartsWith(MigratedAdventurePrefabRoot + "/", StringComparison.Ordinal) ||
                   normalized.StartsWith(MigratedFantasyKingdomFxRoot + "/", StringComparison.Ordinal);
        }

        public static void PrepareActiveAssets()
        {
            PrepareAdventureTreeVariants();
            PrepareAdventurePrefabVariants();
            PrepareFantasyKingdomFireFxVariant();
            G2AssetMaterialAudit.AuditAll();
            Debug.Log("[D2DROID_ASSET_ADMISSION] PREPARED project-local URP variants and refreshed evidence. Visual admission is still required before production use.");
        }

        public static void ImportEpicToonFxUrpUpgrade()
        {
            string packagePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                EpicToonUrpUpgradePath.Replace('/', Path.DirectorySeparatorChar)));
            if (!File.Exists(packagePath))
            {
                throw new BuildFailedException("Pinned Epic Toon FX URP vendor upgrade is missing: " + packagePath);
            }
            using (SHA256 sha256 = SHA256.Create())
            using (FileStream stream = File.OpenRead(packagePath))
            {
                string actual = BitConverter.ToString(sha256.ComputeHash(stream)).Replace("-", string.Empty);
                if (!string.Equals(actual, EpicToonUrpUpgradeSha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new BuildFailedException("Epic Toon FX URP vendor upgrade hash mismatch: expected " +
                                                   EpicToonUrpUpgradeSha256 + ", got " + actual);
                }
            }

            AssetDatabase.ImportPackage(packagePath, false);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            RequireTechnicalAdmission(new[] { EpicToonCentralFirePath }, "Epic Toon FX URP central fire candidate");
            Debug.Log("[D2DROID_ETFX_URP_UPGRADE] PASS package=" + EpicToonUrpUpgradePath +
                      " sha256=" + EpicToonUrpUpgradeSha256 + " candidate=" + EpicToonCentralFirePath);
        }

        internal static void RequireTechnicalAdmission(IEnumerable<string> prefabPaths, string consumer)
        {
            var failures = new List<string>();
            foreach (string prefabPath in prefabPaths.Distinct(StringComparer.Ordinal))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    failures.Add(prefabPath + " [missing prefab]");
                    continue;
                }

                Renderer[] renderers = prefab.GetComponentsInChildren<Renderer>(true);
                Material[] materials = renderers.SelectMany(renderer => renderer.sharedMaterials)
                    .Where(material => material != null)
                    .Distinct()
                    .ToArray();
                if (renderers.Length == 0 || materials.Length == 0)
                {
                    failures.Add(prefabPath + " [no Renderer/Material]");
                    continue;
                }

                foreach (Material material in materials)
                {
                    string shaderName = material.shader == null ? "<missing>" : material.shader.name;
                    bool builtInShader = shaderName == "Standard" || shaderName.StartsWith("Legacy Shaders/", StringComparison.Ordinal);
                    if (material.shader == null || !material.shader.isSupported ||
                        (GraphicsSettings.currentRenderPipeline != null && builtInShader))
                    {
                        failures.Add(prefabPath + " -> " + AssetDatabase.GetAssetPath(material) + " -> " + shaderName);
                    }
                }
            }

            if (failures.Count > 0)
            {
                throw new BuildFailedException("Asset admission blocked " + consumer + ":\n" + string.Join("\n", failures));
            }
        }

        internal static IReadOnlyList<string> ResolveAdmittedPrefabVariants(IEnumerable<string> prefabPaths)
        {
            const string adventurePrefabRoot = "Assets/PolygonAdventure/Prefabs/";
            var resolved = new List<string>();
            foreach (string prefabPath in prefabPaths.Distinct(StringComparer.Ordinal))
            {
                if (string.Equals(prefabPath, FantasyKingdomFireFxPath, StringComparison.Ordinal))
                {
                    if (AssetDatabase.LoadAssetAtPath<GameObject>(MigratedFantasyKingdomFireFxPath) == null)
                    {
                        throw new BuildFailedException("Fantasy Kingdom fire FX has no project-local URP variant. " +
                                                       "Run PrepareAssetAdmission before building GeNa presets.");
                    }
                    resolved.Add(MigratedFantasyKingdomFireFxPath);
                    continue;
                }

                if (!prefabPath.StartsWith(adventurePrefabRoot, StringComparison.Ordinal))
                {
                    resolved.Add(prefabPath);
                    continue;
                }

                string relative = prefabPath.Substring(adventurePrefabRoot.Length);
                string migratedPath = MigratedAdventurePrefabRoot + "/" + relative;
                if (AssetDatabase.LoadAssetAtPath<GameObject>(migratedPath) == null)
                {
                    throw new BuildFailedException("Adventure asset has no project-local URP variant: " + prefabPath +
                                                   ". Run PrepareAssetAdmission before building GeNa presets.");
                }
                resolved.Add(migratedPath);
            }
            return resolved;
        }

        private static void PrepareAdventureTreeVariants()
        {
            EnsureAssetFolder(MigratedAdventureTreeRoot);
            EnsureAssetFolder(Path.GetDirectoryName(MigratedMaterialPath)?.Replace('\\', '/')
                              ?? throw new InvalidOperationException("Missing migrated material folder."));

            Material sourceMaterial = AssetDatabase.LoadAssetAtPath<Material>(AdventureMaterialPath);
            Material referenceMaterial = AssetDatabase.LoadAssetAtPath<Material>(SyntyUrpReferenceMaterialPath);
            if (sourceMaterial == null || referenceMaterial == null || referenceMaterial.shader == null)
            {
                throw new BuildFailedException("Adventure source material or Synty URP reference material is missing.");
            }

            Texture albedo = sourceMaterial.GetTexture("_MainTex");
            if (albedo == null)
            {
                throw new BuildFailedException("Adventure source material has no _MainTex atlas.");
            }

            Material migrated = AssetDatabase.LoadAssetAtPath<Material>(MigratedMaterialPath);
            if (migrated == null)
            {
                migrated = new Material(referenceMaterial.shader) { name = "G2_Adventure_URP" };
                AssetDatabase.CreateAsset(migrated, MigratedMaterialPath);
            }
            migrated.shader = referenceMaterial.shader;
            SetTextureIfPresent(migrated, "_Albedo_Map", albedo);
            SetTextureIfPresent(migrated, "_BaseMap", albedo);
            SetTextureIfPresent(migrated, "_MainTex", albedo);
            SetColorIfPresent(migrated, "_BaseColor", Color.white);
            SetColorIfPresent(migrated, "_Color", Color.white);
            SetFloatIfPresent(migrated, "_Surface", 0f);
            SetFloatIfPresent(migrated, "_BUILTIN_Surface", 0f);
            SetFloatIfPresent(migrated, "_AlphaClip", 0f);
            SetFloatIfPresent(migrated, "_BUILTIN_AlphaClip", 0f);
            migrated.DisableKeyword("_ALPHATEST_ON");
            migrated.DisableKeyword("_BUILTIN_ALPHATEST_ON");
            migrated.renderQueue = -1;
            EditorUtility.SetDirty(migrated);

            string sourceRoot = "Assets/PolygonAdventure/Prefabs/Environments";
            List<string> treePaths = AssetDatabase.FindAssets("t:Prefab", new[] { sourceRoot })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileNameWithoutExtension(path).IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0)
                .Where(path => path.IndexOf("Snow", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("Burnt", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("Dead", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("Stump", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("Log", StringComparison.OrdinalIgnoreCase) < 0)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
            if (treePaths.Count == 0)
            {
                throw new BuildFailedException("No Adventure tree prefabs were found for project-local URP migration.");
            }

            foreach (string sourcePath in treePaths)
            {
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
                if (instance == null)
                {
                    throw new BuildFailedException("Could not instantiate Adventure tree for migration: " + sourcePath);
                }
                try
                {
                    instance.name = "G2_URP_" + source.name;
                    foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] replacements = renderer.sharedMaterials
                            .Select(material => material == null || AssetDatabase.GetAssetPath(material) == AdventureMaterialPath ? migrated : material)
                            .ToArray();
                        renderer.sharedMaterials = replacements;
                    }

                    string outputPath = MigratedAdventureTreeRoot + "/" + instance.name + ".prefab";
                    PrefabUtility.SaveAsPrefabAsset(instance, outputPath, out bool success);
                    if (!success)
                    {
                        throw new BuildFailedException("Could not save migrated Adventure tree variant: " + outputPath);
                    }
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            RequireTechnicalAdmission(AssetDatabase.FindAssets("t:Prefab", new[] { MigratedAdventureTreeRoot })
                .Select(AssetDatabase.GUIDToAssetPath), "migrated Adventure tree preview palette");
        }

        private static void PrepareAdventurePrefabVariants()
        {
            EnsureAssetFolder(MigratedAdventurePrefabRoot);
            Material migrated = AssetDatabase.LoadAssetAtPath<Material>(MigratedMaterialPath);
            if (migrated == null || migrated.shader == null || !migrated.shader.isSupported)
            {
                throw new BuildFailedException("The admitted Adventure URP material must be prepared before Prefab variants.");
            }

            const string sourceRoot = "Assets/PolygonAdventure/Prefabs/";
            string[] sourceFolders =
            {
                "Assets/PolygonAdventure/Prefabs/Buildings",
                "Assets/PolygonAdventure/Prefabs/Props"
            };
            List<string> sourcePaths = AssetDatabase.FindAssets("t:Prefab", sourceFolders)
                .Select(AssetDatabase.GUIDToAssetPath)
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToList();
            if (sourcePaths.Count == 0)
            {
                throw new BuildFailedException("No Adventure building/prop Prefabs were found for project-local URP migration.");
            }

            var migratedPaths = new List<string>();
            foreach (string sourcePath in sourcePaths)
            {
                GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(sourcePath);
                GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
                if (instance == null)
                {
                    throw new BuildFailedException("Could not instantiate Adventure Prefab for migration: " + sourcePath);
                }
                try
                {
                    foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.sharedMaterials = renderer.sharedMaterials
                            .Select(material => material == null || AssetDatabase.GetAssetPath(material) == AdventureMaterialPath ? migrated : material)
                            .ToArray();
                    }

                    string relative = sourcePath.Substring(sourceRoot.Length);
                    string outputPath = MigratedAdventurePrefabRoot + "/" + relative;
                    EnsureAssetFolder(Path.GetDirectoryName(outputPath)?.Replace('\\', '/')
                                      ?? throw new InvalidOperationException("Missing Adventure variant folder."));
                    PrefabUtility.SaveAsPrefabAsset(instance, outputPath, out bool success);
                    if (!success)
                    {
                        throw new BuildFailedException("Could not save migrated Adventure Prefab variant: " + outputPath);
                    }
                    migratedPaths.Add(outputPath);
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            RequireTechnicalAdmission(migratedPaths, "migrated Adventure building/prop palette");
        }

        private static void PrepareFantasyKingdomFireFxVariant()
        {
            EnsureAssetFolder(MigratedFantasyKingdomFxRoot);
            EnsureAssetFolder(MigratedParticleMaterialRoot);

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(FantasyKingdomFireFxPath);
            if (particleShader == null || !particleShader.isSupported || source == null)
            {
                throw new BuildFailedException("Fantasy Kingdom fire source or the URP Particles/Unlit Shader is missing.");
            }

            var replacements = new Dictionary<Material, Material>();
            foreach (Material sourceMaterial in source.GetComponentsInChildren<Renderer>(true)
                         .SelectMany(renderer => renderer.sharedMaterials)
                         .Where(material => material != null)
                         .Distinct())
            {
                string shaderName = sourceMaterial.shader == null ? string.Empty : sourceMaterial.shader.name;
                bool legacy = sourceMaterial.shader == null || shaderName == "Standard" ||
                              shaderName.StartsWith("Legacy Shaders/", StringComparison.Ordinal);
                if (!legacy)
                {
                    replacements[sourceMaterial] = sourceMaterial;
                    continue;
                }

                string materialPath = MigratedParticleMaterialRoot + "/G2_URP_" +
                                      Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(sourceMaterial)) + ".mat";
                Material migrated = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (migrated == null)
                {
                    migrated = new Material(particleShader)
                    {
                        name = Path.GetFileNameWithoutExtension(materialPath)
                    };
                    AssetDatabase.CreateAsset(migrated, materialPath);
                }

                Texture mainTexture = sourceMaterial.HasProperty("_MainTex")
                    ? sourceMaterial.GetTexture("_MainTex")
                    : null;
                Vector2 textureScale = sourceMaterial.HasProperty("_MainTex")
                    ? sourceMaterial.GetTextureScale("_MainTex")
                    : Vector2.one;
                Vector2 textureOffset = sourceMaterial.HasProperty("_MainTex")
                    ? sourceMaterial.GetTextureOffset("_MainTex")
                    : Vector2.zero;
                Color tint = sourceMaterial.HasProperty("_TintColor")
                    ? sourceMaterial.GetColor("_TintColor")
                    : sourceMaterial.HasProperty("_Color") ? sourceMaterial.GetColor("_Color") : Color.white;
                bool additive = shaderName.IndexOf("Additive", StringComparison.OrdinalIgnoreCase) >= 0;

                migrated.shader = particleShader;
                migrated.shaderKeywords = null;
                SetTextureIfPresent(migrated, "_BaseMap", mainTexture);
                SetTextureIfPresent(migrated, "_MainTex", mainTexture);
                if (migrated.HasProperty("_BaseMap"))
                {
                    migrated.SetTextureScale("_BaseMap", textureScale);
                    migrated.SetTextureOffset("_BaseMap", textureOffset);
                }
                SetColorIfPresent(migrated, "_BaseColor", tint);
                SetColorIfPresent(migrated, "_Color", tint);
                SetFloatIfPresent(migrated, "_Surface", 1f);
                SetFloatIfPresent(migrated, "_Blend", additive ? 2f : 0f);
                SetFloatIfPresent(migrated, "_Mode", additive ? 4f : 2f);
                SetFloatIfPresent(migrated, "_AlphaClip", 0f);
                SetFloatIfPresent(migrated, "_ZWrite", 0f);
                SetFloatIfPresent(migrated, "_Cull", (float)CullMode.Off);
                BaseShaderGUI.SetupMaterialBlendMode(migrated);
                EditorUtility.SetDirty(migrated);
                replacements[sourceMaterial] = migrated;
            }

            GameObject instance = PrefabUtility.InstantiatePrefab(source) as GameObject;
            if (instance == null)
            {
                throw new BuildFailedException("Could not instantiate Fantasy Kingdom fire FX for URP migration.");
            }
            try
            {
                instance.name = "G2_URP_FX_Fire_01";
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    renderer.sharedMaterials = renderer.sharedMaterials
                        .Select(material => material != null && replacements.TryGetValue(material, out Material replacement)
                            ? replacement
                            : material)
                        .ToArray();
                }
                PrefabUtility.SaveAsPrefabAsset(instance, MigratedFantasyKingdomFireFxPath, out bool success);
                if (!success)
                {
                    throw new BuildFailedException("Could not save migrated Fantasy Kingdom fire FX variant: " +
                                                   MigratedFantasyKingdomFireFxPath);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            RequireTechnicalAdmission(new[] { MigratedFantasyKingdomFireFxPath },
                "migrated Fantasy Kingdom central fire FX");
        }

        private static void SetTextureIfPresent(Material material, string property, Texture value)
        {
            if (material.HasProperty(property)) material.SetTexture(property, value);
        }

        private static void SetColorIfPresent(Material material, string property, Color value)
        {
            if (material.HasProperty(property)) material.SetColor(property, value);
        }

        private static void SetFloatIfPresent(Material material, string property, float value)
        {
            if (material.HasProperty(property)) material.SetFloat(property, value);
        }

        private static void EnsureAssetFolder(string path)
        {
            string normalized = path.Replace('\\', '/').TrimEnd('/');
            string current = "Assets";
            foreach (string segment in normalized.Split('/').Skip(1))
            {
                string next = current + "/" + segment;
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, segment);
                current = next;
            }
        }
    }
}
