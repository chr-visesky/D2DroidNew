using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using PackageManagerInfo = UnityEditor.PackageManager.PackageInfo;

namespace D2droidNew.Editor.Build
{
    public static class G2ComponentSetup
    {
        public const string DungeonArchitectVersion = "1.23.0";
        public const string DungeonArchitectRoot = "Assets/CodeRespawn/DungeonArchitect";
        public const string DungeonArchitectPackage =
            "local_assets/packages/framework/dungeon-architect/Dungeon Architect 1.23.0 u6000.3.19.unitypackage";
        public const string DungeonArchitectSha256 =
            "3c351adbf65b145c55f769a715a1c62c36b61c9affc41706836a5191fd1f757d";

        private static readonly LocalComponent[] LocalComponents =
        {
            new LocalComponent(
                "ORK Framework 3", "3.24.0",
                "local_assets/packages/framework/ork/RPG Editor ORK Framework 3 2025 v3.24.0.unitypackage",
                "4c47ed50ff3e9b01f6e72db1ba91613da28dbd210bb141c2e3256fcc93573685",
                "Assets/Gaming Is Love/Makinom 2/DLL/ORKFramework3.dll"),
            new LocalComponent(
                "Dungeon Architect", DungeonArchitectVersion, DungeonArchitectPackage, DungeonArchitectSha256,
                "Assets/CodeRespawn/DungeonArchitect/Scripts/Core/Dungeon/Dungeon.cs"),
            new LocalComponent(
                "FEEL", "6.0",
                "local_assets/packages/framework/presentation/feel/Feel v6.0.unitypackage",
                "b422040ecba5efd0b6b54f2667d7ba2bbba30e7511e2f10b6bfd8fceb7dd4438",
                "Assets/Feel/readme.txt"),
            new LocalComponent(
                "DOTween Pro", "1.0.430",
                "local_assets/packages/framework/presentation/dotween-pro/DOTween Pro 1.0.430.unitypackage",
                "2244448acb4b8cbb2ef97794d1c22d7e4225e1a506fec79c357dafcda6d4882f",
                "Assets/Plugins/Demigiant/DOTweenPro/DOTweenAnimation.cs"),
        };

        private static readonly KeyValuePair<string, string>[] UnityPackages =
        {
            Pair("com.unity.ai.navigation", "2.0.9"),
            Pair("com.unity.addressables", "2.7.6"),
            Pair("com.unity.adaptiveperformance", "6.0.0"),
            Pair("com.unity.animation.rigging", "1.3.0"),
            Pair("com.unity.cinemachine", "3.1.5"),
            Pair("com.unity.inputsystem", "1.20.0"),
            Pair("com.unity.localization", "1.5.9"),
            Pair("com.unity.memoryprofiler", "1.1.9"),
            Pair("com.unity.render-pipelines.universal", "17.3.0"),
            Pair("com.unity.shadergraph", "17.3.0"),
        };

        [MenuItem("D2droidNew/G2/Import Production Components")]
        public static void ImportProductionComponents()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            foreach (LocalComponent component in LocalComponents)
            {
                string packagePath = Path.Combine(
                    projectRoot, component.PackagePath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(packagePath))
                {
                    throw new FileNotFoundException($"Pinned {component.Name} package is missing.", packagePath);
                }

                string actualHash = ComputeSha256(packagePath);
                if (!string.Equals(actualHash, component.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"{component.Name} package hash mismatch: expected {component.Sha256}, got {actualHash}.");
                }

                if (AssetDatabase.LoadMainAssetAtPath(component.ImportEvidencePath) == null)
                {
                    Debug.Log($"[D2DROID_G2_COMPONENTS] Importing {component.Name} {component.Version}.");
                    AssetDatabase.ImportPackage(packagePath, false);
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
            }

            VerifyProductionComponents();
        }

