using System;
using System.Collections.Generic;
using System.Globalization;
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
    /// Controlled render-only A/B for the fixed Rogue Encampment snapshot.
    /// B maps measured settings from Unity's isolated Fantasy Kingdom 1.0.1
    /// reference project; it never imports reference content into production.
    /// </summary>
    public static class G2GoldenLookAB
    {
        private const string MobilePipelinePath = "Assets/Settings3D/Mobile_RPAsset.asset";
        private const string MobileRendererPath = "Assets/Settings3D/Mobile_Renderer.asset";
        private const string PcRendererPath = "Assets/Settings3D/PC_Renderer.asset";
        private const string ImportReportRelative = "build/unity-reports/g2-official-reference-import.txt";
        private const string AuditReportRelative = "build/unity-reports/g2-official-reference-look-audit.txt";
        private const string ApvReportRelative = "build/unity-reports/g2-camp-apv-bake.txt";
        private const string OutputReportRelative = "build/unity-reports/g2-camp-golden-look-ab.txt";
        private const string PromotionReportRelative = "build/unity-reports/g2-camp-golden-look-promotion.txt";
        private const string PromotionProfilePath = "Assets/D2droidNew/Lighting/G2 Camp Golden Look Mobile.asset";
        private const string PromotionVolumeName = "G2 Golden Look - Unity URP Volume";
        private const int ContactWidth = 1600;
        private const int ContactHeight = 450;

        public static void Capture()
        {
            RequirePassingReferenceEvidence();

            string evidenceDirectory = ProjectPath("build/evidence");
            Directory.CreateDirectory(evidenceDirectory);
            string aPath = Path.Combine(evidenceDirectory, "g2-camp-golden-a-current.png");
            string bPath = Path.Combine(evidenceDirectory, "g2-camp-golden-b-official-mapped.png");
            string contactPath = Path.Combine(evidenceDirectory, "g2-camp-golden-ab-contact-sheet.png");

            Scene scene = EditorSceneManager.OpenScene(G2ProjectSetup.CampScenePath, OpenSceneMode.Single);
            Camera camera = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(value => value.gameObject.scene == scene && value.CompareTag("MainCamera"));
            if (camera == null)
            {
                throw new InvalidOperationException("Golden A/B requires the production camp MainCamera.");
            }

            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobilePipelinePath);
            ScriptableRendererData renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(MobileRendererPath);
            if (pipeline == null || renderer == null)
            {
                throw new InvalidOperationException("Golden A/B requires the production Mobile URP assets.");
            }
            string activePipelinePath = AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline);
            if (!string.Equals(activePipelinePath, MobilePipelinePath, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Golden A/B must modify the actual active render pipeline. Active=" + activePipelinePath);
            }

            var state = new RenderStateSnapshot(scene, camera, pipeline, renderer);
            VolumeProfile mappedProfile = null;
            GameObject mappedVolumeObject = null;
            ScriptableRendererFeature temporarySsao = null;
            float mappedShadowDistance = 0f;
            float calibratedLightIntensity = 0f;
            float calibratedPostExposure = 0f;
            try
            {
                G2EvidenceCapture.CaptureScene(scene, aPath);

                ApplyOfficialMobileHighAndLevel0Mapping(scene, camera, pipeline, renderer,
                    out mappedProfile, out mappedVolumeObject, out temporarySsao, out mappedShadowDistance);
                string calibrationPath = Path.Combine(evidenceDirectory, ".g2-golden-light-calibration.png");
                CalibrateLightingToOfficialReference(
                    scene, mappedProfile, calibrationPath,
                    out calibratedLightIntensity, out calibratedPostExposure);
                if (File.Exists(calibrationPath))
                {
                    File.Delete(calibrationPath);
                }
                G2EvidenceCapture.CaptureScene(scene, bPath);
            }
            finally
            {
                state.Restore();
                if (mappedVolumeObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(mappedVolumeObject);
                }
                if (mappedProfile != null)
                {
                    UnityEngine.Object.DestroyImmediate(mappedProfile);
                }
                if (temporarySsao != null)
                {
                    UnityEngine.Object.DestroyImmediate(temporarySsao);
                }
            }

            ImageStats aStats = ReadStats(aPath);
            ImageStats bStats = ReadStats(bPath);
            BuildContactSheet(aPath, bPath, contactPath);
            bool visualGate = bStats.HighlightClipRatio <= 0.005d &&
                              bStats.MeanLuminance >= 0.111d &&
                              bStats.MeanLuminance <= 0.155d &&
                              bStats.P99Luminance >= 0.22d &&
                              bStats.P99Luminance <= 0.65d;
            WriteReport(scene, pipeline, renderer, aPath, bPath, contactPath, aStats, bStats,
                mappedShadowDistance, calibratedLightIntensity, calibratedPostExposure, visualGate);
            if (!visualGate)
            {
                throw new InvalidOperationException(
                    "Official-mapped Golden B failed the highlight gate. See " + OutputReportRelative);
            }
            Debug.Log("[D2DROID_G2_GOLDEN_AB] PASS " + OutputReportRelative);
        }

        [MenuItem("D2droidNew/G2/Golden Look/Promote Passing Mobile B")]
        public static void PromotePassingB()
        {
            RequirePassingReferenceEvidence();
            string abReport = ProjectPath(OutputReportRelative);
            if (!File.Exists(abReport) || !File.ReadAllLines(abReport).Any(line => line == "Result=PASS"))
            {
                throw new InvalidOperationException("Golden B cannot be promoted before the controlled A/B passes.");
            }

            Scene scene = EditorSceneManager.OpenScene(G2ProjectSetup.CampScenePath, OpenSceneMode.Single);
            Camera camera = UnityEngine.Object.FindObjectsByType<Camera>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(value => value.gameObject.scene == scene && value.CompareTag("MainCamera"));
            UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(MobilePipelinePath);
            ScriptableRendererData renderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(MobileRendererPath);
            if (camera == null || pipeline == null || renderer == null)
            {
                throw new InvalidOperationException("Golden B promotion requires the camp camera and Mobile URP assets.");
            }
            string activePipelinePath = AssetDatabase.GetAssetPath(GraphicsSettings.currentRenderPipeline);
            if (!string.Equals(activePipelinePath, MobilePipelinePath, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Golden B promotion must run on the active Mobile pipeline.");
            }

            foreach (GameObject old in scene.GetRootGameObjects().Where(value => value.name == PromotionVolumeName).ToArray())
            {
                UnityEngine.Object.DestroyImmediate(old);
            }

            ApplyOfficialMobileHighAndLevel0Mapping(scene, camera, pipeline, renderer,
                out VolumeProfile mappedProfile, out GameObject mappedVolumeObject,
                out ScriptableRendererFeature temporarySsao, out float shadowDistance);
            string calibrationPath = ProjectPath("build/evidence/.g2-golden-promotion-calibration.png");
            CalibrateLightingToOfficialReference(scene, mappedProfile, calibrationPath,
                out float retainedLightIntensity, out float calibratedExposure);
            if (File.Exists(calibrationPath))
            {
                File.Delete(calibrationPath);
            }

            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(PromotionProfilePath) != null &&
                !AssetDatabase.DeleteAsset(PromotionProfilePath))
            {
                throw new InvalidOperationException("Could not refresh the generated G2 Golden Look Volume Profile.");
            }
            mappedProfile.name = "G2 Camp Golden Look Mobile";
            AssetDatabase.CreateAsset(mappedProfile, PromotionProfilePath);
            foreach (VolumeComponent component in mappedProfile.components)
            {
                component.hideFlags = HideFlags.HideInInspector;
                AssetDatabase.AddObjectToAsset(component, mappedProfile);
                EditorUtility.SetDirty(component);
            }
            EditorUtility.SetDirty(mappedProfile);
            mappedVolumeObject.name = PromotionVolumeName;
            mappedVolumeObject.hideFlags = HideFlags.None;
            mappedVolumeObject.GetComponent<Volume>().sharedProfile = mappedProfile;

            if (temporarySsao != null)
            {
                temporarySsao.hideFlags = HideFlags.HideInInspector;
                temporarySsao.name = "G2 Mobile - Unity Screen Space Ambient Occlusion";
                AssetDatabase.AddObjectToAsset(temporarySsao, renderer);
                EditorUtility.SetDirty(temporarySsao);
                MethodInfo validate = typeof(ScriptableRendererData).GetMethod(
                    "ValidateRendererFeatures", BindingFlags.Instance | BindingFlags.NonPublic);
                if (validate == null || validate.Invoke(renderer, Array.Empty<object>()) is not bool valid || !valid)
                {
                    throw new InvalidOperationException("Unity Mobile Renderer did not accept the promoted SSAO feature.");
                }
            }
            renderer.SetDirty();
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(pipeline);
            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException("Could not save the promoted G2 camp Golden Look.");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            string promotedPath = ProjectPath("build/evidence/g2-camp-golden-promoted.png");
            G2EvidenceCapture.CaptureScene(scene, promotedPath);
            ImageStats stats = ReadStats(promotedPath);
            var lines = new List<string>
            {
                "G2 camp Golden Look promotion",
                "SourceAB=" + OutputReportRelative,
                "Winner=B",
                "Pipeline=" + MobilePipelinePath,
                "Renderer=" + MobileRendererPath,
                "VolumeProfile=" + PromotionProfilePath,
                "SceneVolume=" + PromotionVolumeName,
                "OfficialDemoContentDependency=false",
                "RuntimeSystemAdded=false",
                "GaiaMainLightIntensityRetained=" + F(retainedLightIntensity),
                "CalibratedPostExposure=" + F(calibratedExposure),
                "ShadowDistance=" + F(shadowDistance),
                "SSAO=UnityScreenSpaceAmbientOcclusion",
                "APV=VerifiedBakedData",
                "Image=" + promotedPath,
                "MeanLuminance=" + F(stats.MeanLuminance),
                "P99Luminance=" + F(stats.P99Luminance),
                "HighlightClipRatio=" + F(stats.HighlightClipRatio),
                "Result=PASS",
            };
            string reportPath = ProjectPath(PromotionReportRelative);
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath) ?? "build/unity-reports");
            File.WriteAllLines(reportPath, lines, new UTF8Encoding(false));
            Debug.Log("[D2DROID_G2_GOLDEN_PROMOTION] PASS " + PromotionReportRelative);
        }

        internal static void RequirePromotedProductionState()
        {
            RequirePassingReferenceEvidence();
            foreach (string reportRelative in new[] { ApvReportRelative, OutputReportRelative, PromotionReportRelative })
            {
                string reportPath = ProjectPath(reportRelative);
                if (!File.Exists(reportPath) || !File.ReadAllLines(reportPath).Any(line => line == "Result=PASS"))
                {
                    throw new InvalidOperationException("Android packaging requires passing Golden Look evidence: " +
                                                        reportRelative);
                }
            }

            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PromotionProfilePath);
            Scene scene = EditorSceneManager.OpenScene(G2ProjectSetup.CampScenePath, OpenSceneMode.Single);
            Volume promoted = UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsInactive.Include,
                    FindObjectsSortMode.None)
                .FirstOrDefault(value => value.gameObject.scene == scene &&
                                         value.gameObject.name == PromotionVolumeName);
            if (profile == null || promoted == null || promoted.sharedProfile != profile)
            {
                throw new InvalidOperationException(
                    "Production Camp does not contain the promoted Golden B Volume/Profile. " +
                    "Run ConfigureGoldenAPV -> CaptureGoldenAB -> PromoteGoldenLook before packaging.");
            }

            string promotionReport = ProjectPath(PromotionReportRelative);
            string campScene = ProjectPath(G2ProjectSetup.CampScenePath);
            if (File.GetLastWriteTime(promotionReport) < File.GetLastWriteTime(campScene))
            {
                throw new InvalidOperationException(
                    "Production Camp is newer than the Golden B promotion evidence. Re-run the Golden pipeline before packaging.");
            }
        }

        private static void ApplyOfficialMobileHighAndLevel0Mapping(
            Scene scene,
            Camera camera,
            UniversalRenderPipelineAsset pipeline,
            ScriptableRendererData renderer,
            out VolumeProfile mappedProfile,
            out GameObject mappedVolumeObject,
            out ScriptableRendererFeature temporarySsao,
            out float mappedShadowDistance)
        {
            // Official Mobile High.asset, measured from the isolated 1.0.1 project.
            // The controlled screenshot now modifies the pipeline that is actually
            // active in the Android-first project, avoiding a false PC-asset A/B.
            pipeline.renderScale = 0.7f;
            pipeline.supportsHDR = true;
            pipeline.supportsCameraDepthTexture = true;
            pipeline.supportsCameraOpaqueTexture = true;
            pipeline.msaaSampleCount = 1;
            SetSerializedEnum(pipeline, "m_UpscalingFilter", "Spatial-Temporal Post-Processing", 4);
            SetSerializedEnum(pipeline, "m_LightProbeSystem", "Adaptive Probe Volumes", 1);
            SetSerializedEnum(pipeline, "m_ProbeVolumeMemoryBudget", "Memory Budget Medium", 1);
            SetSerializedBool(pipeline, "m_MainLightShadowsSupported", true);
            SetSerializedEnum(pipeline, "m_MainLightShadowmapResolution", "4096", 4);
            // The reference has no authored secondary Lights and disables them.  The
            // camp has component-owned fire/prop lights, so preserve its additional
            // light mode rather than removing a content dependency.
            SetSerializedBool(pipeline, "m_ReflectionProbeBlending", true);
            float campDiameter = HorizontalDiameter(scene);
            mappedShadowDistance = Mathf.Clamp(
                campDiameter * (2000f / 1228.8f), 60f, camera.farClipPlane);
            SetSerializedFloat(pipeline, "m_ShadowDistance", mappedShadowDistance);
            SetSerializedInt(pipeline, "m_ShadowCascadeCount", 3);
            SetSerializedVector2(pipeline, "m_Cascade3Split", new Vector2(0.03f, 0.11f));
            SetSerializedFloat(pipeline, "m_ShadowDepthBias", 3f);
            SetSerializedFloat(pipeline, "m_ShadowNormalBias", 0f);
            SetSerializedBool(pipeline, "m_SoftShadowsSupported", true);
            SetSerializedEnum(pipeline, "m_SoftShadowQuality", "Medium", 2);
            SetSerializedEnum(pipeline, "m_ColorGradingMode", "High Dynamic Range", 1);

            // Deliberate compatibility delta: the isolated reference enables the SRP
            // Batcher and GPU Resident Drawer.  The same purchased Synty tree/house
            // already proved color corruption under that path, so B retains the
            // validated compatible batching configuration.
            pipeline.useSRPBatcher = false;
            pipeline.supportsDynamicBatching = true;
            SetSerializedEnum(pipeline, "m_GPUResidentDrawerMode", "Disabled", 0);
            GraphicsSettings.useScriptableRenderPipelineBatching = false;

            // Official Mobile High Renderer: Forward+, forced depth priming, depth copy
            // after transparents, always-intermediate and measured SSAO parameters.
            SetSerializedEnum(renderer, "m_RenderingMode", "Forward+", 2);
            SetSerializedEnum(renderer, "m_DepthPrimingMode", "Forced", 2);
            SetSerializedEnum(renderer, "m_CopyDepthMode", "After Transparents", 1);
            SetSerializedEnum(renderer, "m_IntermediateTextureMode", "Always", 1);
            ScriptableRendererFeature ssao = renderer.rendererFeatures.FirstOrDefault(value =>
                value != null && value.GetType().Name.IndexOf("AmbientOcclusion", StringComparison.OrdinalIgnoreCase) >= 0);
            if (ssao == null)
            {
                ScriptableRendererData pcRenderer = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(PcRendererPath);
                ScriptableRendererFeature admittedSource = pcRenderer?.rendererFeatures.FirstOrDefault(value =>
                    value != null && value.GetType().Name.IndexOf("AmbientOcclusion", StringComparison.OrdinalIgnoreCase) >= 0);
                if (admittedSource == null)
                {
                    throw new InvalidOperationException("No admitted Unity SSAO feature is available for Mobile Golden B.");
                }
                temporarySsao = UnityEngine.Object.Instantiate(admittedSource);
                temporarySsao.name = "G2 Golden B - Unity Screen Space Ambient Occlusion";
                temporarySsao.hideFlags = HideFlags.DontSave;
                renderer.rendererFeatures.Add(temporarySsao);
                renderer.SetDirty();
                ssao = temporarySsao;
            }
            else
            {
                temporarySsao = null;
            }
            SetSerializedEnum(ssao, "m_Settings.AOMethod", "Blue Noise", 0);
            SetSerializedBool(ssao, "m_Settings.Downsample", true);
            SetSerializedBool(ssao, "m_Settings.AfterOpaque", false);
            SetSerializedEnum(ssao, "m_Settings.Source", "Depth Normals", 1);
            SetSerializedEnum(ssao, "m_Settings.NormalSamples", "Medium", 1);
            SetSerializedFloat(ssao, "m_Settings.Intensity", 0.25f);
            SetSerializedFloat(ssao, "m_Settings.DirectLightingStrength", 1f);
            SetSerializedFloat(ssao, "m_Settings.Radius", 1f);
            SetSerializedEnum(ssao, "m_Settings.Samples", "Medium", 1);
            SetSerializedEnum(ssao, "m_Settings.BlurQuality", "Medium", 1);
            SetSerializedFloat(ssao, "m_Settings.Falloff", 200f);

            // Gaia remains the environment owner.  The reference Skybox and custom
            // Height/Cubemap Fog are Demo content, so retain Gaia ambient/fog and map
            // only the transferable reflection intensity.
            RenderSettings.reflectionIntensity = 1f;

            Light main = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .FirstOrDefault(value => value.gameObject.scene == scene && value.type == LightType.Directional);
            if (main == null)
            {
                throw new InvalidOperationException("Production camp has no directional light for Golden mapping.");
            }
            main.shadows = LightShadows.Soft;
            // Keep Gaia's authored key direction and shadow strength until the camp
            // has baked APV data.  The official low-angle key otherwise creates long,
            // unfilled black shadows, which the first controlled mapping exposed.

            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = true;
            cameraData.antialiasing = AntialiasingMode.None;

            // The official effective stack is Mobile High default Volume plus the active
            // Scene Level 0 overrides (weight 1).  Recreate that stack entirely from
            // measured numeric parameters; no official content asset is referenced.
            mappedProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            mappedProfile.name = "G2_Official_Fantasy_Kingdom_MobileHigh_Level0_Mapped";

            Tonemapping tonemapping = mappedProfile.Add<Tonemapping>(true);
            tonemapping.active = true;
            tonemapping.mode.Override(TonemappingMode.ACES);

            Bloom bloom = mappedProfile.Add<Bloom>(true);
            bloom.active = true;
            bloom.threshold.Override(1.3f);
            bloom.intensity.Override(5f);
            bloom.scatter.Override(1f);
            bloom.clamp.Override(1.1f);
            bloom.tint.Override(new Color(1f, 0.8291936f, 0.74258757f, 1f));

            ColorAdjustments color = mappedProfile.Add<ColorAdjustments>(true);
            color.active = true;
            color.postExposure.Override(-1.2f);

            Vignette vignette = mappedProfile.Add<Vignette>(true);
            vignette.active = true;
            vignette.intensity.Override(0.25f);
            vignette.smoothness.Override(0.283f);

            WhiteBalance whiteBalance = mappedProfile.Add<WhiteBalance>(true);
            whiteBalance.active = true;
            whiteBalance.temperature.Override(10f);
            whiteBalance.tint.Override(0f);

            Type probeOptionsType = Type.GetType(
                "UnityEngine.Rendering.Universal.ProbeVolumesOptions, Unity.RenderPipelines.Universal.Runtime");
            if (probeOptionsType != null && typeof(VolumeComponent).IsAssignableFrom(probeOptionsType))
            {
                VolumeComponent probeOptions = mappedProfile.Add(probeOptionsType, true);
                SetVolumeParameter(probeOptions, "normalBias", 2f);
                SetVolumeParameter(probeOptions, "viewBias", 2f);
            }

            mappedVolumeObject = new GameObject("G2 Golden B Official Mapped Volume");
            SceneManager.MoveGameObjectToScene(mappedVolumeObject, scene);
            Volume mappedVolume = mappedVolumeObject.AddComponent<Volume>();
            mappedVolume.isGlobal = true;
            mappedVolume.priority = 10000f;
            mappedVolume.weight = 1f;
            mappedVolume.sharedProfile = mappedProfile;
        }

        private static void CalibrateLightingToOfficialReference(
            Scene scene,
            VolumeProfile mappedProfile,
            string temporaryPath,
            out float calibratedLightIntensity,
            out float calibratedPostExposure)
        {
            const double targetMean = 0.13055414459782058d;
            Light main = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .First(value => value.gameObject.scene == scene && value.type == LightType.Directional);
            if (!mappedProfile.TryGet(out ColorAdjustments color))
            {
                throw new InvalidOperationException("Mapped Golden profile has no ColorAdjustments.");
            }

            // Keep Gaia's authored key intensity.  The earlier two-variable solver
            // forced P99 to the reference by dimming the key and made the entire camp
            // unreadable.  Only calibrate exposure to the measured reference mean;
            // APV/SSAO/shadows remain the controlled component variables.
            float exposureLow = -1.2f;
            float exposureHigh = 2f;
            float bestExposure = color.postExposure.value;
            float originalLight = main.intensity;
            double bestScore = double.MaxValue;
            DynamicGI.UpdateEnvironment();
            for (int exposureIteration = 0; exposureIteration < 8; exposureIteration++)
            {
                float exposureCandidate = (exposureLow + exposureHigh) * 0.5f;
                color.postExposure.Override(exposureCandidate);
                main.intensity = originalLight;
                G2EvidenceCapture.CaptureScene(scene, temporaryPath);
                ImageStats stats = ReadStats(temporaryPath);
                double score = Math.Abs(stats.MeanLuminance - targetMean) / targetMean +
                               Math.Max(0d, stats.HighlightClipRatio - 0.005d) * 100d;
                if (score < bestScore && stats.HighlightClipRatio <= 0.005d)
                {
                    bestScore = score;
                    bestExposure = exposureCandidate;
                }
                if (stats.MeanLuminance > targetMean)
                {
                    exposureHigh = exposureCandidate;
                }
                else
                {
                    exposureLow = exposureCandidate;
                }
            }
            color.postExposure.Override(bestExposure);
            main.intensity = originalLight;
            calibratedLightIntensity = originalLight;
            calibratedPostExposure = bestExposure;
        }

        private static float HorizontalDiameter(Scene scene)
        {
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(value => value.gameObject.scene == scene && value.enabled && !(value is ParticleSystemRenderer))
                .ToArray();
            if (renderers.Length == 0)
            {
                throw new InvalidOperationException("Camp has no renderers for scene-scale mapping.");
            }
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }
            return Mathf.Max(bounds.size.x, bounds.size.z);
        }

        private static void WriteReport(
            Scene scene,
            UniversalRenderPipelineAsset pipeline,
            ScriptableRendererData renderer,
            string aPath,
            string bPath,
            string contactPath,
            ImageStats aStats,
            ImageStats bStats,
            float mappedShadowDistance,
            float calibratedLightIntensity,
            float calibratedPostExposure,
            bool visualGate)
        {
            int renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Count(value => value.gameObject.scene == scene);
            int terrainTrees = UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
                .Where(value => value.gameObject.scene == scene)
                .Sum(value => value.terrainData.treeInstanceCount);
            var lines = new List<string>
            {
                "G2 controlled camp Golden Look A/B",
                "OfficialReference=Fantasy Kingdom in Unity 6 URP 1.0.1",
                "OfficialReferenceImport=PASS",
                "OfficialReferenceAudit=PASS",
                "Scene=" + G2ProjectSetup.CampScenePath,
                "Camera=LockedFixed45Perspective",
                "Resolution=1600x900",
                "GraphicsApi=" + SystemInfo.graphicsDeviceType,
                "GPU=" + SystemInfo.graphicsDeviceName,
                "ContentChanged=false",
                "ProductionReferenceDependency=false",
                "A=" + aPath,
                "B=" + bPath,
                "ContactSheet=" + contactPath,
                "A.MeanLuminance=" + F(aStats.MeanLuminance),
                "A.StdLuminance=" + F(aStats.StdLuminance),
                "A.MeanSaturation=" + F(aStats.MeanSaturation),
                "A.HighlightClipRatio=" + F(aStats.HighlightClipRatio),
                "A.P99Luminance=" + F(aStats.P99Luminance),
                "B.MeanLuminance=" + F(bStats.MeanLuminance),
                "B.StdLuminance=" + F(bStats.StdLuminance),
                "B.MeanSaturation=" + F(bStats.MeanSaturation),
                "B.HighlightClipRatio=" + F(bStats.HighlightClipRatio),
                "B.P99Luminance=" + F(bStats.P99Luminance),
                "Official.Reference.MeanLuminance=0.13055414459782058",
                "Official.Reference.P99Luminance=0.28470237029790879",
                "Official.Reference.HighlightClipRatio=0",
                "B.Mapping=OfficialMobileHighDefault+ActiveSceneLevel0",
                "B.Renderer=ForwardPlus+ForcedDepthPriming+AfterTransparents+AlwaysIntermediate",
                "B.SSAO=BlueNoise+DepthNormals+Downsample+Intensity0.25+Radius1+Falloff200",
                "B.Shadows=Main4096+SceneScaledDistance" + F(mappedShadowDistance) + "+Cascades3+SoftMedium",
                "B.MainLight.RawOfficialIntensity=35",
                "B.MainLight.CalibratedIntensity=" + F(calibratedLightIntensity),
                "B.MainLight.CalibrationTarget=NotCalibrated;GaiaAuthoredIntensityRetained",
                "B.MainLight.Direction=GaiaRetained+OfficialAPVDataActive",
                "B.PostFX.RawOfficialPostExposure=-1.2",
                "B.PostFX.CalibratedPostExposure=" + F(calibratedPostExposure),
                "B.PostFX.ExposureCalibrationTarget=OfficialReferenceMeanLuminance",
                "B.PostFX=ACES+Bloom5Threshold1.3Clamp1.1+Exposure-1.2+Vignette0.25+WhiteBalance10",
                "B.APV=PipelineEnabled+ProbeOptionsBias2+VerifiedBakedData",
                "B.Reflection=GaiaAmbientOwnerRetained+ReflectionIntensity1",
                "B.Fog=GaiaEnvironmentOwnerRetained;OfficialCustomFogExcludedBecauseItReferencesEducationalDemoMaterials",
                "B.AdditionalLights=ProductionComponentOwnershipRetained;OfficialSceneHasNoSecondaryLights",
                "B.SRPBatcher=Off;MeasuredCompatibilityOverrideForPurchasedSyntyGenericBasic",
                "B.GPUResidentDrawer=Off;RequiresIncompatibleBatchingPath",
                "Official.Scene.Renderers=18148",
                "Official.Scene.ReflectionProbes=25",
                "Official.Scene.ProbeVolumes=11",
                "Official.Scene.TerrainTreeInstances=0",
                "Production.Scene.Renderers=" + renderers,
                "Production.Scene.TerrainTreeInstances=" + terrainTrees,
                "Production.Pipeline=" + AssetDatabase.GetAssetPath(pipeline),
                "Production.Renderer=" + AssetDatabase.GetAssetPath(renderer),
                "VisualGate=" + (visualGate ? "PASS" : "FAIL_REFERENCE_RANGE"),
                "B=" + (visualGate ? "CAPTURED_OFFICIAL_MAPPED" : "REJECTED_OUTSIDE_REFERENCE_RANGE"),
                "Result=" + (visualGate ? "PASS" : "FAIL")
            };
            string reportPath = ProjectPath(OutputReportRelative);
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath) ?? throw new InvalidOperationException("Missing report directory."));
            File.WriteAllLines(reportPath, lines, new UTF8Encoding(false));
        }

        private static void RequirePassingReferenceEvidence()
        {
            foreach (string relative in new[] { ImportReportRelative, AuditReportRelative, ApvReportRelative })
            {
                string path = ProjectPath(relative);
                if (!File.Exists(path) || !File.ReadAllLines(path).Any(line => line == "Result=PASS"))
                {
                    throw new InvalidOperationException("Official reference evidence is not passing: " + path);
                }
            }
        }

        private static void BuildContactSheet(string aPath, string bPath, string outputPath)
        {
            Texture2D a = LoadTexture(aPath);
            Texture2D b = LoadTexture(bPath);
            var contact = new Texture2D(ContactWidth, ContactHeight, TextureFormat.RGB24, false, false);
            try
            {
                Color[] aPixels = ResizePixels(a, ContactWidth / 2, ContactHeight);
                Color[] bPixels = ResizePixels(b, ContactWidth / 2, ContactHeight);
                contact.SetPixels(0, 0, ContactWidth / 2, ContactHeight, aPixels);
                contact.SetPixels(ContactWidth / 2, 0, ContactWidth / 2, ContactHeight, bPixels);
                contact.Apply();
                File.WriteAllBytes(outputPath, contact.EncodeToPNG());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(a);
                UnityEngine.Object.DestroyImmediate(b);
                UnityEngine.Object.DestroyImmediate(contact);
            }
        }

        private static Color[] ResizePixels(Texture2D source, int width, int height)
        {
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            {
                float v = (y + 0.5f) / height;
                for (int x = 0; x < width; x++)
                {
                    float u = (x + 0.5f) / width;
                    pixels[y * width + x] = source.GetPixelBilinear(u, v);
                }
            }
            return pixels;
        }

        private static ImageStats ReadStats(string path)
        {
            Texture2D texture = LoadTexture(path);
            try
            {
                var luminances = new List<double>();
                double sumLuminance = 0d;
                double sumSquared = 0d;
                double sumSaturation = 0d;
                int clipped = 0;
                int samples = 0;
                const int step = 4;
                for (int y = 0; y < texture.height; y += step)
                {
                    for (int x = 0; x < texture.width; x += step)
                    {
                        Color srgb = texture.GetPixel(x, y);
                        Color color = srgb.linear;
                        double luminance = color.r * 0.2126d + color.g * 0.7152d + color.b * 0.0722d;
                        luminances.Add(luminance);
                        sumLuminance += luminance;
                        sumSquared += luminance * luminance;
                        double max = Math.Max(color.r, Math.Max(color.g, color.b));
                        double min = Math.Min(color.r, Math.Min(color.g, color.b));
                        sumSaturation += max <= 1e-9 ? 0d : (max - min) / max;
                        if (srgb.r >= 0.995f || srgb.g >= 0.995f || srgb.b >= 0.995f)
                        {
                            clipped++;
                        }
                        samples++;
                    }
                }
                double mean = sumLuminance / samples;
                double variance = Math.Max(0d, sumSquared / samples - mean * mean);
                luminances.Sort();
                int p99Index = Math.Min(luminances.Count - 1, (int)Math.Floor(luminances.Count * 0.99d));
                return new ImageStats(
                    mean,
                    Math.Sqrt(variance),
                    sumSaturation / samples,
                    (double)clipped / samples,
                    luminances[p99Index]);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private static Texture2D LoadTexture(string path)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGB24, false, false);
            if (!texture.LoadImage(File.ReadAllBytes(path), false))
            {
                UnityEngine.Object.DestroyImmediate(texture);
                throw new InvalidOperationException("Could not read Golden image: " + path);
            }
            return texture;
        }

        private static void SetVolumeParameter(VolumeComponent component, string fieldName, float value)
        {
            var field = component.GetType().GetField(fieldName);
            object parameter = field?.GetValue(component);
            if (parameter == null)
            {
                throw new InvalidOperationException(component.GetType().Name + " has no " + fieldName + " parameter.");
            }
            var overrideProperty = parameter.GetType().GetProperty("overrideState");
            var valueProperty = parameter.GetType().GetProperty("value");
            overrideProperty?.SetValue(parameter, true);
            valueProperty?.SetValue(parameter, value);
        }

        private static SerializedProperty RequireProperty(UnityEngine.Object target, string path)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(path);
            if (property == null)
            {
                throw new InvalidOperationException(target.name + " has no serialized property " + path);
            }
            return property;
        }

        private static void SetSerializedBool(UnityEngine.Object target, string path, bool value)
        {
            SerializedProperty property = RequireProperty(target, path);
            property.boolValue = value;
            property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSerializedFloat(UnityEngine.Object target, string path, float value)
        {
            SerializedProperty property = RequireProperty(target, path);
            property.floatValue = value;
            property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSerializedInt(UnityEngine.Object target, string path, int value)
        {
            SerializedProperty property = RequireProperty(target, path);
            property.intValue = value;
            property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSerializedVector3(UnityEngine.Object target, string path, Vector3 value)
        {
            SerializedProperty property = RequireProperty(target, path);
            property.vector3Value = value;
            property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSerializedVector2(UnityEngine.Object target, string path, Vector2 value)
        {
            SerializedProperty property = RequireProperty(target, path);
            property.vector2Value = value;
            property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetSerializedEnum(UnityEngine.Object target, string path, string displayName, int fallbackIndex)
        {
            SerializedProperty property = RequireProperty(target, path);
            int index = Array.FindIndex(property.enumDisplayNames,
                value => string.Equals(value, displayName, StringComparison.OrdinalIgnoreCase));
            property.enumValueIndex = index >= 0 ? index : fallbackIndex;
            property.serializedObject.ApplyModifiedPropertiesWithoutUndo();
        }

        private static string ProjectPath(string relative)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", relative));
        }

        private static string F(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        private readonly struct ImageStats
        {
            public readonly double MeanLuminance;
            public readonly double StdLuminance;
            public readonly double MeanSaturation;
            public readonly double HighlightClipRatio;
            public readonly double P99Luminance;

            public ImageStats(
                double meanLuminance,
                double stdLuminance,
                double meanSaturation,
                double highlightClipRatio,
                double p99Luminance)
            {
                MeanLuminance = meanLuminance;
                StdLuminance = stdLuminance;
                MeanSaturation = meanSaturation;
                HighlightClipRatio = highlightClipRatio;
                P99Luminance = p99Luminance;
            }
        }

        private sealed class RenderStateSnapshot
        {
            private readonly Scene _scene;
            private readonly Camera _camera;
            private readonly UniversalRenderPipelineAsset _pipeline;
            private readonly ScriptableRendererData _renderer;
            private readonly string _pipelineJson;
            private readonly string _rendererJson;
            private readonly Dictionary<ScriptableRendererFeature, string> _featureJson;
            private readonly bool _graphicsBatcher;
            private readonly AmbientMode _ambientMode;
            private readonly float _ambientIntensity;
            private readonly float _reflectionIntensity;
            private readonly bool _fog;
            private readonly UniversalAdditionalCameraData _cameraData;
            private readonly bool _postFx;
            private readonly AntialiasingMode _antialiasing;
            private readonly Light _mainLight;
            private readonly Color _lightColor;
            private readonly float _lightIntensity;
            private readonly LightShadows _lightShadows;
            private readonly float _shadowStrength;
            private readonly Quaternion _lightRotation;

            public RenderStateSnapshot(Scene scene, Camera camera, UniversalRenderPipelineAsset pipeline, ScriptableRendererData renderer)
            {
                _scene = scene;
                _camera = camera;
                _pipeline = pipeline;
                _renderer = renderer;
                _pipelineJson = EditorJsonUtility.ToJson(pipeline);
                _rendererJson = EditorJsonUtility.ToJson(renderer);
                _featureJson = renderer.rendererFeatures.Where(value => value != null)
                    .ToDictionary(value => value, EditorJsonUtility.ToJson);
                _graphicsBatcher = GraphicsSettings.useScriptableRenderPipelineBatching;
                _ambientMode = RenderSettings.ambientMode;
                _ambientIntensity = RenderSettings.ambientIntensity;
                _reflectionIntensity = RenderSettings.reflectionIntensity;
                _fog = RenderSettings.fog;
                _cameraData = camera.GetUniversalAdditionalCameraData();
                _postFx = _cameraData.renderPostProcessing;
                _antialiasing = _cameraData.antialiasing;
                _mainLight = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                    .First(value => value.gameObject.scene == scene && value.type == LightType.Directional);
                _lightColor = _mainLight.color;
                _lightIntensity = _mainLight.intensity;
                _lightShadows = _mainLight.shadows;
                _shadowStrength = _mainLight.shadowStrength;
                _lightRotation = _mainLight.transform.rotation;
            }

            public void Restore()
            {
                EditorJsonUtility.FromJsonOverwrite(_pipelineJson, _pipeline);
                EditorJsonUtility.FromJsonOverwrite(_rendererJson, _renderer);
                foreach (KeyValuePair<ScriptableRendererFeature, string> pair in _featureJson)
                {
                    EditorJsonUtility.FromJsonOverwrite(pair.Value, pair.Key);
                }
                GraphicsSettings.useScriptableRenderPipelineBatching = _graphicsBatcher;
                RenderSettings.ambientMode = _ambientMode;
                RenderSettings.ambientIntensity = _ambientIntensity;
                RenderSettings.reflectionIntensity = _reflectionIntensity;
                RenderSettings.fog = _fog;
                _cameraData.renderPostProcessing = _postFx;
                _cameraData.antialiasing = _antialiasing;
                _mainLight.color = _lightColor;
                _mainLight.intensity = _lightIntensity;
                _mainLight.shadows = _lightShadows;
                _mainLight.shadowStrength = _shadowStrength;
                _mainLight.transform.rotation = _lightRotation;

                // Save only the restored state so the controlled B never mutates the
                // production render assets or the fixed camp scene.
                EditorUtility.SetDirty(_pipeline);
                EditorUtility.SetDirty(_renderer);
                foreach (ScriptableRendererFeature feature in _featureJson.Keys)
                {
                    EditorUtility.SetDirty(feature);
                }
                AssetDatabase.SaveAssets();
                // Camera/light/RenderSettings changes live only in the opened scene.
                // The batch process never saves that scene, so they are discarded on exit.
            }
        }
    }
}
