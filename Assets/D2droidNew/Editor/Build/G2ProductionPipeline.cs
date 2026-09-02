using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Repeatable G2 preparation route.  It composes mature component-owned
    /// generation/import steps and does not own Hub or Rift layout.
    /// </summary>
    public static class G2ProductionPipeline
    {
        private const string ReportPath = "build/unity-reports/g2-production-pipeline.txt";

        [MenuItem("D2droidNew/G2/Prepare Production Scenes")]
        public static void Prepare()
        {
            G2ComponentSetup.VerifyProductionComponents();
            string[] compatiblePipelineAssets = ConfigureSyntyCompatibleBatching();

            // Fixed Hub: Blueprint -> Gaia/GeNa -> semantic gameplay binding.
            G2GeNaPresetImporter.RunConceptHubSmoke();
            G2GeneratedHubPlayableBinder.BindProductionCamp();

            // Random Rift: official SnapGridFlow sample structure -> purchased
            // Synty module mapping -> Dungeon Architect scene migration.
            G2SnapGridFlowPipeline.ConfigureSyntySnapGridFlow();
            G2SnapGridFlowSceneMigrator.ConfigureRiftScene();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var report = new StringBuilder();
            report.AppendLine("G2 component-owned production pipeline");
            report.AppendLine("Hub=Blueprint->Gaia->GeNa->ORKBinding");
            report.AppendLine("Rift=DungeonArchitectSnapGridFlow->RuntimeNavigation->ORKMarkerBinding");
            report.AppendLine("SyntyShaderCompatibility=SRPBatcherOff+DynamicBatchingOn");
            foreach (string pipelineAsset in compatiblePipelineAssets)
            {
                report.AppendLine("ConfiguredRenderPipeline=" + pipelineAsset);
            }
            report.AppendLine("CampScene=" + G2ProjectSetup.CampScenePath);
            report.AppendLine("RiftScene=" + G2ProjectSetup.RiftScenePath);
            report.AppendLine("Result=PASS");
            string absolute = Path.GetFullPath(ReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute) ?? "build/unity-reports");
            File.WriteAllText(absolute, report.ToString(), new UTF8Encoding(false));
            Debug.Log("[D2DROID_G2_PRODUCTION_PIPELINE] " + report.ToString().Replace(Environment.NewLine, " "));
        }

        private static string[] ConfigureSyntyCompatibleBatching()
        {
            // The purchased Synty Generic_Basic Shader Graph produces corrupted
            // per-object colors with Unity 6's SRP Batcher in this project. Keep
            // URP and use its supported asset switches; dynamic batching provides
            // the compatible low-poly fallback for both PC evidence and Android.
            var assets = new HashSet<UniversalRenderPipelineAsset>();
            AddPipelineAsset(GraphicsSettings.defaultRenderPipeline, assets);
            AddPipelineAsset(GraphicsSettings.currentRenderPipeline, assets);
            for (int index = 0; index < QualitySettings.names.Length; index++)
            {
                AddPipelineAsset(QualitySettings.GetRenderPipelineAssetAt(index), assets);
            }
            if (assets.Count == 0)
            {
                throw new InvalidOperationException("G2 requires at least one active Universal Render Pipeline asset.");
            }

            foreach (UniversalRenderPipelineAsset asset in assets)
            {
                asset.useSRPBatcher = false;
                asset.supportsDynamicBatching = true;
                EditorUtility.SetDirty(asset);
            }
            GraphicsSettings.useScriptableRenderPipelineBatching = false;
            return assets.Select(AssetDatabase.GetAssetPath)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .OrderBy(path => path, StringComparer.Ordinal)
                .ToArray();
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
    }
}
