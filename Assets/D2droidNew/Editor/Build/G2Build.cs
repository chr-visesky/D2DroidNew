using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace D2droidNew.Editor.Build
{
    public static class G2Build
    {
        public static void BuildAndroid()
        {
            // Packaging is deliberately non-authoring. Production preparation,
            // APV bake, controlled A/B and B promotion are separate evidence gates;
            // regenerating scenes here would invalidate them and could package the
            // unpromoted lighting state.
            G2ComponentSetup.VerifyProductionComponents();
            RequirePassingReport("build/unity-reports/g2-production-pipeline.txt");
            RequirePassingReport("build/unity-reports/g2-production-camp-binding.txt");
            G2GoldenLookAB.RequirePromotedProductionState();
            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                throw new InvalidOperationException("Unable to switch the active build target to Android.");
            }

            string outputPath = Path.GetFullPath("build/unity-artifacts/android/D2droidNew-G2.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? "build/unity-artifacts/android");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { G2ProjectSetup.CampScenePath, G2ProjectSetup.RiftScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Android G2 build failed: {report.summary.result}; errors={report.summary.totalErrors}");
            }

            long apkBytes = new FileInfo(outputPath).Length;
            Debug.Log(
                $"[D2DROID_G2_ANDROID] PASS Path={outputPath} ApkBytes={apkBytes} " +
                $"UncompressedBuildBytes={report.summary.totalSize} " +
                $"Scenes=2 Backend={PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android)} " +
                $"Architectures={PlayerSettings.Android.targetArchitectures}");
        }

        private static void RequirePassingReport(string relativePath)
        {
            string path = Path.GetFullPath(relativePath);
            if (!File.Exists(path) || !File.ReadAllLines(path).Any(line => line == "Result=PASS"))
            {
                throw new InvalidOperationException("Android packaging requires a passing prepared-production report: " +
                                                    relativePath);
            }
        }
    }
}
