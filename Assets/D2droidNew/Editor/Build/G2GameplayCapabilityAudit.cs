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
    /// Read-only implementation gate for G2 gameplay capabilities.  It records the concrete vendor
    /// APIs and purchased assets that must be configured before any project-owned Runtime type can
    /// be proposed.  This class is editor-only and never participates in gameplay.
    /// </summary>
    public static class G2GameplayCapabilityAudit
    {
        private const string ReportPath = "build/unity-reports/g2-gameplay-capability-audit.txt";

        private static readonly Dictionary<string, string[]> CapabilityTerms = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["CharacterAssembly"] = new[] { "EquipmentViewer", "CharacterRandomizer", "ModelPart", "Appearance", "Character", "PropBone", "RigBuilder" },
            ["EquipmentVisual"] = new[] { "EquipmentViewer", "EquipmentPart", "EquipmentSlot", "Equipment", "PropBone", "Rig" },
            ["AnimationSequencing"] = new[] { "AnimationMachine", "AnimationNode", "Animation", "Animator", "Schematic", "Timeline" },
            ["MonsterSpawn"] = new[] { "CombatantSpawner", "AddCombatant", "Spawner", "Spawn", "DungeonMarker", "MarkerEmitter" },
            ["Movement"] = new[] { "MoveAI", "Movement", "NavMesh", "Navigation", "CharacterController", "Locomotion" },
            ["BattleAI"] = new[] { "BattleAI", "MoveAI", "AIBehaviour", "AIBehavior", "Battle", "Combatant" },
            ["AbilityExecution"] = new[] { "Ability", "BattleAction", "ActionNode", "Schematic", "Skill", "Damage" }
        };

        private static readonly string[] RequiredAssemblies =
        {
            "ORKFramework3",
            "Makinom2",
            "Unity.Animation.Rigging",
            "Unity.AI.Navigation"
        };

        private static readonly (string Label, string Path, string Filter)[] AssetEvidence =
        {
            ("Synty character presets", "Assets/Synty/PolygonFantasyHeroCharacters/Prefabs/Characters_Presets", "t:Prefab"),
            ("Synty modular static parts", "Assets/Synty/PolygonFantasyHeroCharacters/Prefabs/Characters_ModularParts_Static", "t:Prefab"),
            ("Synty hero weapons", "Assets/Synty/PolygonFantasyHeroCharacters/Prefabs/Weapons", "t:Prefab"),
            ("Synty locomotion animation clips", "Assets/Synty/AnimationBaseLocomotion", "t:AnimationClip"),
            ("Synty sword animation clips", "Assets/Synty/AnimationSwordCombat", "t:AnimationClip"),
            ("Synty bow animation clips", "Assets/Synty/AnimationBowCombat", "t:AnimationClip"),
            ("Mage animation clips", "Assets/MageAnimationPack", "t:AnimationClip"),
            ("Dungeon Architect prefabs", "Assets/CodeRespawn/DungeonArchitect", "t:Prefab")
        };

        private static readonly Dictionary<string, string> OwnershipDecisions = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["CharacterAssembly"] = "Synty modular hierarchy/presets provide the parts; ORK model/equipment configuration owns selection. Only an importer or ID-to-part adapter may bridge libd2 appearance data.",
            ["EquipmentVisual"] = "ORK EquipmentViewer/equipment configuration owns visible equipment; Synty prop bones and Unity Animation Rigging own attachment/IK. No project equipment-visual runtime is allowed.",
            ["AnimationSequencing"] = "Mecanim Animator state machines and ORK/Makinom animation schematics own sequencing; purchased Synty/Mage packs provide clips. No project animation sequencer is allowed.",
            ["MonsterSpawn"] = "Dungeon Architect emits dungeon markers; ORK CombatantSpawner/Add Combatant configuration performs spawning. A marker-to-ORK adapter may translate identifiers only.",
            ["Movement"] = "ORK movement/Move AI configuration owns gameplay movement and Unity AI Navigation owns paths/NavMesh. Synty locomotion is presentation input, not a parallel gameplay motor.",
            ["BattleAI"] = "ORK Battle AI and Move AI own decision/execution configuration. D2MOO/OpenDiablo2 behavior is mapped into ORK settings/schematics, not implemented as a new AI runtime.",
            ["AbilityExecution"] = "ORK abilities, battle actions and schematics own execution. libd2 supplies authoritative values and D2MOO/OpenDiablo2 supplies behavior; adapters import/map these into ORK."
        };

        public static void Audit()
        {
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            var report = new StringBuilder();
            var failures = new List<string>();
            report.AppendLine("D2droidNew G2 component-first gameplay capability audit");
            report.AppendLine("Unity=" + Application.unityVersion);
            report.AppendLine("Scope=Character Assembly, Equipment Visual, Animation Sequencing, Monster Spawn, Movement, Battle AI, Ability Execution");
            report.AppendLine("Rule=Configuration/Schematic/Importer/Adapter first; no parallel Runtime Manager/System/Controller/Behavior.");
            report.AppendLine();

            foreach (string requiredAssembly in RequiredAssemblies)
            {
                Assembly assembly = assemblies.FirstOrDefault(value => string.Equals(value.GetName().Name, requiredAssembly, StringComparison.Ordinal));
                if (assembly == null)
                {
                    failures.Add("Missing assembly " + requiredAssembly);
                    report.AppendLine("ASSEMBLY MISSING " + requiredAssembly);
                }
                else
                {
                    report.AppendLine("ASSEMBLY PASS " + requiredAssembly + " version=" + assembly.GetName().Version);
                }
            }
            report.AppendLine();

            foreach ((string label, string path, string filter) in AssetEvidence)
            {
                int count = AssetDatabase.IsValidFolder(path) ? AssetDatabase.FindAssets(filter, new[] { path }).Length : 0;
                report.AppendLine($"ASSET {(count > 0 ? "PASS" : "MISSING")} {label} count={count} path={path}");
            }
            report.AppendLine($"ASSET {(File.Exists(ProjectAbsolutePath("Assets/Synty/PolygonFantasyHeroCharacters/Scripts/CharacterRandomizer.cs")) ? "PASS" : "MISSING")} Synty CharacterRandomizer sample path=Assets/Synty/PolygonFantasyHeroCharacters/Scripts/CharacterRandomizer.cs");
            report.AppendLine($"ASSET {(File.Exists(ProjectAbsolutePath("Assets/Synty/Tools/SyntyPropBoneTool/Editor/PropBoneBinderEditor.cs")) ? "PASS" : "MISSING")} Synty Prop Bone Tool path=Assets/Synty/Tools/SyntyPropBoneTool/Editor/PropBoneBinderEditor.cs");
            report.AppendLine();

            List<Type> relevantTypes = assemblies.SelectMany(SafeTypes).Where(IsRelevantVendorType).ToList();
            foreach (KeyValuePair<string, string[]> capability in CapabilityTerms)
            {
                report.AppendLine("CAPABILITY " + capability.Key);
                report.AppendLine("  OWNERSHIP " + OwnershipDecisions[capability.Key]);
                List<Type> matches = relevantTypes
                    .Where(type => capability.Value.Any(term => Contains(type.FullName, term)))
                    .OrderByDescending(type => MatchScore(type.FullName, capability.Value))
                    .ThenBy(type => type.Assembly.GetName().Name, StringComparer.Ordinal)
                    .ThenBy(type => type.FullName, StringComparer.Ordinal)
                    .Take(40)
                    .ToList();
                if (matches.Count == 0)
                {
                    failures.Add("No vendor candidates for " + capability.Key);
                    report.AppendLine("  CANDIDATES MISSING");
                }
                foreach (Type type in matches)
                {
                    report.AppendLine($"  TYPE {type.FullName} | {type.Assembly.GetName().Name}");
                    foreach (MethodInfo method in SafeMethods(type)
                                 .Where(method => capability.Value.Any(term => Contains(method.Name, term)))
                                 .OrderBy(method => method.Name, StringComparer.Ordinal)
                                 .Take(8))
                    {
                        report.AppendLine("    METHOD " + method.Name + "(" + string.Join(",", method.GetParameters().Select(value => value.ParameterType.Name)) + ")");
                    }
                }
                report.AppendLine("  GATE=CONFIGURE_OR_ADAPT_EXISTING_CAPABILITY");
                report.AppendLine();
            }

            string absoluteReportPath = ProjectAbsolutePath(ReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteReportPath) ?? throw new InvalidOperationException("Missing report directory."));
            File.WriteAllText(absoluteReportPath, report.ToString(), new UTF8Encoding(false));
            Debug.Log(report.ToString());
            if (failures.Count > 0)
            {
                throw new BuildFailedException("Gameplay capability audit failed: " + string.Join("; ", failures));
            }
        }

        private static IEnumerable<Type> SafeTypes(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.Where(value => value != null);
            }
        }

        private static IEnumerable<MethodInfo> SafeMethods(Type type)
        {
            try
            {
                return type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
                    .Where(method => !method.IsSpecialName);
            }
            catch
            {
                return Array.Empty<MethodInfo>();
            }
        }

        private static bool IsRelevantVendorType(Type type)
        {
            if (type == null || string.IsNullOrEmpty(type.FullName))
            {
                return false;
            }
            string assemblyName = type.Assembly.GetName().Name ?? string.Empty;
            return assemblyName.StartsWith("ORKFramework3", StringComparison.Ordinal) ||
                   assemblyName.StartsWith("Makinom2", StringComparison.Ordinal) ||
                   assemblyName.StartsWith("Unity.Animation.Rigging", StringComparison.Ordinal) ||
                   assemblyName.StartsWith("Unity.AI.Navigation", StringComparison.Ordinal) ||
                   assemblyName.StartsWith("UnityEngine.AnimationModule", StringComparison.Ordinal) ||
                   assemblyName.StartsWith("UnityEngine.AIModule", StringComparison.Ordinal) ||
                   type.FullName.StartsWith("CodeRespawn.", StringComparison.Ordinal) ||
                   type.FullName.StartsWith("DungeonArchitect", StringComparison.Ordinal) ||
                   type.FullName.StartsWith("Synty.", StringComparison.Ordinal) ||
                   type.Name == "CharacterRandomizer";
        }

        private static int MatchScore(string value, IEnumerable<string> terms)
        {
            return terms.Sum(term => Contains(value, term) ? term.Length : 0);
        }

        private static bool Contains(string value, string term)
        {
            return value != null && value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ProjectAbsolutePath(string projectPath)
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));
        }
    }
}
