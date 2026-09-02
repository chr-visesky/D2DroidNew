using System;
using System.IO;
using System.Linq;
using System.Text;
using DungeonArchitect;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace D2droidNew.Editor.Build
{
    public static class G2EvidenceCapture
    {
        private const int Width = 1600;
        private const int Height = 900;

        public static void Capture()
        {
            string evidenceDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "../build/evidence"));
            Directory.CreateDirectory(evidenceDirectory);
            string visualAuditReport = Path.GetFullPath(Path.Combine(
                Application.dataPath, "../build/unity-reports/g2-evidence-visual-outliers.txt"));
            if (File.Exists(visualAuditReport))
            {
                File.Delete(visualAuditReport);
            }

            Scene camp = EditorSceneManager.OpenScene(G2ProjectSetup.CampScenePath, OpenSceneMode.Single);
            string campImagePath = Path.Combine(evidenceDirectory, "g2-rogue-camp.png");
            CaptureScene(camp, campImagePath);
            int campOutliers = AuditVisualOutliers(camp, campImagePath, false);
            if (campOutliers > 0)
            {
                string noBatcherPath = Path.Combine(evidenceDirectory, "g2-rogue-camp-no-srp-batcher.png");
                bool originalBatcher = GraphicsSettings.useScriptableRenderPipelineBatching;
                try
                {
                    GraphicsSettings.useScriptableRenderPipelineBatching = false;
                    CaptureScene(camp, noBatcherPath);
                }
                finally
                {
                    GraphicsSettings.useScriptableRenderPipelineBatching = originalBatcher;
                }
            }

            Scene rift = EditorSceneManager.OpenScene(G2ProjectSetup.RiftScenePath, OpenSceneMode.Single);
            Dungeon[] floors = UnityEngine.Object.FindObjectsByType<Dungeon>(
                    FindObjectsInactive.Include, FindObjectsSortMode.None)
                .OrderBy(dungeon => dungeon.transform.position.y)
                .ToArray();
            if (floors.Length < 2)
            {
                throw new InvalidOperationException("G2 evidence capture requires two Dungeon Architect floors.");
            }
            floors[1].gameObject.SetActive(false);
            floors[0].Build();
            string riftImagePath = Path.Combine(evidenceDirectory, "g2-rift-floor-1.png");
            CaptureScene(rift, riftImagePath);
            int riftOutliers = AuditVisualOutliers(rift, riftImagePath, true);

            if (campOutliers + riftOutliers > 0)
            {
                throw new InvalidOperationException(
                    $"G2 evidence contains saturated green material/debug outliers. Camp={campOutliers} Rift={riftOutliers}. " +
                    "See build/unity-reports/g2-evidence-visual-outliers.txt.");
            }

            Debug.Log(
                $"[D2DROID_G2_EVIDENCE] PASS Camp={campImagePath} Rift={riftImagePath}");
        }

        internal static void CaptureScene(Scene scene, string outputPath)
        {
            Camera camera = UnityEngine.Object.FindObjectsByType<Camera>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(candidate => candidate.gameObject.scene == scene && candidate.CompareTag("MainCamera"));
            if (camera == null)
            {
                throw new InvalidOperationException($"Scene {scene.name} has no active MainCamera.");
            }

            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(renderer => renderer.gameObject.scene == scene && renderer.enabled)
                .Where(renderer => !(renderer is ParticleSystemRenderer))
                .ToArray();
            if (renderers.Length == 0)
            {
                throw new InvalidOperationException($"Scene {scene.name} has no active renderers.");
            }

            Renderer[] framingRenderers = renderers;
            if (scene.name == "G2Rift")
            {
                Renderer[] structure = renderers
                    .Where(renderer => HasAncestorName(renderer.transform, "SM_Env_Dwarf_"))
                    .ToArray();
                if (structure.Length > 0)
                {
                    framingRenderers = structure;
                }
            }

            Bounds bounds = framingRenderers[0].bounds;
            for (int i = 1; i < framingRenderers.Length; i++)
            {
                bounds.Encapsulate(framingRenderers[i].bounds);
            }

            bool isCamp = scene.name == "G2RogueCamp";
            float radius = Mathf.Max(12f, Mathf.Max(bounds.extents.x, bounds.extents.z));
            Vector3 target = isCamp
                ? new Vector3(0f, 1.2f, 0f)
                : new Vector3(bounds.center.x, bounds.min.y + 1.5f, bounds.center.z);
            camera.transform.position = isCamp
                ? new Vector3(0f, 29f, -31f)
                : target + new Vector3(-radius * 0.72f, radius * 0.95f, -radius * 0.72f);
            camera.transform.rotation = Quaternion.LookRotation(target - camera.transform.position, Vector3.up);
            camera.fieldOfView = isCamp ? 40f : 48f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = Mathf.Max(500f, radius * 8f);

            foreach (ParticleSystem particles in UnityEngine.Object.FindObjectsByType<ParticleSystem>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                     .Where(particles => particles.gameObject.scene == scene))
            {
                particles.Simulate(0.6f, true, true, true);
                particles.Play(true);
            }

            RenderTexture previousTarget = camera.targetTexture;
            RenderTexture previousActive = RenderTexture.active;
            var renderTexture = new RenderTexture(
                Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = renderTexture;
                RenderTexture.active = renderTexture;
                // Unity 6/D3D12 may compile or bind a different material variant on the
                // first explicit camera render.  The formal evidence frame must not be
                // that warm-up frame.
                camera.Render();
                camera.Render();
                texture.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                texture.Apply();
                File.WriteAllBytes(outputPath, texture.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }

        private static bool HasAncestorName(Transform transform, string fragment)
        {
            for (Transform current = transform; current != null; current = current.parent)
            {
                if (current.name.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static int AuditVisualOutliers(Scene scene, string imagePath, bool strictGreen)
        {
            Camera camera = UnityEngine.Object.FindObjectsByType<Camera>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .First(candidate => candidate.gameObject.scene == scene && candidate.CompareTag("MainCamera"));
            var screenshot = new Texture2D(2, 2, TextureFormat.RGB24, false, false);
            screenshot.LoadImage(File.ReadAllBytes(imagePath), false);

            var report = new StringBuilder();
            string reportPath = Path.GetFullPath(Path.Combine(
                Application.dataPath, "../build/unity-reports/g2-evidence-visual-outliers.txt"));
            if (File.Exists(reportPath))
            {
                report.Append(File.ReadAllText(reportPath));
            }
            else
            {
                report.AppendLine("D2droidNew G2 evidence visual outlier audit");
            }

            int attentionCount = 0;
            foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                     .Where(value => value.gameObject.scene == scene && value.enabled))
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
                    bounds.center + new Vector3(extent.x, extent.y, extent.z),
                };
                Vector3[] projected = corners.Select(camera.WorldToViewportPoint)
                    .Where(value => value.z > 0f)
                    .ToArray();
                if (projected.Length == 0)
                {
                    continue;
                }

                int minX = Mathf.Clamp(Mathf.FloorToInt(projected.Min(value => value.x) * screenshot.width), 0, screenshot.width - 1);
                int maxX = Mathf.Clamp(Mathf.CeilToInt(projected.Max(value => value.x) * screenshot.width), 0, screenshot.width - 1);
                int minY = Mathf.Clamp(Mathf.FloorToInt(projected.Min(value => value.y) * screenshot.height), 0, screenshot.height - 1);
                int maxY = Mathf.Clamp(Mathf.CeilToInt(projected.Max(value => value.y) * screenshot.height), 0, screenshot.height - 1);
                if (maxX <= minX || maxY <= minY)
                {
                    continue;
                }

                int stepX = Mathf.Max(1, (maxX - minX) / 24);
                int stepY = Mathf.Max(1, (maxY - minY) / 24);
                int sampled = 0;
                int outlierPixels = 0;
                for (int y = minY; y <= maxY; y += stepY)
                {
                    for (int x = minX; x <= maxX; x += stepX)
                    {
                        Color pixel = screenshot.GetPixel(x, y);
                        sampled++;
                        bool saturatedGreen = strictGreen
                            ? pixel.g > 0.60f && pixel.g - pixel.r > 0.14f && pixel.g - pixel.b > 0.08f
                            : pixel.g > 0.88f && pixel.g - pixel.r > 0.38f && pixel.g - pixel.b > 0.30f;
                        if (saturatedGreen)
                        {
                            outlierPixels++;
                        }
                    }
                }

                float ratio = sampled == 0 ? 0f : (float)outlierPixels / sampled;
                if (outlierPixels < 6 || ratio < 0.08f)
                {
                    continue;
                }

                if (!RendererHasIsolatedOutliers(
                        camera, renderer, strictGreen,
                        out int isolatedOutliers, out int isolatedVisible, out float isolatedRatio))
                {
                    continue;
                }

                attentionCount++;
                report.AppendLine(
                    $"Scene={scene.name} Renderer={HierarchyPath(renderer.transform)} Source={PurchasedSourcePath(renderer.gameObject)} " +
                    $"GreenSamples={outlierPixels}/{sampled} Ratio={ratio:F3} " +
                    $"IsolatedGreen={isolatedOutliers}/{isolatedVisible} IsolatedRatio={isolatedRatio:F3}");
                foreach (Material material in renderer.sharedMaterials.Where(value => value != null))
                {
                    report.AppendLine("  " + DescribeMaterial(material));
                }
            }

            foreach (Terrain terrain in UnityEngine.Object.FindObjectsByType<Terrain>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                     .Where(value => value.gameObject.scene == scene))
            {
                TerrainData data = terrain.terrainData;
                TreePrototype[] prototypes = data.treePrototypes;
                TreeInstance[] instances = data.treeInstances;
                report.AppendLine(
                    $"Scene={scene.name} Terrain={HierarchyPath(terrain.transform)} " +
                    $"TreePrototypes={prototypes.Length} TreeInstances={instances.Length}");
                for (int prototypeIndex = 0; prototypeIndex < prototypes.Length; prototypeIndex++)
                {
                    int instanceCount = instances.Count(value => value.prototypeIndex == prototypeIndex);
                    int saturatedTintCount = instances.Count(value =>
                        value.prototypeIndex == prototypeIndex &&
                        value.color.g > 225 && value.color.g - value.color.r > 80 && value.color.g - value.color.b > 65);
                    GameObject prefab = prototypes[prototypeIndex].prefab;
                    report.AppendLine(
                        $"  TerrainTreePrototype={prototypeIndex} Prefab={AssetDatabase.GetAssetPath(prefab)} " +
                        $"Instances={instanceCount} SaturatedTintInstances={saturatedTintCount}");
                    foreach (Material material in (prefab == null
                                 ? Enumerable.Empty<Material>()
                                 : prefab.GetComponentsInChildren<Renderer>(true)
                                     .SelectMany(value => value.sharedMaterials)
                                     .Where(value => value != null)
                                     .Distinct()))
                    {
                        report.AppendLine("    " + DescribeMaterial(material));
                    }
                }
            }
            foreach (Light light in UnityEngine.Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                     .Where(value => value.gameObject.scene == scene && value.enabled))
            {
                Vector3 viewport = camera.WorldToViewportPoint(light.transform.position);
                report.AppendLine(
                    $"Scene={scene.name} Light={HierarchyPath(light.transform)} Type={light.type} " +
                    $"Color={light.color} Intensity={light.intensity:F3} Range={light.range:F2} " +
                    $"Viewport=({viewport.x:F4},{viewport.y:F4},{viewport.z:F2}) Source={PurchasedSourcePath(light.gameObject)}");
            }
            if (scene.name == "G2RogueCamp")
            {
                AppendVegetationRendererState(scene, report);
            }
            attentionCount += AppendSaturatedClusterOwners(scene, camera, screenshot, report, strictGreen);

            report.AppendLine($"Scene={scene.name} AttentionCount={attentionCount}");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath) ?? throw new InvalidOperationException("Missing report directory."));
            File.WriteAllText(reportPath, report.ToString());
            UnityEngine.Object.DestroyImmediate(screenshot);
            return attentionCount;
        }

        private static void AppendVegetationRendererState(Scene scene, StringBuilder report)
        {
            int baseColorId = Shader.PropertyToID("_BaseColor");
            int colorId = Shader.PropertyToID("_Color");
            int emissionId = Shader.PropertyToID("_EmissionColor");
            var block = new MaterialPropertyBlock();
            foreach (Renderer renderer in UnityEngine.Object.FindObjectsByType<Renderer>(
                         FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                     .Where(value => value.gameObject.scene == scene && value.enabled))
            {
                string source = PurchasedSourcePath(renderer.gameObject);
                if (source.IndexOf("Tree", StringComparison.OrdinalIgnoreCase) < 0 &&
                    source.IndexOf("Bush", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                renderer.GetPropertyBlock(block);
                LODGroup lod = renderer.GetComponentInParent<LODGroup>();
                report.AppendLine(
                    $"Scene={scene.name} VegetationRenderer={HierarchyPath(renderer.transform)} Source={source} " +
                    $"Type={renderer.GetType().Name} StaticBatch={renderer.isPartOfStaticBatch} Lightmap={renderer.lightmapIndex} " +
                    $"HasPropertyBlock={renderer.HasPropertyBlock()} BlockBase={block.GetColor(baseColorId)} " +
                    $"BlockColor={block.GetColor(colorId)} BlockEmission={block.GetColor(emissionId)} " +
                    $"LODGroup={(lod == null ? "<none>" : HierarchyPath(lod.transform))}");
                foreach (Material material in renderer.sharedMaterials.Where(value => value != null))
                {
                    report.AppendLine("  " + DescribeMaterial(material));
                }
                block.Clear();
            }
        }

        private static int AppendSaturatedClusterOwners(
            Scene scene,
            Camera camera,
            Texture2D screenshot,
            StringBuilder report,
            bool strictGreen)
        {
            const int step = 8;
            int columns = Mathf.CeilToInt((float)screenshot.width / step);
            int rows = Mathf.CeilToInt((float)screenshot.height / step);
            var mask = new bool[columns * rows];
            for (int row = 0; row < rows; row++)
            {
                for (int column = 0; column < columns; column++)
                {
                    bool found = false;
                    for (int y = row * step; y < Mathf.Min((row + 1) * step, screenshot.height) && !found; y += 2)
                    {
                        for (int x = column * step; x < Mathf.Min((column + 1) * step, screenshot.width); x += 2)
                        {
                            Color pixel = screenshot.GetPixel(x, y);
                            found = strictGreen
                                ? pixel.g > 0.60f && pixel.g - pixel.r > 0.14f && pixel.g - pixel.b > 0.08f
                                : pixel.g > 0.88f && pixel.g - pixel.r > 0.38f && pixel.g - pixel.b > 0.30f;
                            if (found)
                            {
                                break;
                            }
                        }
                    }
                    mask[row * columns + column] = found;
                }
            }

            var visited = new bool[mask.Length];
            var renderers = UnityEngine.Object.FindObjectsByType<Renderer>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(value => value.gameObject.scene == scene && value.enabled)
                .ToArray();
            int clusterIndex = 0;
            for (int index = 0; index < mask.Length; index++)
            {
                if (!mask[index] || visited[index])
                {
                    continue;
                }

                var queue = new System.Collections.Generic.Queue<int>();
                queue.Enqueue(index);
                visited[index] = true;
                int count = 0;
                float columnSum = 0f;
                float rowSum = 0f;
                while (queue.Count > 0)
                {
                    int current = queue.Dequeue();
                    int row = current / columns;
                    int column = current % columns;
                    count++;
                    columnSum += column;
                    rowSum += row;
                    int[] neighbours = { current - 1, current + 1, current - columns, current + columns };
                    foreach (int neighbour in neighbours)
                    {
                        if (neighbour < 0 || neighbour >= mask.Length || visited[neighbour] || !mask[neighbour])
                        {
                            continue;
                        }
                        int neighbourRow = neighbour / columns;
                        int neighbourColumn = neighbour % columns;
                        if (Mathf.Abs(neighbourRow - row) + Mathf.Abs(neighbourColumn - column) != 1)
                        {
                            continue;
                        }
                        visited[neighbour] = true;
                        queue.Enqueue(neighbour);
                    }
                }

                if (count < 3)
                {
                    continue;
                }

                clusterIndex++;
                Vector2 viewport = new Vector2(
                    ((columnSum / count) + 0.5f) * step / screenshot.width,
                    ((rowSum / count) + 0.5f) * step / screenshot.height);
                report.AppendLine(
                    $"Scene={scene.name} SaturatedCluster={clusterIndex} Cells={count} Viewport=({viewport.x:F4},{viewport.y:F4})");

                var owners = renderers.Select(renderer => new
                    {
                        Renderer = renderer,
                        Projection = ProjectBounds(camera, renderer.bounds),
                    })
                    .Where(value => value.Projection.Valid && value.Projection.Contains(viewport))
                    .OrderBy(value => value.Projection.Depth)
                    .Take(8)
                    .ToArray();
                foreach (var owner in owners)
                {
                    report.AppendLine(
                        $"  Candidate={owner.Renderer.GetType().Name}:{HierarchyPath(owner.Renderer.transform)} " +
                        $"Source={PurchasedSourcePath(owner.Renderer.gameObject)} Depth={owner.Projection.Depth:F2}");
                }

                Ray ray = camera.ViewportPointToRay(new Vector3(viewport.x, viewport.y, 0f));
                foreach (RaycastHit hit in Physics.RaycastAll(ray, camera.farClipPlane)
                             .OrderBy(value => value.distance)
                             .Take(8))
                {
                    report.AppendLine(
                        $"  Raycast={HierarchyPath(hit.collider.transform)} " +
                        $"Source={PurchasedSourcePath(hit.collider.gameObject)} Distance={hit.distance:F2}");
                }
            }
            return clusterIndex;
        }

        private static ProjectedBounds ProjectBounds(Camera camera, Bounds bounds)
        {
            Vector3 extent = bounds.extents;
            Vector3[] projected =
            {
                camera.WorldToViewportPoint(bounds.center + new Vector3(-extent.x, -extent.y, -extent.z)),
                camera.WorldToViewportPoint(bounds.center + new Vector3(-extent.x, -extent.y, extent.z)),
                camera.WorldToViewportPoint(bounds.center + new Vector3(-extent.x, extent.y, -extent.z)),
                camera.WorldToViewportPoint(bounds.center + new Vector3(-extent.x, extent.y, extent.z)),
                camera.WorldToViewportPoint(bounds.center + new Vector3(extent.x, -extent.y, -extent.z)),
                camera.WorldToViewportPoint(bounds.center + new Vector3(extent.x, -extent.y, extent.z)),
                camera.WorldToViewportPoint(bounds.center + new Vector3(extent.x, extent.y, -extent.z)),
                camera.WorldToViewportPoint(bounds.center + new Vector3(extent.x, extent.y, extent.z)),
            };
            Vector3[] inFront = projected.Where(value => value.z > 0f).ToArray();
            if (inFront.Length == 0)
            {
                return default;
            }
            return new ProjectedBounds(
                inFront.Min(value => value.x), inFront.Max(value => value.x),
                inFront.Min(value => value.y), inFront.Max(value => value.y),
                inFront.Min(value => value.z));
        }

        private readonly struct ProjectedBounds
        {
            private readonly float minX;
            private readonly float maxX;
            private readonly float minY;
            private readonly float maxY;
            public readonly float Depth;
            public readonly bool Valid;

            public ProjectedBounds(float minX, float maxX, float minY, float maxY, float depth)
            {
                this.minX = minX;
                this.maxX = maxX;
                this.minY = minY;
                this.maxY = maxY;
                Depth = depth;
                Valid = true;
            }

            public bool Contains(Vector2 value)
            {
                return value.x >= minX && value.x <= maxX && value.y >= minY && value.y <= maxY;
            }
        }

        private static bool RendererHasIsolatedOutliers(
            Camera camera,
            Renderer renderer,
            bool strictGreen,
            out int outlierPixels,
            out int visiblePixels,
            out float ratio)
        {
            int auditWidth = strictGreen ? 320 : Width;
            int auditHeight = strictGreen ? 180 : Height;
            int originalMask = camera.cullingMask;
            CameraClearFlags originalClearFlags = camera.clearFlags;
            Color originalBackground = camera.backgroundColor;
            RenderTexture originalTarget = camera.targetTexture;
            RenderTexture originalActive = RenderTexture.active;
            Renderer[] sceneRenderers = UnityEngine.Object.FindObjectsByType<Renderer>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(value => value.gameObject.scene == renderer.gameObject.scene)
                .ToArray();
            bool[] originalForceRenderingOff = sceneRenderers.Select(value => value.forceRenderingOff).ToArray();
            Terrain[] sceneTerrains = UnityEngine.Object.FindObjectsByType<Terrain>(
                    FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(value => value.gameObject.scene == renderer.gameObject.scene)
                .ToArray();
            bool[] originalDrawHeightmap = sceneTerrains.Select(value => value.drawHeightmap).ToArray();
            var target = new RenderTexture(
                auditWidth, auditHeight, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var texture = new Texture2D(auditWidth, auditHeight, TextureFormat.RGB24, false, false);

            outlierPixels = 0;
            visiblePixels = 0;
            ratio = 0f;
            try
            {
                for (int index = 0; index < sceneRenderers.Length; index++)
                {
                    sceneRenderers[index].forceRenderingOff = sceneRenderers[index] != renderer;
                }
                for (int index = 0; index < sceneTerrains.Length; index++)
                {
                    sceneTerrains[index].drawHeightmap = false;
                }
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.black;
                camera.targetTexture = target;
                RenderTexture.active = target;
                camera.Render();
                texture.ReadPixels(new Rect(0, 0, auditWidth, auditHeight), 0, 0);
                texture.Apply();

                Color[] pixels = texture.GetPixels();
                foreach (Color pixel in pixels)
                {
                    if (pixel.maxColorComponent <= 0.025f)
                    {
                        continue;
                    }
                    visiblePixels++;
                    bool saturatedGreen = strictGreen
                        ? pixel.g > 0.60f && pixel.g - pixel.r > 0.14f && pixel.g - pixel.b > 0.08f
                        : pixel.g > 0.88f && pixel.g - pixel.r > 0.38f && pixel.g - pixel.b > 0.30f;
                    if (saturatedGreen)
                    {
                        outlierPixels++;
                    }
                }
                ratio = visiblePixels == 0 ? 0f : (float)outlierPixels / visiblePixels;
                return outlierPixels >= 3 && ratio >= 0.02f;
            }
            finally
            {
                for (int index = 0; index < sceneRenderers.Length; index++)
                {
                    sceneRenderers[index].forceRenderingOff = originalForceRenderingOff[index];
                }
                for (int index = 0; index < sceneTerrains.Length; index++)
                {
                    sceneTerrains[index].drawHeightmap = originalDrawHeightmap[index];
                }
                camera.cullingMask = originalMask;
                camera.clearFlags = originalClearFlags;
                camera.backgroundColor = originalBackground;
                camera.targetTexture = originalTarget;
                RenderTexture.active = originalActive;
                UnityEngine.Object.DestroyImmediate(texture);
                UnityEngine.Object.DestroyImmediate(target);
            }
        }

        private static string PurchasedSourcePath(GameObject gameObject)
        {
            for (Transform current = gameObject.transform; current != null; current = current.parent)
            {
                UnityEngine.Object source = PrefabUtility.GetCorrespondingObjectFromSource(current.gameObject);
                string path = source == null ? string.Empty : AssetDatabase.GetAssetPath(source);
                if (!string.IsNullOrEmpty(path))
                {
                    return path;
                }
            }
            return "<scene-object>";
        }

        private static string DescribeMaterial(Material material)
        {
            string shader = material.shader == null ? "<missing>" : material.shader.name;
            Color baseColor = material.HasProperty("_BaseColor") ? material.GetColor("_BaseColor")
                : material.HasProperty("_Color") ? material.GetColor("_Color") : Color.white;
            return $"Material={AssetDatabase.GetAssetPath(material)} Shader={shader} Supported={material.shader != null && material.shader.isSupported} " +
                   $"Queue={material.renderQueue} BaseColor={baseColor}";
        }

        private static string HierarchyPath(Transform transform)
        {
            var parts = new System.Collections.Generic.Stack<string>();
            for (Transform current = transform; current != null; current = current.parent)
            {
                parts.Push(current.name);
            }
            return string.Join("/", parts);
        }
    }
}
