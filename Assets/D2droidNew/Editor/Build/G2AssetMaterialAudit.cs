using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Editor-only admission audit for Synty assets before they are allowed into Gaia/GeNa
    /// production palettes. It creates isolated prefab previews and records the actual
    /// Renderer -> Material -> Shader state. It never adds a runtime system or production
    /// placement rule.
    /// </summary>
    public static class G2AssetMaterialAudit
    {
        private const string PreviewRoot = "build/evidence/g2-asset-palette/tree-previews";
        private const string CsvPath = "build/unity-reports/g2-tree-material-audit.csv";
        private const string SummaryPath = "build/unity-reports/g2-tree-material-audit.txt";
        private const string ConceptRoleRoot = "Assets/D2droidNew/SceneGeneration/GeNaPresets/v1/ConceptHubRoles";
        private const string ConceptPreviewRoot = "build/evidence/g2-asset-palette/concept-previews";
        private const string ConceptCsvPath = "build/unity-reports/g2-concept-material-audit.csv";
        private const string ConceptSummaryPath = "build/unity-reports/g2-concept-material-audit.txt";

        public static void AuditAll()
        {
            AuditTrees();
            AuditConceptPalette();
        }

        public static void AuditTrees()
        {
            List<string> candidates = FindTreeCandidates();
            if (candidates.Count == 0)
            {
                throw new InvalidOperationException("No Synty tree candidates were found for the Hub palette audit.");
            }

            string previewDirectory = ProjectAbsolutePath(PreviewRoot);
            Directory.CreateDirectory(previewDirectory);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = CreateAuditCamera();
            CreateAuditLights();
            ApplyNeutralAuditEnvironment();

            var csv = new StringBuilder();
            csv.AppendLine("schema_version,source,current_gaia_candidate,prefab,renderer_count,material_count,shader_supported,transparent,alpha_clip,technical_result,preview,material_chain");
            var summary = new StringBuilder();
            summary.AppendLine("D2droidNew G2 Synty tree Asset/Material Audit");
            summary.AppendLine("Unity=" + Application.unityVersion);
            summary.AppendLine("Pipeline=" + (GraphicsSettings.currentRenderPipeline == null ? "BuiltIn" : GraphicsSettings.currentRenderPipeline.GetType().FullName));
            summary.AppendLine("CandidateCount=" + candidates.Count);

            int technicalPassCount = 0;
            int currentGaiaCount = 0;
            foreach (string prefabPath in candidates)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    continue;
                }

                string source = SourceOf(prefabPath);
                bool currentGaiaCandidate = IsCurrentGaiaCandidate(prefabPath);
                if (currentGaiaCandidate)
                {
                    currentGaiaCount++;
                }

                GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (instance == null)
                {
                    throw new InvalidOperationException("Could not instantiate audit preview for " + prefabPath);
                }

                try
                {
                    SetLayerRecursively(instance, 31);
                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                    List<Material> materials = renderers.SelectMany(value => value.sharedMaterials)
                        .Where(value => value != null)
                        .Distinct()
                        .ToList();
                    bool shaderSupported = materials.Count > 0 && materials.All(value => value.shader != null && value.shader.isSupported);
                    bool transparent = materials.Any(IsTransparent);
                    bool alphaClip = materials.Any(IsAlphaClipped);
                    bool builtInShader = materials.Any(value => value.shader != null &&
                                                                  (value.shader.name == "Standard" || value.shader.name.StartsWith("Legacy Shaders/", StringComparison.Ordinal)));
                    string result = !shaderSupported ? "FAIL_SHADER"
                        : builtInShader && GraphicsSettings.currentRenderPipeline != null ? "FAIL_BUILTIN_SHADER_IN_URP"
                        : transparent ? "REVIEW_TRANSPARENT"
                        : "TECH_PASS_VISUAL_REVIEW_REQUIRED";
                    if (result == "TECH_PASS_VISUAL_REVIEW_REQUIRED" || (result == "REVIEW_TRANSPARENT" && alphaClip))
                    {
                        technicalPassCount++;
                    }

                    string previewRelative = PreviewRoot + "/" + source + "_" + Path.GetFileNameWithoutExtension(prefabPath) + ".png";
                    CapturePrefab(camera, instance, ProjectAbsolutePath(previewRelative));

                    string materialChain = string.Join(" | ", materials.Select(MaterialDescription));
                    csv.Append("1,").Append(Csv(source)).Append(',').Append(currentGaiaCandidate ? "1" : "0").Append(',')
                        .Append(Csv(prefabPath)).Append(',').Append(renderers.Length).Append(',').Append(materials.Count).Append(',')
                        .Append(shaderSupported ? "1" : "0").Append(',').Append(transparent ? "1" : "0").Append(',')
                        .Append(alphaClip ? "1" : "0").Append(',').Append(Csv(result)).Append(',')
                        .Append(Csv(previewRelative)).Append(',').Append(Csv(materialChain)).AppendLine();
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            summary.AppendLine("CurrentGaiaCandidateCount=" + currentGaiaCount);
            summary.AppendLine("TechnicalPassOrAlphaClipReviewCount=" + technicalPassCount);
            summary.AppendLine("VisualAdmission=REQUIRED_PER_PREVIEW");
            summary.AppendLine("CurrentPaletteStatus=ADMITTED_EXACT_WHITE_LIST");
            summary.AppendLine("AdmissionManifest=Assets/D2droidNew/AssetAdmission/g2-hub-environment-admission-v1.csv");
            summary.AppendLine("PreviewRoot=" + PreviewRoot);
            summary.AppendLine("Csv=" + CsvPath);
            summary.AppendLine("Result=PASS_AUDIT_GENERATED");
            WriteProjectText(CsvPath, csv.ToString());
            WriteProjectText(SummaryPath, summary.ToString());
            Debug.Log(summary.ToString());
        }

        private static void AuditConceptPalette()
        {
            var rolePaths = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            foreach (string presetPath in AssetDatabase.FindAssets("t:Prefab", new[] { ConceptRoleRoot })
                         .Select(AssetDatabase.GUIDToAssetPath)
                         .Where(path => path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                         .OrderBy(path => path, StringComparer.Ordinal))
            {
                GameObject preset = AssetDatabase.LoadAssetAtPath<GameObject>(presetPath);
                Component spawner = preset == null
                    ? null
                    : preset.GetComponents<Component>().FirstOrDefault(value => value != null &&
                        value.GetType().GetProperty("PrototypeRootPrefabs") != null &&
                        value.GetType().GetMethod("Load", Type.EmptyTypes) != null);
                if (spawner == null)
                {
                    throw new InvalidOperationException("Controlled GeNa role preset has no GeNa Spawner component: " + presetPath);
                }
                spawner.GetType().GetMethod("Load", Type.EmptyTypes)?.Invoke(spawner, Array.Empty<object>());
                IList roots = spawner?.GetType().GetProperty("PrototypeRootPrefabs")?.GetValue(spawner) as IList;
                if (roots == null)
                {
                    throw new InvalidOperationException("Controlled GeNa role preset exposes no prototype roots: " + presetPath);
                }

                string role = Path.GetFileNameWithoutExtension(presetPath).Replace("G2_GeNa_ConceptHub_", string.Empty);
                foreach (GameObject root in roots.Cast<object>().OfType<GameObject>())
                {
                    string path = AssetDatabase.GetAssetPath(root);
                    if (string.IsNullOrWhiteSpace(path))
                    {
                        UnityEngine.Object source = PrefabUtility.GetCorrespondingObjectFromSource(root);
                        path = source == null ? string.Empty : AssetDatabase.GetAssetPath(source);
                    }
                    if (string.IsNullOrWhiteSpace(path))
                    {
                        throw new InvalidOperationException("GeNa role " + role + " contains a prototype without an asset path.");
                    }
                    if (!rolePaths.TryGetValue(path, out HashSet<string> roles))
                    {
                        roles = new HashSet<string>(StringComparer.Ordinal);
                        rolePaths.Add(path, roles);
                    }
                    roles.Add(role);
                }
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Camera camera = CreateAuditCamera();
            CreateAuditLights();
            ApplyNeutralAuditEnvironment();

            var csv = new StringBuilder();
            csv.AppendLine("schema_version,source,roles,prefab,renderer_count,material_count,shader_supported,transparent,alpha_clip,technical_result,preview,material_chain");
            var summary = new StringBuilder();
            summary.AppendLine("D2droidNew G2 controlled GeNa Concept Palette Asset/Material Audit");
            summary.AppendLine("Unity=" + Application.unityVersion);
            summary.AppendLine("UniquePrototypeCount=" + rolePaths.Count);
            summary.AppendLine("RolePresetCount=" + AssetDatabase.FindAssets("t:Prefab", new[] { ConceptRoleRoot }).Length);

            int passCount = 0;
            int failureCount = 0;
            foreach (KeyValuePair<string, HashSet<string>> entry in rolePaths.OrderBy(value => value.Key, StringComparer.Ordinal))
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(entry.Key);
                if (prefab == null)
                {
                    continue;
                }
                GameObject instance = PrefabUtility.InstantiatePrefab(prefab) as GameObject;
                if (instance == null)
                {
                    throw new InvalidOperationException("Could not instantiate concept audit preview for " + entry.Key);
                }

                try
                {
                    SetLayerRecursively(instance, 31);
                    Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
                    List<Material> materials = renderers.SelectMany(value => value.sharedMaterials)
                        .Where(value => value != null)
                        .Distinct()
                        .ToList();
                    bool shaderSupported = materials.Count > 0 && materials.All(value => value.shader != null && value.shader.isSupported);
                    bool transparent = materials.Any(IsTransparent);
                    bool alphaClip = materials.Any(IsAlphaClipped);
                    bool builtInShader = materials.Any(value => value.shader != null &&
                                                                  (value.shader.name == "Standard" || value.shader.name.StartsWith("Legacy Shaders/", StringComparison.Ordinal)));
                    string result = renderers.Length == 0 || materials.Count == 0 ? "FAIL_NO_RENDER_MATERIAL"
                        : !shaderSupported ? "FAIL_SHADER"
                        : builtInShader && GraphicsSettings.currentRenderPipeline != null ? "FAIL_BUILTIN_SHADER_IN_URP"
                        : transparent && !alphaClip ? "REVIEW_TRANSPARENT"
                        : "TECH_PASS_VISUAL_REVIEW_REQUIRED";
                    if (result.StartsWith("FAIL_", StringComparison.Ordinal))
                    {
                        failureCount++;
                    }
                    else
                    {
                        passCount++;
                    }

                    string source = SourceOf(entry.Key);
                    if (source == "Unknown" && entry.Key.StartsWith("Assets/Synty/PolygonDungeonRealms/", StringComparison.Ordinal))
                    {
                        source = "DungeonRealms";
                    }
                    string previewRelative = ConceptPreviewRoot + "/" + source + "_" + Path.GetFileNameWithoutExtension(entry.Key) + ".png";
                    if (renderers.Length > 0)
                    {
                        CapturePrefab(camera, instance, ProjectAbsolutePath(previewRelative));
                    }
                    string materialChain = string.Join(" | ", materials.Select(MaterialDescription));
                    csv.Append("1,").Append(Csv(source)).Append(',').Append(Csv(string.Join(";", entry.Value.OrderBy(value => value, StringComparer.Ordinal)))).Append(',')
                        .Append(Csv(entry.Key)).Append(',').Append(renderers.Length).Append(',').Append(materials.Count).Append(',')
                        .Append(shaderSupported ? "1" : "0").Append(',').Append(transparent ? "1" : "0").Append(',')
                        .Append(alphaClip ? "1" : "0").Append(',').Append(Csv(result)).Append(',')
                        .Append(Csv(previewRelative)).Append(',').Append(Csv(materialChain)).AppendLine();
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(instance);
                }
            }

            summary.AppendLine("TechnicalPassOrReviewCount=" + passCount);
            summary.AppendLine("TechnicalFailureCount=" + failureCount);
            summary.AppendLine("VisualAdmission=REQUIRED_PER_PREVIEW");
            summary.AppendLine("PreviewRoot=" + ConceptPreviewRoot);
            summary.AppendLine("Csv=" + ConceptCsvPath);
            summary.AppendLine("Result=PASS_AUDIT_GENERATED");
            WriteProjectText(ConceptCsvPath, csv.ToString());
            WriteProjectText(ConceptSummaryPath, summary.ToString());
            Debug.Log(summary.ToString());
        }

        private static List<string> FindTreeCandidates()
        {
            var roots = new[]
            {
                "Assets/Synty",
                "Assets/PolygonAdventure/Prefabs/Environments",
                G2AssetAdmissionPipeline.MigratedAdventureTreeRoot
            };
            return AssetDatabase.FindAssets("t:Prefab", roots)
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => Path.GetFileNameWithoutExtension(path).IndexOf("Tree", StringComparison.OrdinalIgnoreCase) >= 0)
                .Where(path => path.IndexOf("Snow", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("Burnt", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("Dead", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("Stump", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("Log", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("/Characters/", StringComparison.OrdinalIgnoreCase) < 0)
                .Where(path => path.IndexOf("/Weapons/", StringComparison.OrdinalIgnoreCase) < 0)
                .OrderBy(SourceOf, StringComparer.Ordinal)
                .ThenBy(path => path, StringComparer.Ordinal)
                .ToList();
        }

        private static string SourceOf(string path)
        {
            return path.StartsWith("Assets/Synty/PolygonFantasyKingdom/", StringComparison.Ordinal) ? "FantasyKingdom"
                : path.StartsWith("Assets/PolygonAdventure/", StringComparison.Ordinal) ? "Adventure"
                : path.StartsWith(G2AssetAdmissionPipeline.MigratedAdventureTreeRoot + "/", StringComparison.Ordinal) ? "AdventureURPVariant"
                : path.StartsWith("Assets/Synty/PolygonDungeonRealms/", StringComparison.Ordinal) ? "DungeonRealms"
                : path.StartsWith("Assets/Synty/PolygonGeneric/", StringComparison.Ordinal) ? "PolygonGeneric"
                : path.StartsWith("Assets/Synty/PolygonNatureBiomes/", StringComparison.Ordinal) ? "NatureBiomes"
                : path.StartsWith("Assets/Synty/PolygonFantasyRivals/", StringComparison.Ordinal) ? "FantasyRivals"
                : path.StartsWith("Assets/Synty/", StringComparison.Ordinal) ? "OtherSynty"
                : "Unknown";
        }

        private static bool IsCurrentGaiaCandidate(string path)
        {
            return G2AssetAdmissionPipeline.IsAdmittedHubEnvironmentPath(path);
        }

        private static Camera CreateAuditCamera()
        {
            GameObject cameraObject = new GameObject("G2 Asset Audit Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.72f, 0.78f, 0.82f, 1f);
            camera.fieldOfView = 32f;
            camera.cullingMask = 1 << 31;
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 500f;
            return camera;
        }

        private static void CreateAuditLights()
        {
            GameObject keyObject = new GameObject("G2 Asset Audit Key Light");
            Light key = keyObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.98f, 0.93f, 1f);
            key.intensity = 1.15f;
            key.shadows = LightShadows.Soft;
            key.cullingMask = 1 << 31;
            keyObject.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            GameObject fillObject = new GameObject("G2 Asset Audit Fill Light");
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.82f, 0.90f, 1f, 1f);
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fill.cullingMask = 1 << 31;
            fillObject.transform.rotation = Quaternion.Euler(28f, 145f, 0f);
        }

        private static void ApplyNeutralAuditEnvironment()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.70f, 0.73f, 0.72f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.54f, 0.50f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.30f, 0.29f, 0.25f, 1f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
        }

        private static void CapturePrefab(Camera camera, GameObject instance, string absolutePath)
        {
            Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                throw new InvalidOperationException("Prefab has no Renderer for visual audit: " + instance.name);
            }
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }
            instance.transform.position += new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);

            renderers = instance.GetComponentsInChildren<Renderer>(true);
            bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }
            float radius = Mathf.Max(0.5f, Mathf.Max(bounds.extents.x, Mathf.Max(bounds.extents.y, bounds.extents.z)));
            Vector3 target = bounds.center + Vector3.up * (bounds.extents.y * 0.05f);
            camera.transform.position = target + new Vector3(radius * 1.45f, radius * 0.78f, -radius * 3.1f);
            camera.transform.LookAt(target);

            const int size = 512;
            var targetTexture = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = new Texture2D(size, size, TextureFormat.RGB24, false, false);
            RenderTexture previous = RenderTexture.active;
            try
            {
                camera.targetTexture = targetTexture;
                camera.Render();
                RenderTexture.active = targetTexture;
                texture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
                texture.Apply();
                Directory.CreateDirectory(Path.GetDirectoryName(absolutePath) ?? throw new InvalidOperationException("Missing preview output folder."));
                File.WriteAllBytes(absolutePath, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(targetTexture);
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static bool IsTransparent(Material material)
        {
            return material.renderQueue >= (int)RenderQueue.Transparent ||
                   (material.HasProperty("_Surface") && material.GetFloat("_Surface") > 0.5f);
        }

        private static bool IsAlphaClipped(Material material)
        {
            return (material.HasProperty("_AlphaClip") && material.GetFloat("_AlphaClip") > 0.5f) ||
                   (material.HasProperty("_BUILTIN_AlphaClip") && material.GetFloat("_BUILTIN_AlphaClip") > 0.5f) ||
                   material.IsKeywordEnabled("_ALPHATEST_ON");
        }

        private static string MaterialDescription(Material material)
        {
            string path = AssetDatabase.GetAssetPath(material);
            string shader = material.shader == null ? "<missing>" : material.shader.name;
            return path + ">" + shader + ">queue=" + material.renderQueue.ToString(CultureInfo.InvariantCulture) +
                   ">supported=" + (material.shader != null && material.shader.isSupported ? "1" : "0") +
                   ">surface=" + (material.HasProperty("_Surface") ? material.GetFloat("_Surface").ToString("0", CultureInfo.InvariantCulture) : "n/a") +
                   ">alphaClip=" + (IsAlphaClipped(material) ? "1" : "0");
        }

        private static void SetLayerRecursively(GameObject gameObject, int layer)
        {
            gameObject.layer = layer;
            foreach (Transform child in gameObject.transform)
            {
                SetLayerRecursively(child.gameObject, layer);
            }
        }

        private static string Csv(string value)
        {
            return "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
        }

        private static void WriteProjectText(string relativePath, string content)
        {
            string absolutePath = ProjectAbsolutePath(relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath) ?? throw new InvalidOperationException("Missing report output folder."));
            File.WriteAllText(absolutePath, content, new UTF8Encoding(false));
        }

        private static string ProjectAbsolutePath(string relativePath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relativePath.Replace('/', Path.DirectorySeparatorChar)));
        }
    }
}
