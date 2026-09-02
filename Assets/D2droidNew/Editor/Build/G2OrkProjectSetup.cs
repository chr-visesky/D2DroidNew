using System;
using System.Collections.Generic;
using System.Linq;
using D2droidNew.Rift;
using GamingIsLove.Makinom;
using GamingIsLove.Makinom.Editor;
using GamingIsLove.ORKFramework;
using GamingIsLove.ORKFramework.Components;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace D2droidNew.Editor.Build
{
    internal static class G2OrkProjectSetup
    {
        internal const string HeroPrefabPath = "Assets/D2droidNew/G2/Prefabs/G2_Mage_Hero.prefab";

        internal sealed class Result
        {
            public MakinomProjectAsset Project;
            public FactionAsset PlayerFaction;
            public FactionAsset EnemyFaction;
            public StatusValueAsset MaxHealth;
            public StatusValueAsset Health;
            public AbilityAsset BasicAttack;
            public ItemAsset RewardItem;
            public CombatantAsset Hero;
            public CombatantAsset Skeleton;
            public CombatantAsset Guardian;
            public CombatantGroupAsset PlayerGroup;
        }

        internal static Result Configure()
        {
            EnsureFolder("Assets/D2droidNew/G2/Prefabs");
            GameObject heroPrefab = CreateHeroPrefab();

            MakinomProjectAsset project = MakinomAssetHelper.LoadProjectAsset();
            Maki.Initialize(project);
            ORK.Initialize();
            EditorDataHandler.DataHandlerLoaded();

            FactionAsset playerFaction = FindOrCreate<FactionAsset>("G2 Player");
            FactionAsset enemyFaction = FindOrCreate<FactionAsset>("G2 Enemy");

            DifficultyAsset difficulty = FindOrCreate<DifficultyAsset>("G2 Standard");
            difficulty.Settings.movementFactor = 1f;
            difficulty.Settings.battleFactor = 1f;
            difficulty.Settings.animationFactor = 1f;

            StatusValueAsset maxHealth = FindOrCreate<StatusValueAsset>("G2 Max Health");
            maxHealth.Settings.type = StatusValueType.Normal;
            maxHealth.Settings.startValue = 100;
            maxHealth.Settings.minValue = 1;
            maxHealth.Settings.maxValue = 9999;

            StatusValueAsset health = FindOrCreate<StatusValueAsset>("G2 Health");
            health.Settings.type = StatusValueType.Consumable;
            health.Settings.startValue = 100;
            health.Settings.startSetIn = ValueSetter.Percent;
            health.Settings.maxStatus.SetAsset(maxHealth);
            health.Settings.deathOn = StatusValueDeathType.OnMinimum;
            health.Settings.animateDamage = true;

            AbilityAsset basicAttack = FindOrCreate<AbilityAsset>("G2 Native Basic Attack");
            basicAttack.Settings.useableIn = UseableIn.Both;
            if (basicAttack.Settings.level == null || basicAttack.Settings.level.Length != 1)
            {
                basicAttack.Settings.level = new[] { new AbilityLevel() };
            }
            if (basicAttack.Settings.level[0].active == null)
            {
                basicAttack.Settings.level[0].active = new ActiveAbility();
            }
            ORK.Combatants.baseAttack = new[] { new ActiveAbilitySelection() };
            ORK.Combatants.baseAttack[0].ability.SetAsset(basicAttack);
            ORK.Combatants.baseAttack[0].level = 1;
            // G2 mirrors native damage into ORK health/death and observes the
            // resulting combatant lifecycle. It does not enter a separate ORK
            // arena battle, which would become a second action-resolution owner.
            ORK.Combatants.autoStartBattles.useRange = false;
            ORK.Combatants.autoStartBattles.useMoveDetection = false;

            ItemAsset rewardItem = FindOrCreate<ItemAsset>(G2OrkRewardInventoryAdapter.ItemAssetName);
            rewardItem.Settings.EditorName = G2OrkRewardInventoryAdapter.ItemAssetName;
            rewardItem.Settings.useableIn = UseableIn.None;
            rewardItem.Settings.consume = false;
            rewardItem.Settings.dropable = true;
            rewardItem.Settings.overrideInventoryAddType = true;
            rewardItem.Settings.inventoryAddType = InventoryAddType.Add;
            rewardItem.Settings.variableSettings.variableSave = true;
            rewardItem.Settings.variableSettings.variableUseWhenLoading = true;

            CombatantAsset hero = ConfigureCombatant(
                "G2 Mage Hero", heroPrefab, maxHealth, 260);
            CombatantAsset skeleton = ConfigureCombatant(
                "G2 Skeleton",
                RequireAsset<GameObject>(
                    "Assets/Synty/PolygonDungeon/Prefabs/Characters/SM_Chr_Skeleton_Soldier_01.prefab"),
                maxHealth, 100);
            CombatantAsset guardian = ConfigureCombatant(
                "G2 Rift Guardian",
                RequireAsset<GameObject>(
                    "Assets/Synty/PolygonDungeon/Prefabs/Characters/SM_Chr_Rock_Golem_01.prefab"),
                maxHealth, 340);

            CombatantGroupAsset playerGroup = FindOrCreate<CombatantGroupAsset>("G2 Player Group");
            playerGroup.Settings.name = "G2 Player Group";
            if (playerGroup.Settings.member == null || playerGroup.Settings.member.Length != 1)
            {
                playerGroup.Settings.member = new[] { new CombatantGroupMember() };
            }
            playerGroup.Settings.member[0].combatant.combatant.SetAsset(hero);
            playerGroup.Settings.member[0].combatant.useLevelZone = false;
            playerGroup.Settings.member[0].combatant.classUseLevelZone = false;

            ORK.GameSettings.playerGroup.faction.SetAsset(playerFaction);
            ORK.StartMenu.setStartGroup = true;
            if (ORK.StartMenu.startGroup == null)
            {
                ORK.StartMenu.startGroup = new AssetSelection<CombatantGroupAsset>();
            }
            ORK.StartMenu.startGroup.SetAsset(playerGroup);
            ORK.StartMenu.newGameScene = string.Empty;
            ORK.Factions.sympathy = new[]
            {
                new FactionSympathy
                {
                    sympathy = -100,
                },
            };
            ORK.Factions.sympathy[0].faction.SetAsset(playerFaction);
            ORK.Factions.sympathy[0].faction2.SetAsset(enemyFaction);

            SaveAllData();

            Debug.Log(
                "[D2DROID_G2_ORK_DATA] PASS " +
                $"Project={AssetDatabase.GetAssetPath(project)} " +
                $"Hero={hero.Settings.EditorName} Enemy={skeleton.Settings.EditorName} " +
                $"Guardian={guardian.Settings.EditorName} Status={health.Settings.EditorName} " +
                $"RewardItem={rewardItem.Settings.EditorName}");

            return new Result
            {
                Project = project,
                PlayerFaction = playerFaction,
                EnemyFaction = enemyFaction,
                MaxHealth = maxHealth,
                Health = health,
                BasicAttack = basicAttack,
                RewardItem = rewardItem,
                Hero = hero,
                Skeleton = skeleton,
                Guardian = guardian,
                PlayerGroup = playerGroup,
            };
        }

        private static CombatantAsset ConfigureCombatant(
            string name,
            GameObject prefab,
            StatusValueAsset maxHealth,
            int hitPoints)
        {
            CombatantAsset asset = FindOrCreate<CombatantAsset>(name);
            asset.Settings.prefab.prefab.SetAsset(prefab);
            asset.Settings.startLevel = 1;
            asset.Settings.startValue = new[]
            {
                new StartStatusValue
                {
                    startValue = hitPoints,
                    setIn = ValueSetter.Value,
                },
            };
            asset.Settings.startValue[0].status.SetAsset(maxHealth);
            return asset;
        }

        private static T FindOrCreate<T>(string editorName)
            where T : ScriptableObject, IMakinomGenericAsset
        {
            GenericAssetList<T> list = EditorDataHandler.Instance.GetAssets<T>();
            T asset = list.Assets.FirstOrDefault(
                candidate => candidate != null &&
                             string.Equals(candidate.EditorSettings.EditorName, editorName, StringComparison.Ordinal));
            if (asset == null)
            {
                asset = (T)list.Add();
            }
            asset.EditorSettings.EditorName = editorName;
            return asset;
        }

        private static GameObject CreateHeroPrefab()
        {
            GameObject basePrefab = RequireAsset<GameObject>(
                "Assets/Synty/PolygonFantasyHeroCharacters/Prefabs/FixedScale/ModularCharacter_01.prefab");

            GameObject instance = PrefabUtility.InstantiatePrefab(basePrefab) as GameObject;
            if (instance == null)
            {
                throw new InvalidOperationException("Could not instantiate the Synty modular hero prefab.");
            }

            try
            {
                instance.name = "G2_Mage_Hero";
                NavMeshAgent agent = instance.GetComponent<NavMeshAgent>();
                if (agent == null)
                {
                    agent = instance.AddComponent<NavMeshAgent>();
                }
                agent.radius = 0.35f;
                agent.height = 1.8f;
                agent.speed = 5.2f;
                agent.angularSpeed = 720f;
                agent.acceleration = 24f;

                MousePlayerController mouse = instance.GetComponent<MousePlayerController>();
                if (mouse == null)
                {
                    mouse = instance.AddComponent<MousePlayerController>();
                }
                mouse.settings.mouseMoveType = MouseControlMoveType.NavMeshAgent;
                mouse.settings.raycastDistance = 250f;
                mouse.settings.navMeshSampleDistance = 2.5f;
                mouse.settings.secureMove = true;
                mouse.settings.secureTime = 1f;

                if (instance.GetComponent<PlayerInput>() == null)
                {
                    instance.AddComponent<PlayerInput>();
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(instance, HeroPrefabPath);
                if (saved == null)
                {
                    throw new InvalidOperationException($"Could not save ORK hero prefab at {HeroPrefabPath}.");
                }
                return saved;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(instance);
            }
        }

        private static void SaveAllData()
        {
            bool encrypt = Maki.GameSettings.encryptData;
            DataFile.SaveFormatType format = Maki.GameSettings.dataSaveFormat;
            string saveTime = DateTime.UtcNow.ToString("O");
            var dataFiles = new Dictionary<IMakinomGenericAsset, DataFile>();
            var changes = new List<string>();
            EditorDataHandler.Instance.GetFileDifferences(encrypt, format, ref changes, ref dataFiles);
            EditorDataHandler.Instance.SaveChanges(
                encrypt, format, MakinomAssetHelper.DATA_PATH, false, saveTime, dataFiles);

            // ORK's editor tabs explicitly register generic assets with their runtime
            // settings collections. Creating the individual assets through the editor
            // data handler is not enough: without these SetAssets calls ORK starts with
            // empty difficulty/status/combatant lookups in a player or PlayMode run.
            ORK.Factions.SetAssets(GetUniqueAssets<FactionAsset>());
            ORK.Difficulties.SetAssets(GetUniqueAssets<DifficultyAsset>());
            ORK.StatusValues.SetAssets(GetUniqueAssets<StatusValueAsset>());
            ORK.Abilities.SetAssets(GetUniqueAssets<AbilityAsset>());
            ORK.Items.SetAssets(GetUniqueAssets<ItemAsset>());
            ORK.Combatants.SetAssets(GetUniqueAssets<CombatantAsset>());

            var projectFiles = new Dictionary<string, DataFile>();
            Maki.Data.GetFileDifferences(Maki.Data.ProjectAsset, encrypt, format, projectFiles);
            MakinomAssetHelper.SaveProjectAsset(projectFiles, encrypt, false, saveTime);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static List<T> GetUniqueAssets<T>()
            where T : ScriptableObject, IMakinomGenericAsset
        {
            return EditorDataHandler.Instance.GetAssets<T>().Assets
                .Where(asset => asset != null)
                .GroupBy(asset => AssetDatabase.GetAssetPath(asset), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();
        }

        internal static T RequireAsset<T>(string path) where T : UnityEngine.Object
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                throw new InvalidOperationException($"Required asset is missing: {path}");
            }
            return asset;
        }

        internal static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
