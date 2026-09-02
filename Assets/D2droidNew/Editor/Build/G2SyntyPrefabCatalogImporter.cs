using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Editor-only deterministic catalog importer.  It classifies purchased Synty prefabs for
    /// vendor-owned Gaia/GeNa workflows; it does not place scene objects or add Runtime behavior.
    /// </summary>
    public static class G2SyntyPrefabCatalogImporter
    {
        private const string CatalogPath = "Assets/D2droidNew/SceneGeneration/Catalogs/g2-synty-prefab-catalog-v1.csv";

        private static readonly SourceRoot[] SourceRoots =
        {
            new SourceRoot("FantasyKingdom", "Assets/Synty/PolygonFantasyKingdom"),
            new SourceRoot("Adventure", "Assets/PolygonAdventure"),
            new SourceRoot("DungeonRealms", "Assets/Synty/PolygonDungeonRealms")
        };

        public static void BuildCatalog()
        {
            List<PrefabRecord> entries = ScanCatalog().ToList();
            WriteCatalog(entries);
        }

        internal static IReadOnlyList<PrefabRecord> ScanCatalog()
        {
            var entries = new List<PrefabRecord>();
            foreach (SourceRoot source in SourceRoots)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { source.Root }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid).Replace('\\', '/');
                    string name = Path.GetFileNameWithoutExtension(path);
                    entries.Add(new PrefabRecord(source.Name, Classify(path, name), path));
                }
            }

            return entries
                .OrderBy(value => value.Source, StringComparer.Ordinal)
                .ThenBy(value => value.Category, StringComparer.Ordinal)
                .ThenBy(value => value.Path, StringComparer.Ordinal)
                .ToList();
        }

        private static void WriteCatalog(IReadOnlyList<PrefabRecord> entries)
        {
            string absolutePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", CatalogPath));
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath) ?? throw new InvalidOperationException("Missing catalog directory."));
            var csv = new StringBuilder();
            csv.AppendLine("schema_version,source,category,selected_for_gena,path");
            foreach (PrefabRecord entry in entries)
            {
                csv.Append("1,")
                    .Append(entry.Source).Append(',')
                    .Append(entry.Category).Append(',')
                    .Append(entry.Category == "Excluded" ? '0' : '1').Append(',')
                    .Append('"').Append(entry.Path.Replace("\"", "\"\"")).AppendLine("\"");
            }
            File.WriteAllText(absolutePath, csv.ToString(), new UTF8Encoding(false));
            AssetDatabase.ImportAsset(CatalogPath, ImportAssetOptions.ForceSynchronousImport);

            foreach (IGrouping<string, PrefabRecord> group in entries.GroupBy(value => value.Source + "/" + value.Category).OrderBy(value => value.Key))
            {
                Debug.Log($"[D2DROID_SCENE_CATALOG] {group.Key}={group.Count()}");
            }
            Debug.Log($"[D2DROID_SCENE_CATALOG] PASS total={entries.Count} selected={entries.Count(value => value.Category != "Excluded")} path={CatalogPath}");
        }

        private static string Classify(string path, string name)
        {
            string normalized = path.ToLowerInvariant();
            string key = name.ToLowerInvariant();

            if (key.Contains("snow"))
            {
                return "Excluded";
            }

            if (ContainsAny(normalized, "/characters/", "/weapons/", "/items/", "/fx/", "/generic/", "/runes/", "/siegeengines/", "/vehicles/"))
            {
                return "Excluded";
            }

            if (IsCamp(normalized, key))
            {
                return "Camp";
            }

            if (IsBuilding(normalized, key))
            {
                return "Building";
            }

            if (ContainsAny(key, "fence", "palisade", "barricade", "fortification", "spike_wall"))
            {
                return "Fence";
            }

            if (normalized.Contains("/props/paths/") || ContainsAny(key, "_road_", "_path_", "bridge"))
            {
                return "Road";
            }

            if (normalized.Contains("/environments/") && ContainsAny(key, "rock", "boulder", "cliff", "pebble"))
            {
                return "Rock";
            }

            if (normalized.Contains("/environments/") && ContainsAny(
                    key,
                    "tree", "bush", "grass", "flower", "fern", "plant", "mushroom", "hedge", "ivy", "reed", "leaves", "lily", "lilly", "stump", "log"))
            {
                return "Vegetation";
            }

            if (normalized.Contains("/props/") && ContainsAny(
                    key,
                    "preset", "stack", "pile", "cluster", "market", "forge", "workbench", "firepit", "campfire", "anvil", "cart", "crate", "barrel", "sack", "hay", "chest", "stall", "washing", "logpile"))
            {
                return "PropCluster";
            }

            return "Excluded";
        }

        private static bool IsCamp(string path, string name)
        {
            if (name.StartsWith("sm_bld_camp_tent_", StringComparison.Ordinal) &&
                !ContainsAny(name, "cover_", "pole_", "side_", "top_"))
            {
                return true;
            }

            return ContainsAny(
                       name,
                       "firepit", "campfire", "market_stall", "blacksmith", "forge", "anvil", "training_dummy", "target_", "stash", "chest", "wagon", "hay_cart", "camp_well", "camp_hammock") ||
                   (path.Contains("/props/") && name.StartsWith("sm_prop_camp_", StringComparison.Ordinal) &&
                    ContainsAny(name, "rug", "table", "basket", "flagline", "lantern"));
        }

        private static bool IsBuilding(string path, string name)
        {
            if (path.Contains("/polygonfantasykingdom/") && path.Contains("/buildings/presets/"))
            {
                return name.Contains("optimized");
            }

            if (path.Contains("/polygonadventure/") && path.Contains("/buildings/"))
            {
                return ContainsAny(name, "sm_bld_hut_", "sm_bld_village_", "sm_bld_stall_", "sm_bld_market_", "sm_bld_well_") &&
                       !ContainsAny(name, "door", "cover", "top", "hanging", "drapes");
            }

            if (path.Contains("/polygondungeonrealms/") && path.Contains("/buildings/"))
            {
                return name.StartsWith("sm_bld_dwarf_building_", StringComparison.Ordinal);
            }

            return false;
        }

        private static bool ContainsAny(string value, params string[] fragments)
        {
            return fragments.Any(value.Contains);
        }

        private readonly struct SourceRoot
        {
            public SourceRoot(string name, string root)
            {
                Name = name;
                Root = root;
            }

            public string Name { get; }
            public string Root { get; }
        }

        internal readonly struct PrefabRecord
        {
            public PrefabRecord(string source, string category, string path)
            {
                Source = source;
                Category = category;
                Path = path;
            }

            public string Source { get; }
            public string Category { get; }
            public string Path { get; }
        }
    }
}
