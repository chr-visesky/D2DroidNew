using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace D2droidNew.Editor.Build
{
    public static class G1Build
    {
        public static void BuildAndroidShell()
        {
            G1ProjectSetup.Configure();

            if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
            {
                throw new InvalidOperationException("Unable to switch the active build target to Android.");
            }

            string outputPath = Path.GetFullPath("build/unity-artifacts/android/D2droidNew-G1.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath) ?? "build/unity-artifacts/android");

            BuildPlayerOptions options = new BuildPlayerOptions
            {
                scenes = new[] { G1ProjectSetup.ScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Android G1 build failed: {report.summary.result}; errors={report.summary.totalErrors}");
            }

            UnityEngine.Debug.Log(
                $"[D2DROID_G1] Android build succeeded: {outputPath}; bytes={report.summary.totalSize}");
        }
    }
}
