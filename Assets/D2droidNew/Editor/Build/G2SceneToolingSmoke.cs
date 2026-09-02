using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Editor-only compatibility audit.  It interrogates the vendor assemblies and assets without
    /// introducing a project-owned Runtime scene generation system.
    /// </summary>
    public static class G2SceneToolingSmoke
    {
        private static readonly string[] RequiredTypes =
        {
            "GeNa.Core.GeNaSpawner",
            "GeNa.Core.Spawner",
            "GeNa.Core.GeNaSpawnerData",
            "GeNa.Core.SpawnerData",
            "GeNa.Core.GeNaMapBuilder",
            "GeNa.Core.AreaSpawnBuilder",
            "GeNa.Core.GeNaEvents",
            "GeNa.Core.Spline",
            "GeNa.Core.GeNaSpline",
            "Gaia.GaiaSessionManager",
            "Gaia.Spawner",
            "Gaia.SpawnerSettings",
            "Gaia.BiomePreset"
        };

        private static readonly string[] SyntyRoots =
        {
            "Assets/Synty/PolygonFantasyKingdom",
            "Assets/PolygonAdventure",
            "Assets/Synty/PolygonDungeonRealms"
        };

        public static void AuditApi()
        {
            var report = new StringBuilder();
            var missing = new List<string>();
            report.AppendLine("D2droidNew G2 scene tooling API audit");
            report.AppendLine($"Unity={Application.unityVersion}");
            report.AppendLine();

            foreach (string fullName in RequiredTypes)
            {
                Type type = FindType(fullName);
                if (type == null)
                {
                    missing.Add(fullName);
                    report.AppendLine($"MISSING TYPE {fullName}");
                    continue;
                }

                report.AppendLine($"TYPE {type.FullName} | {type.Assembly.GetName().Name}");
                foreach (FieldInfo field in type.GetFields(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                             .OrderBy(value => value.Name))
                {
                    report.AppendLine($"  FIELD {FriendlyName(field.FieldType)} {field.Name}");
                }
                foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
                             .OrderBy(value => value.Name))
                {
                    report.AppendLine($"  PROPERTY {FriendlyName(property.PropertyType)} {property.Name}");
                }

                foreach (MethodInfo method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                             .Where(value => !value.IsSpecialName)
                             .OrderBy(value => value.Name)
                             .ThenBy(value => value.GetParameters().Length))
                {
                    string parameters = string.Join(", ", method.GetParameters()
                        .Select(value => $"{FriendlyName(value.ParameterType)} {value.Name}"));
                    report.AppendLine($"  METHOD {FriendlyName(method.ReturnType)} {method.Name}({parameters})");
                }
                report.AppendLine();
            }

            foreach (string root in SyntyRoots)
            {
                int count = AssetDatabase.FindAssets("t:Prefab", new[] { root }).Length;
                report.AppendLine($"SYNTY_ROOT {root} PREFABS={count}");
            }

            string[] vendorSpawnerGuids = AssetDatabase.FindAssets(
                "t:Prefab",
                new[]
                {
                    "Assets/Procedural Worlds/GeNa",
                    "Assets/Procedural Worlds/Packages - Install/Asset Samples - Synty Studios"
                });
            int vendorSpawnerCount = vendorSpawnerGuids
                .Select(AssetDatabase.GUIDToAssetPath)
                .Count(path => Path.GetFileNameWithoutExtension(path).IndexOf("Spawner", StringComparison.OrdinalIgnoreCase) >= 0);
            report.AppendLine($"VENDOR_GENA_SPAWNER_PREFABS={vendorSpawnerCount}");

            string reportPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../build/unity-reports/g2-scene-tooling-api-audit.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath) ?? throw new InvalidOperationException("Missing report directory."));
            File.WriteAllText(reportPath, report.ToString(), new UTF8Encoding(false));
            Debug.Log(report.ToString());

            if (missing.Count > 0)
            {
                throw new BuildFailedException("Scene tooling smoke is missing vendor types: " + string.Join(", ", missing));
            }
        }

        private static Type FindType(string fullName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(fullName, false))
                .FirstOrDefault(type => type != null);
        }

        private static string FriendlyName(Type type)
        {
            if (type == null)
            {
                return "<null>";
            }

            if (!type.IsGenericType)
            {
                return type.Name;
            }

            string name = type.Name.Substring(0, type.Name.IndexOf('`'));
            return name + "<" + string.Join(",", type.GetGenericArguments().Select(FriendlyName)) + ">";
        }
    }
}