        public static void VerifyProductionComponents()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
            var localSummary = new List<string>();
            foreach (LocalComponent component in LocalComponents)
            {
                string packagePath = Path.Combine(
                    projectRoot, component.PackagePath.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(packagePath))
                {
                    throw new FileNotFoundException($"Pinned {component.Name} package is missing.", packagePath);
                }

                string actualHash = ComputeSha256(packagePath);
                if (!string.Equals(actualHash, component.Sha256, StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidOperationException(
                        $"{component.Name} package hash mismatch: expected {component.Sha256}, got {actualHash}.");
                }

                if (AssetDatabase.LoadMainAssetAtPath(component.ImportEvidencePath) == null)
                {
                    throw new InvalidOperationException(
                        $"{component.Name} {component.Version} is not imported: {component.ImportEvidencePath} is missing.");
                }

                localSummary.Add($"{component.Name}={component.Version}");
            }

            VerifyLoadedType("ORK Framework", "GamingIsLove.ORKFramework.ORK");
            VerifyLoadedType("Dungeon Architect", "DungeonArchitect.Dungeon");
            VerifyLoadedType("FEEL", "MoreMountains.Feedbacks.MMF_Player");
            VerifyLoadedType("DOTween Pro", "DG.Tweening.DOTweenAnimation");

            Dictionary<string, PackageManagerInfo> registered = PackageManagerInfo.GetAllRegisteredPackages()
                .ToDictionary(package => package.name, StringComparer.Ordinal);
            var unitySummary = new List<string>();
            foreach (KeyValuePair<string, string> expected in UnityPackages)
            {
                if (!registered.TryGetValue(expected.Key, out PackageManagerInfo package))
                {
                    throw new InvalidOperationException($"Required Unity package is not registered: {expected.Key}.");
                }

                if (!string.Equals(package.version, expected.Value, StringComparison.Ordinal))
                {
                    throw new InvalidOperationException(
                        $"Unity package version mismatch for {expected.Key}: expected {expected.Value}, got {package.version}.");
                }

                unitySummary.Add($"{expected.Key}={package.version}");
            }

            VerifyImportedFile("libd2-item Windows", "Assets/D2droidNew/Plugins/Windows/x86_64/d2item.dll");
            VerifyImportedFile("libd2-item Android arm64", "Assets/D2droidNew/Plugins/Android/arm64-v8a/libd2item.so");

            Debug.Log(
                $"[D2DROID_G2_COMPONENTS] PASS Local=[{string.Join(", ", localSummary)}] " +
                $"Unity=[{string.Join(", ", unitySummary)}] Native=libd2-item");
        }

        private static void VerifyImportedFile(string name, string assetPath)
        {
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) == null)
            {
                throw new InvalidOperationException($"{name} is not imported: {assetPath} is missing.");
            }
        }

        private static void VerifyLoadedType(string name, string fullTypeName)
        {
            bool loaded = AppDomain.CurrentDomain.GetAssemblies()
                .Any(assembly => assembly.GetType(fullTypeName, false) != null);
            if (!loaded)
            {
                throw new InvalidOperationException(
                    $"{name} files exist but runtime type {fullTypeName} is not loadable. The component is not usable yet.");
            }
        }

        private static KeyValuePair<string, string> Pair(string package, string version)
        {
            return new KeyValuePair<string, string>(package, version);
        }

        private static string ComputeSha256(string path)
        {
            using (FileStream input = File.OpenRead(path))
            using (SHA256 algorithm = SHA256.Create())
            {
                return BitConverter.ToString(algorithm.ComputeHash(input)).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private sealed class LocalComponent
        {
            public LocalComponent(
                string name,
                string version,
                string packagePath,
                string sha256,
                string importEvidencePath)
            {
                Name = name;
                Version = version;
                PackagePath = packagePath;
                Sha256 = sha256;
                ImportEvidencePath = importEvidencePath;
            }

            public string Name { get; }
            public string Version { get; }
            public string PackagePath { get; }
            public string Sha256 { get; }
            public string ImportEvidencePath { get; }
        }
    }
}
