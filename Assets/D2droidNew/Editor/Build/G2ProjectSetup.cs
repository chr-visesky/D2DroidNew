using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using D2droidNew.Rift;
using D2droidNew.Integration;
using DungeonArchitect;
using DungeonArchitect.Builders.Grid;
using DungeonArchitect.Graphs;
using GamingIsLove.ORKFramework.Components;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.AI;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace D2droidNew.Editor.Build
{
    public static class G2ProjectSetup
    {
        public const string CampScenePath = "Assets/D2droidNew/Scenes/G2RogueCamp.unity";
        public const string RiftScenePath = "Assets/D2droidNew/Scenes/G2Rift.unity";
        public const string ThemePath = "Assets/D2droidNew/G2/Themes/G2_DungeonRealms_Grid.asset";
        public const string CampGrassMaterialPath = "Assets/D2droidNew/G2/Materials/G2_Camp_Grass.mat";
        public const string CampDirtMaterialPath = "Assets/D2droidNew/G2/Materials/G2_Camp_Dirt.mat";
        public const string CampVolumeProfilePath = "Assets/D2droidNew/G2/Profiles/G2_Camp_Daylight.asset";

        private const string FantasyKingdom = "Assets/Synty/PolygonFantasyKingdom/Prefabs/";
        private const string DungeonRealms = "Assets/Synty/PolygonDungeonRealms/Prefabs/";

        [MenuItem("D2droidNew/G2/Configure Playable G2")]
        public static void Configure()
        {
            throw new BuildFailedException(
                "The legacy G2 setup is disabled because it hand-places Hub assets and manually offsets Dungeon Architect floors. " +
                "Use the Gaia -> GeNa Map Builder -> controlled GeNa presets Hub pipeline and Dungeon Architect SnapGridFlow route instead.");
        }

        // Retained only as migration evidence while the component-owned scenes are rebuilt.  There is
        // deliberately no menu or command-line entry point to this direct-placement implementation.
        private static void ConfigureLegacyDirectPlacement()
        {
            G2ComponentSetup.VerifyProductionComponents();
            G2OrkProjectSetup.Result ork = G2OrkProjectSetup.Configure();
            Graph theme = CreateDungeonTheme();

            CreateCampScene(ork);
            CreateRiftScene(ork, theme);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(CampScenePath, true),
                new EditorBuildSettingsScene(RiftScenePath, true),
            };

            PlayerSettings.companyName = "D2droidNew";
            PlayerSettings.productName = "D2droidNew G2";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "org.d2droidnew.g2");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                $"[D2DROID_G2_CONFIGURE] PASS Camp={CampScenePath} Rift={RiftScenePath} " +
                $"Theme={ThemePath} BuildScenes=2");
        }

        private static void CreateCampScene(G2OrkProjectSetup.Result ork)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneCamera camera = CreateCameraAndLighting("Camp", new Color(0.56f, 0.63f, 0.70f));
            CreateGameStarter(ork);

            GameObject campRoot = new GameObject("G2_ROGUE_ENCAMPMENT_SYNTY");
            GameObject terrainRoot = Child(campRoot, "[ZONE] Camp Ground");
            BuildCampTerrain(scene, terrainRoot.transform);

            GameObject boundary = Child(campRoot, "[ZONE] Palisade Boundary");
            BuildCampBoundary(scene, boundary.transform);

            GameObject central = Child(campRoot, "[ZONE] Central Fire and Meeting");
            GameObject centralFire = PlacePrefab(scene, central.transform,
                FantasyKingdom + "Props/SM_Prop_FirePit_01.prefab",
                Vector3.zero, Quaternion.identity, "[ANCHOR] Central Fire");
            centralFire.transform.localScale = Vector3.one * 2.55f;
            string fireFxPath = G2AssetAdmissionPipeline.ResolveAdmittedPrefabVariants(new[]
                { FantasyKingdom + "FX/FX_Fire_01.prefab" }).Single();
            GameObject fireFx = PlacePrefab(scene, central.transform,
                fireFxPath,
                new Vector3(0f, 0.35f, 0f), Quaternion.identity, "Central Fire FX");
            fireFx.transform.localScale = Vector3.one * 1.65f;
            foreach (Collider collider in fireFx.GetComponentsInChildren<Collider>(true))
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
            CreatePointLight(central.transform, "Central Fire Light", new Vector3(0f, 1.55f, 0f),
                new Color(1f, 0.42f, 0.12f), 5.2f, 10f);
            PlacePrefab(scene, central.transform,
                FantasyKingdom + "Props/Furniture/SM_Prop_Bench_Seat_01.prefab",
                new Vector3(0f, 0f, -3.1f), Quaternion.identity, "Fire Bench South");
            PlacePrefab(scene, central.transform,
                FantasyKingdom + "Props/Furniture/SM_Prop_Bench_Seat_01.prefab",
                new Vector3(0f, 0f, 3.1f), Quaternion.Euler(0f, 180f, 0f), "Fire Bench North");
            PlacePrefab(scene, central.transform,
                FantasyKingdom + "Props/SM_Prop_Log_01.prefab",
                new Vector3(-3.1f, 0f, 0f), Quaternion.Euler(0f, 90f, 0f), "Fire Log West");
            PlacePrefab(scene, central.transform,
                FantasyKingdom + "Props/Furniture/SM_Prop_Camp_Chair_01.prefab",
                new Vector3(3.1f, 0f, 0.35f), Quaternion.Euler(0f, -90f, 0f), "Fire Chair East");

            GameObject spawnZone = Child(campRoot, "[ZONE] Spawn and Stash");
            Transform heroSpawn = Child(spawnZone, "[ANCHOR] Player Spawn").transform;
            heroSpawn.position = new Vector3(0f, 0.2f, 9f);
            PlacePrefab(scene, spawnZone.transform,
                FantasyKingdom + "Buildings/SM_Bld_Tent_Square_01.prefab",
                new Vector3(0f, 0f, 13.2f), Quaternion.Euler(0f, 180f, 0f), "Stash Tent");
            PlacePrefab(scene, spawnZone.transform,
                FantasyKingdom + "Props/SM_Prop_Rug_03.prefab",
                new Vector3(0f, 0.04f, 10.8f), Quaternion.identity, "Stash Rug");
            PlacePrefab(scene, spawnZone.transform,
                FantasyKingdom + "Props/Furniture/SM_Prop_Chest_01.prefab",
                new Vector3(1.4f, 0f, 12f), Quaternion.Euler(0f, -20f, 0f), "[STASH] Shared Chest");
            PlacePrefab(scene, spawnZone.transform,
                FantasyKingdom + "Props/SM_Prop_Barrel_Stack_01.prefab",
                new Vector3(-1.9f, 0f, 12.5f), Quaternion.Euler(0f, 22f, 0f), "Stash Supplies");

            GameObject healer = Child(campRoot, "[ZONE] Akara Healer East");
            PlacePrefab(scene, healer.transform,
                FantasyKingdom + "Buildings/SM_Bld_Tent_Round_01.prefab",
                new Vector3(11f, 0f, -6.5f), Quaternion.Euler(0f, -120f, 0f), "Akara Tent");
            PlacePrefab(scene, healer.transform,
                FantasyKingdom + "Characters/SM_Chr_Mage_01.prefab",
                new Vector3(8.2f, 0.1f, -5.2f), Quaternion.Euler(0f, 240f, 0f), "[NPC] Akara Healer");
            PlacePrefab(scene, healer.transform,
                FantasyKingdom + "Props/SM_Prop_Rug_02_Round_01.prefab",
                new Vector3(8.8f, 0.04f, -7f), Quaternion.Euler(0f, 15f, 0f), "Akara Ritual Rug");
            PlacePrefab(scene, healer.transform,
                FantasyKingdom + "Props/Furniture/SM_Prop_Table_Wood_06.prefab",
                new Vector3(9.2f, 0f, -8.8f), Quaternion.Euler(0f, -20f, 0f), "Akara Alchemy Table");
            PlacePrefab(scene, healer.transform,
                FantasyKingdom + "Props/SM_Prop_Torch_02.prefab",
                new Vector3(7.6f, 0f, -8.5f), Quaternion.identity, "Akara Lantern");

            GameObject smith = Child(campRoot, "[ZONE] Charsi Smith Northeast");
            PlacePrefab(scene, smith.transform,
                FantasyKingdom + "Buildings/SM_Bld_Tent_Open_02.prefab",
                new Vector3(8.5f, 0f, 6f), Quaternion.Euler(0f, -90f, 0f), "Charsi Smithy");
            PlacePrefab(scene, smith.transform,
                FantasyKingdom + "Characters/SM_Chr_Blacksmith_Female_01.prefab",
                new Vector3(7.8f, 0.1f, 5.6f), Quaternion.Euler(0f, 90f, 0f), "[NPC] Charsi Smith");
            PlacePrefab(scene, smith.transform,
                FantasyKingdom + "Props/SM_Prop_Anvil_01.prefab",
                new Vector3(7.7f, 0f, 7.4f), Quaternion.Euler(0f, 25f, 0f), "Smith Anvil");
            PlacePrefab(scene, smith.transform,
                FantasyKingdom + "Props/SM_Prop_Forge_01.prefab",
                new Vector3(9.5f, 0f, 7.2f), Quaternion.Euler(0f, -90f, 0f), "Smith Forge");
            PlacePrefab(scene, smith.transform,
                FantasyKingdom + "Props/SM_Prop_Workbench_Forge_01_Preset.prefab",
                new Vector3(9.8f, 0f, 4.8f), Quaternion.Euler(0f, 180f, 0f), "Smith Workbench");
            PlacePrefab(scene, smith.transform,
                FantasyKingdom + "Props/SM_Prop_Wood_Pile_01.prefab",
                new Vector3(11.2f, 0f, 5f), Quaternion.Euler(0f, -45f, 0f), "Smith Firewood");
            PlacePrefab(scene, smith.transform,
                FantasyKingdom + "Props/SM_Prop_Barrel_Arrows_01.prefab",
                new Vector3(7.5f, 0f, 4.3f), Quaternion.Euler(0f, 20f, 0f), "Smith Weapon Stock");
            CreatePointLight(smith.transform, "Smith Forge Glow", new Vector3(9.5f, 1.2f, 7.2f),
                new Color(1f, 0.32f, 0.08f), 3.2f, 7f);

            GameObject trader = Child(campRoot, "[ZONE] Gheed Trader Northwest");
            PlacePrefab(scene, trader.transform,
                FantasyKingdom + "Props/SM_Prop_Market_Stall_01.prefab",
                new Vector3(-10.5f, 0f, 7f), Quaternion.Euler(0f, 90f, 0f), "Gheed Market");
            PlacePrefab(scene, trader.transform,
                FantasyKingdom + "Characters/SM_Chr_Merchant_01.prefab",
                new Vector3(-8.5f, 0.1f, 6.7f), Quaternion.Euler(0f, -90f, 0f), "[NPC] Gheed Trader");
            PlacePrefab(scene, trader.transform,
                FantasyKingdom + "Props/SM_Prop_Crate_Stack_02.prefab",
                new Vector3(-11.6f, 0f, 4.4f), Quaternion.Euler(0f, 25f, 0f), "Gheed Crates");
            PlacePrefab(scene, trader.transform,
                FantasyKingdom + "Props/SM_Prop_Barrel_Stack_02.prefab",
                new Vector3(-11.8f, 0f, 7.6f), Quaternion.Euler(0f, -20f, 0f), "Gheed Barrels");
            PlacePrefab(scene, trader.transform,
                FantasyKingdom + "Vehicles/SM_Veh_TraderWagon_01.prefab",
                new Vector3(-14.2f, 0f, 9.8f), Quaternion.Euler(0f, 35f, 0f), "Gheed Trader Wagon");
            PlacePrefab(scene, trader.transform,
                FantasyKingdom + "Props/SM_Prop_Rug_06.prefab",
                new Vector3(-8.7f, 0.04f, 8.4f), Quaternion.Euler(0f, 90f, 0f), "Gheed Display Rug");
            PlacePrefab(scene, trader.transform,
                FantasyKingdom + "Props/SM_Prop_Table_Barrel_01.prefab",
                new Vector3(-8f, 0f, 9.3f), Quaternion.Euler(0f, 40f, 0f), "Gheed Side Table");

            GameObject command = Child(campRoot, "[ZONE] Kashya and Warriv Command");
            PlaceScaledPrefab(scene, command.transform,
                FantasyKingdom + "Buildings/SM_Bld_Tent_Large_01.prefab",
                new Vector3(-8.5f, 0f, -6.2f), Quaternion.Euler(0f, 35f, 0f), 0.72f, "Kashya Command Tent");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Characters/SM_Chr_Soldier_Female_01.prefab",
                new Vector3(-3f, 0.1f, -2f), Quaternion.Euler(0f, 210f, 0f), "[NPC] Kashya Captain");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Characters/SM_Chr_Merchant_01.prefab",
                new Vector3(-10.5f, 0.1f, -10.7f), Quaternion.Euler(0f, 35f, 0f), "[NPC] Warriv Caravan");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Characters/SM_Chr_Soldier_Female_01.prefab",
                new Vector3(-6f, 0.1f, -3.2f), Quaternion.Euler(0f, 120f, 0f), "[NPC] Rogue Guard");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Props/SM_Prop_Well_01.prefab",
                new Vector3(-7f, 0f, 0.5f), Quaternion.identity, "Camp Well");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Props/BattleGround/SM_Prop_Dummy_Archery_01.prefab",
                new Vector3(-10f, 0f, -3f), Quaternion.Euler(0f, 65f, 0f), "Training Dummy");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Props/BattleGround/SM_Prop_Camp_Weapon_Rack_01.prefab",
                new Vector3(-8.5f, 0f, -4.5f), Quaternion.Euler(0f, 30f, 0f), "Training Weapons");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Vehicles/SM_Veh_Cart_04.prefab",
                new Vector3(-13.2f, 0f, -11.8f), Quaternion.Euler(0f, 35f, 0f), "Warriv Cart");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Props/Banners/SM_Prop_Banner_01.prefab",
                new Vector3(-5.8f, 0f, -7.8f), Quaternion.Euler(0f, 35f, 0f), "Rogue Banner");
            PlacePrefab(scene, command.transform,
                FantasyKingdom + "Props/Furniture/SM_Prop_Table_Wood_03.prefab",
                new Vector3(-7.5f, 0f, -7.3f), Quaternion.Euler(0f, 35f, 0f), "Command Table");

            GameObject obeliskZone = Child(campRoot, "[ZONE] Rift Obelisk Northeast");
            GameObject obelisk = PlacePrefab(scene, obeliskZone.transform,
                DungeonRealms + "Environments/SM_Env_Rock_Obelisk_01.prefab",
                new Vector3(12f, 0f, 10f), Quaternion.identity, "[INTERACT] Standard Rift Obelisk");
            obelisk.transform.localScale = Vector3.one * 1.35f;
            GameObject obeliskGlow = PlacePrefab(scene, obeliskZone.transform,
                DungeonRealms + "Environments/SM_Env_Obelisk_Glow_01.prefab",
                new Vector3(12f, 0.04f, 10f), Quaternion.identity, "Rift Obelisk Glow");
            obeliskGlow.transform.localScale = Vector3.one * 1.15f;
            PlaceScaledPrefab(scene, obeliskZone.transform,
                FantasyKingdom + "Environments/SM_Env_Rock_Chunk_01.prefab",
                new Vector3(14.8f, 0f, 11.3f), Quaternion.Euler(0f, 40f, 0f), 0.62f, "Obelisk Rock East");
            PlaceScaledPrefab(scene, obeliskZone.transform,
                FantasyKingdom + "Environments/SM_Env_Rock_03.prefab",
                new Vector3(10.2f, 0f, 12.1f), Quaternion.Euler(0f, 18f, 0f), 0.72f, "Obelisk Rock North");
            PlaceScaledPrefab(scene, obeliskZone.transform,
                DungeonRealms + "Props/SM_Prop_Crystal_Rock_B_01.prefab",
                new Vector3(14.2f, 0f, 8.7f), Quaternion.Euler(0f, -25f, 0f), 0.58f, "Rift Crystal Accent");
            CreatePointLight(obeliskZone.transform, "Rift Obelisk Light", new Vector3(12f, 2.6f, 10f),
                new Color(0.18f, 0.48f, 1f), 4.5f, 9f);
            AddPresentationComponents(obelisk);

            GameObject southWestGate = Child(campRoot, "[ZONE] Southwest Wilderness Gate");
            southWestGate.transform.position = new Vector3(-12f, 0f, -12f);
            PlacePrefab(scene, southWestGate.transform,
                FantasyKingdom + "Props/SM_Prop_Fence_Gate_01.prefab",
                new Vector3(-12f, 0f, -18f), Quaternion.identity, "[EXIT] Southwest Gate");
            PlacePrefab(scene, southWestGate.transform,
                FantasyKingdom + "Props/SM_Prop_Torch_03.prefab",
                new Vector3(-14.4f, 0f, -17.4f), Quaternion.identity, "Gate Torch West");
            PlacePrefab(scene, southWestGate.transform,
                FantasyKingdom + "Props/SM_Prop_Torch_03.prefab",
                new Vector3(-9.6f, 0f, -17.4f), Quaternion.identity, "Gate Torch East");

            BuildCampPathsAndDressing(scene, campRoot.transform);

            NavMeshSurface navSurface = campRoot.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            G2OrkCombatBridge combat = CreateCombatBridge(campRoot.transform, ork, heroSpawn);
            G2CampController controller = campRoot.AddComponent<G2CampController>();

            Canvas canvas = CreateCanvas("Camp HUD");
            Text hint = CreateText(canvas.transform, "Camp Hint", "罗格营地", new Vector2(0f, 360f), new Vector2(760f, 80f), 28);
            Button enter = CreateButton(canvas.transform, "Enter Standard Rift", "进入标准秘境", new Vector2(0f, -350f), new Vector2(360f, 76f));

            SetReference(controller, "obelisk", obelisk.transform);
            SetReference(controller, "playerAnchor", heroSpawn);
            SetReference(controller, "enterRiftButton", enter);
            SetReference(controller, "hintText", hint);
            SetReference(controller, "feedbackHost", obelisk);
            SetReference(controller, "navMeshSurface", navSurface);
            SetReference(controller, "combat", combat);

            CreateCameraBinder(campRoot.transform, camera.VirtualCamera, combat);
            EditorSceneManager.SaveScene(scene, CampScenePath);
        }

        private static void CreateRiftScene(G2OrkProjectSetup.Result ork, Graph theme)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneCamera camera = CreateCameraAndLighting("Rift", new Color(0.13f, 0.12f, 0.19f));
            CreateGameStarter(ork);

            GameObject root = new GameObject("G2_STANDARD_RIFT");
            Dungeon[] dungeons = new Dungeon[RiftRunState.RequiredFloorCount];
            GridDungeonModel[] models = new GridDungeonModel[RiftRunState.RequiredFloorCount];
            GridDungeonConfig[] configs = new GridDungeonConfig[RiftRunState.RequiredFloorCount];
            GameObject dungeonPrefab = G2OrkProjectSetup.RequireAsset<GameObject>(
                "Assets/CodeRespawn/DungeonArchitect/Prefabs/DungeonGrid.prefab");

            for (int i = 0; i < RiftRunState.RequiredFloorCount; i++)
            {
                GameObject floor = PrefabUtility.InstantiatePrefab(dungeonPrefab, scene) as GameObject;
                if (floor == null) throw new InvalidOperationException("Could not instantiate Dungeon Architect Grid prefab.");
                floor.name = $"[DA] Continuous Floor {i + 1}";
                floor.transform.SetParent(root.transform, false);
                floor.transform.position = new Vector3(0f, i * 12f, 0f);
                dungeons[i] = floor.GetComponent<Dungeon>();
                models[i] = floor.GetComponent<GridDungeonModel>();
                configs[i] = floor.GetComponent<GridDungeonConfig>();
                dungeons[i].dungeonThemes = new List<Graph> { theme };
                configs[i].GridCellSize = new Vector3(4f, 3f, 4f);
                configs[i].NumCells = 28;
                configs[i].MinCellSize = 2;
                configs[i].MaxCellSize = 4;
                configs[i].RoomAreaThreshold = 7;
                configs[i].CorridorWidth = 1;
                configs[i].InitialRoomRadius = 10f;
                configs[i].WallLayoutType = GridDungeonWallType.WallsAsEdges;
            }

            Transform heroSpawn = Child(root, "[ANCHOR] Rift Hero Spawn").transform;
            heroSpawn.position = new Vector3(0f, 0.2f, 0f);
            NavMeshSurface navSurface = root.AddComponent<NavMeshSurface>();
            navSurface.collectObjects = CollectObjects.All;
            navSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            G2OrkCombatBridge combat = CreateCombatBridge(root.transform, ork, heroSpawn);
            G2RiftController controller = root.AddComponent<G2RiftController>();

            GameObject rewardCache = PlacePrefab(scene, root.transform,
                FantasyKingdom + "Props/Furniture/SM_Prop_Chest_01.prefab",
                new Vector3(0f, 12.2f, 7f), Quaternion.identity, "[REWARD] Rift Cache");
            rewardCache.SetActive(false);
            AddPresentationComponents(rewardCache);

            Canvas canvas = CreateCanvas("Rift HUD");
            Text status = CreateText(canvas.transform, "Rift Status", "标准秘境", new Vector2(0f, 365f), new Vector2(800f, 100f), 26);
            Slider progress = CreateSlider(canvas.transform, "Rift Progress", new Vector2(0f, 305f), new Vector2(700f, 34f));
            Button attack = CreateButton(canvas.transform, "Attack", "攻击", new Vector2(360f, -315f), new Vector2(180f, 88f));
            Button nextFloor = CreateButton(canvas.transform, "Next Floor", "进入第 2 层", new Vector2(0f, -315f), new Vector2(260f, 76f));
            Button reward = CreateButton(canvas.transform, "Open Reward", "开启奖励宝箱", new Vector2(0f, -315f), new Vector2(300f, 76f));
            Button returnButton = CreateButton(canvas.transform, "Return Camp", "返回罗格营地", new Vector2(0f, -315f), new Vector2(300f, 76f));
            nextFloor.gameObject.SetActive(false);
            reward.gameObject.SetActive(false);
            returnButton.gameObject.SetActive(false);

            SetArray(controller, "floorDungeons", dungeons);
            SetArray(controller, "floorModels", models);
            SetArray(controller, "floorConfigs", configs);
            SetReference(controller, "navMeshSurface", navSurface);
            SetReference(controller, "combat", combat);
            SetReference(controller, "progressBar", progress);
            SetReference(controller, "statusText", status);
            SetReference(controller, "attackButton", attack);
            SetReference(controller, "nextFloorButton", nextFloor);
            SetReference(controller, "rewardButton", reward);
            SetReference(controller, "returnButton", returnButton);
            SetReference(controller, "rewardCache", rewardCache);
            SetReference(controller, "feedbackHost", rewardCache);

            CreateCameraBinder(root.transform, camera.VirtualCamera, combat);
            EditorSceneManager.SaveScene(scene, RiftScenePath);
        }

        private static Graph CreateDungeonTheme()
        {
            G2OrkProjectSetup.EnsureFolder("Assets/D2droidNew/G2/Themes");
            Graph existing = AssetDatabase.LoadAssetAtPath<Graph>(ThemePath);
            if (existing != null)
            {
                bool changed = false;
                if (!existing.Nodes.OfType<MarkerNode>().Any(
                        marker => marker.MarkerName == GridDungeonMarkerNames.Light))
                {
                    AddThemeEntry(existing, GridDungeonMarkerNames.Light,
                        DungeonRealms + "Props/SM_Prop_Dwarf_Torch_01.prefab", 8);
                    changed = true;
                }
                changed |= EnsureThemeDecor(existing,
                    DungeonRealms + "Props/SM_Prop_Barrel_Stack_01.prefab", 9);
                changed |= EnsureThemeDecor(existing,
                    DungeonRealms + "Props/SM_Prop_Crate_Stack_01.prefab", 10);
                changed |= EnsureThemeDecor(existing,
                    DungeonRealms + "Props/SM_Prop_Dwarf_Brazier_01.prefab", 11);
                changed |= EnsureThemeDecor(existing,
                    DungeonRealms + "Props/SM_Prop_Dwarf_Table_Small_01.prefab", 12);
                if (changed)
                {
                    EditorUtility.SetDirty(existing);
                    AssetDatabase.SaveAssets();
                }
                return existing;
            }

            Graph graph = ScriptableObject.CreateInstance<Graph>();
            graph.name = "G2_DungeonRealms_Grid";
            AssetDatabase.CreateAsset(graph, ThemePath);

            AddThemeEntry(graph, GridDungeonMarkerNames.Ground,
                DungeonRealms + "Environments/SM_Env_Dwarf_Floor_01.prefab", 0);
            AddThemeEntry(graph, GridDungeonMarkerNames.Wall,
                DungeonRealms + "Environments/SM_Env_Dwarf_Wall_01.prefab", 1);
            AddThemeEntry(graph, GridDungeonMarkerNames.WallSeparator,
                DungeonRealms + "Environments/SM_Env_Dwarf_Wall_01.prefab", 2);
            AddThemeEntry(graph, GridDungeonMarkerNames.WallHalf,
                DungeonRealms + "Environments/SM_Env_Dwarf_Wall_Half_01.prefab", 3);
            AddThemeEntry(graph, GridDungeonMarkerNames.WallHalfSeparator,
                DungeonRealms + "Environments/SM_Env_Dwarf_Wall_Half_01.prefab", 4);
            AddThemeEntry(graph, GridDungeonMarkerNames.Door,
                DungeonRealms + "Environments/SM_Env_Dwarf_Wall_DoorFrame_Single_01.prefab", 5);
            AddThemeEntry(graph, GridDungeonMarkerNames.Stair,
                DungeonRealms + "Environments/SM_Env_Dwarf_Stairs_01.prefab", 6);
            AddThemeEntry(graph, GridDungeonMarkerNames.Stair2X,
                DungeonRealms + "Environments/SM_Env_Dwarf_Stairs_01.prefab", 7);
            AddThemeEntry(graph, GridDungeonMarkerNames.Light,
                DungeonRealms + "Props/SM_Prop_Dwarf_Torch_01.prefab", 8);
            AddThemeDecor(graph, DungeonRealms + "Props/SM_Prop_Barrel_Stack_01.prefab", 9);
            AddThemeDecor(graph, DungeonRealms + "Props/SM_Prop_Crate_Stack_01.prefab", 10);
            AddThemeDecor(graph, DungeonRealms + "Props/SM_Prop_Dwarf_Brazier_01.prefab", 11);
            AddThemeDecor(graph, DungeonRealms + "Props/SM_Prop_Dwarf_Table_Small_01.prefab", 12);

            EditorUtility.SetDirty(graph);
            AssetDatabase.SaveAssets();
            return graph;
        }

        private static void AddThemeEntry(Graph graph, string markerName, string prefabPath, int row)
        {
            AddThemeEntry(graph, markerName, prefabPath, row, null, null, true);
        }

        private static bool EnsureThemeDecor(Graph graph, string prefabPath, int row)
        {
            GameObjectNode existing = graph.Nodes.OfType<GameObjectNode>().FirstOrDefault(
                node => node.Template != null && AssetDatabase.GetAssetPath(node.Template) == prefabPath);
            if (existing != null)
            {
                bool changed = false;
                MarkerNode marker = graph.Nodes.OfType<MarkerNode>().FirstOrDefault(
                    candidate => graph.Links.Any(link =>
                        link.Output == candidate.OutputPin && link.Input == existing.InputPin));
                if (marker != null && marker.MarkerName != GridDungeonMarkerNames.Ground)
                {
                    marker.MarkerName = GridDungeonMarkerNames.Ground;
                    EditorUtility.SetDirty(marker);
                    changed = true;
                }
                string selector = typeof(G2DungeonDecorSelector).AssemblyQualifiedName;
                string transform = typeof(G2DungeonDecorTransform).AssemblyQualifiedName;
                if (!existing.selectionRuleEnabled || existing.selectionRuleClassName != selector ||
                    !existing.transformRuleEnabled || existing.transformRuleClassName != transform)
                {
                    existing.selectionRuleEnabled = true;
                    existing.selectionRuleClassName = selector;
                    existing.transformRuleEnabled = true;
                    existing.transformRuleClassName = transform;
                    existing.affectsNavigation = false;
                    EditorUtility.SetDirty(existing);
                    changed = true;
                }
                return changed;
            }
            AddThemeDecor(graph, prefabPath, row);
            return true;
        }

        private static void AddThemeDecor(Graph graph, string prefabPath, int row)
        {
            AddThemeEntry(
                graph,
                GridDungeonMarkerNames.Ground,
                prefabPath,
                row,
                typeof(G2DungeonDecorSelector),
                typeof(G2DungeonDecorTransform),
                false);
        }

        private static void AddThemeEntry(
            Graph graph,
            string markerName,
            string prefabPath,
            int row,
            Type selectorRule,
            Type transformRule,
            bool affectsNavigation)
        {
            MarkerNode marker = ScriptableObject.CreateInstance<MarkerNode>();
            marker.Initialize(Guid.NewGuid().ToString("N"), graph);
            marker.MarkerName = markerName;
            marker.Position = new Vector2(0f, row * 180f);
            graph.Nodes.Add(marker);

            GameObjectNode visual = ScriptableObject.CreateInstance<GameObjectNode>();
            visual.Initialize(Guid.NewGuid().ToString("N"), graph);
            visual.Template = G2OrkProjectSetup.RequireAsset<GameObject>(prefabPath);
            visual.offset = Matrix4x4.identity;
            visual.IsStatic = true;
            visual.affectsNavigation = affectsNavigation;
            if (selectorRule != null)
            {
                visual.selectionRuleEnabled = true;
                visual.selectionRuleClassName = selectorRule.AssemblyQualifiedName;
            }
            if (transformRule != null)
            {
                visual.transformRuleEnabled = true;
                visual.transformRuleClassName = transformRule.AssemblyQualifiedName;
            }
            visual.Position = new Vector2(260f, row * 180f);
            graph.Nodes.Add(visual);

            GraphLink link = ScriptableObject.CreateInstance<GraphLink>();
            link.Id = graph.IndexCounter.GetNext();
            link.Graph = graph;
            link.Output = marker.OutputPin;
            link.Input = visual.InputPin;
            graph.Links.Add(link);

            AddNodeToAsset(graph, marker);
            AddNodeToAsset(graph, visual);
            AssetDatabase.AddObjectToAsset(link, graph);
        }

        private static void AddNodeToAsset(Graph graph, GraphNode node)
        {
            AssetDatabase.AddObjectToAsset(node, graph);
            foreach (GraphPin pin in node.InputPins.Concat(node.OutputPins))
            {
                AssetDatabase.AddObjectToAsset(pin, graph);
            }
        }

        private static void BuildCampBoundary(Scene scene, Transform parent)
        {
            string fencePath = FantasyKingdom + "Props/SM_Prop_Fence_04.prefab";
            const float fenceSpacing = 2.25f;
            for (int i = -8; i <= 8; i++)
            {
                float offset = i * fenceSpacing;
                PlacePrefab(scene, parent, fencePath, new Vector3(offset, 0f, 18f), Quaternion.identity, $"North Fence {i}");
                if (i != -6 && i != -5)
                {
                    PlacePrefab(scene, parent, fencePath, new Vector3(offset, 0f, -18f), Quaternion.identity, $"South Fence {i}");
                }
                PlacePrefab(scene, parent, fencePath, new Vector3(18f, 0f, offset), Quaternion.Euler(0f, 90f, 0f), $"East Fence {i}");
                PlacePrefab(scene, parent, fencePath, new Vector3(-18f, 0f, offset), Quaternion.Euler(0f, 90f, 0f), $"West Fence {i}");
            }

            PlaceScaledPrefab(scene, parent,
                FantasyKingdom + "Buildings/SM_Bld_Wooden_Tower_01.prefab",
                new Vector3(-14.5f, 0f, 16.5f), Quaternion.Euler(0f, 90f, 0f), 0.72f, "Northwest Watch Tower");
            PlaceScaledPrefab(scene, parent,
                FantasyKingdom + "Buildings/SM_Bld_Wooden_Tower_01.prefab",
                new Vector3(14.5f, 0f, 16.5f), Quaternion.Euler(0f, -90f, 0f), 0.72f, "Northeast Watch Tower");
            PlacePrefab(scene, parent,
                FantasyKingdom + "Props/Banners/SM_Prop_Battle_Banner_01.prefab",
                new Vector3(-13f, 0f, 16.2f), Quaternion.identity, "Northwest Rogue Standard");
            PlacePrefab(scene, parent,
                FantasyKingdom + "Props/Banners/SM_Prop_Battle_Banner_02.prefab",
                new Vector3(13f, 0f, 16.2f), Quaternion.identity, "Northeast Rogue Standard");

            Vector3[] treePositions =
            {
                new Vector3(-22f, 0f, 17f), new Vector3(-23f, 0f, 8f),
                new Vector3(-22f, 0f, -3f), new Vector3(-20f, 0f, -15f),
                new Vector3(-4f, 0f, 22f), new Vector3(5f, 0f, 23f),
                new Vector3(22f, 0f, 16f), new Vector3(23f, 0f, 5f),
                new Vector3(22f, 0f, -7f), new Vector3(18f, 0f, -18f),
                new Vector3(5f, 0f, -22f), new Vector3(-3f, 0f, -23f),
            };
            for (int i = 0; i < treePositions.Length; i++)
            {
                string tree = i % 3 == 0
                    ? FantasyKingdom + "Environments/SM_Env_Tree_Large_01.prefab"
                    : FantasyKingdom + $"Environments/SM_Env_Tree_Round_{(i % 4) + 1:00}.prefab";
                PlaceScaledPrefab(scene, parent, tree, treePositions[i],
                    Quaternion.Euler(0f, (i * 47f) % 360f, 0f), 0.72f + (i % 4) * 0.08f, $"Forest Tree {i + 1}");
            }

            Vector3[] edgeRocks =
            {
                new Vector3(-20f, 0f, 13f), new Vector3(-20f, 0f, -10f),
                new Vector3(-8f, 0f, 20f), new Vector3(9f, 0f, 20f),
                new Vector3(20f, 0f, 11f), new Vector3(20f, 0f, -13f),
                new Vector3(12f, 0f, -20f), new Vector3(-5f, 0f, -20f),
            };
            for (int i = 0; i < edgeRocks.Length; i++)
            {
                PlaceScaledPrefab(scene, parent,
                    FantasyKingdom + $"Environments/SM_Env_Rock_{(i % 4) + 1:00}.prefab",
                    edgeRocks[i], Quaternion.Euler(0f, i * 41f, 0f), 1.15f + (i % 3) * 0.18f, $"Boundary Rock {i + 1}");
            }
        }

        internal static G2OrkCombatBridge CreateCombatBridge(
            Transform parent,
            G2OrkProjectSetup.Result ork,
            Transform heroSpawn)
        {
            GameObject host = Child(parent.gameObject, "[ORK] Combat Runtime");
            G2OrkCombatBridge combat = host.AddComponent<G2OrkCombatBridge>();
            SetReference(combat, "enemyFaction", ork.EnemyFaction);
            SetReference(combat, "normalEnemy", ork.Skeleton);
            SetReference(combat, "guardianEnemy", ork.Guardian);
            SetReference(combat, "healthStatus", ork.Health);
            SetReference(combat, "heroSpawn", heroSpawn);
            return combat;
        }

        internal static void CreateGameStarter(G2OrkProjectSetup.Result ork)
        {
            GameObject host = new GameObject("[ORK] ORK Framework 3 Game Starter");
            ORKGameStarter starter = host.AddComponent<ORKGameStarter>();
            starter.project = ork.Project;
            starter.startGame = false;
            starter.callStartMenu = false;
            starter.loadStartMenuScene = false;
            host.AddComponent<G2OrkRuntimeBootstrap>();
        }

        private static void BuildCampTerrain(Scene scene, Transform parent)
        {
            GameObject foundation = GameObject.CreatePrimitive(PrimitiveType.Plane);
            foundation.name = "Continuous Synty Grass Foundation";
            foundation.transform.SetParent(parent, false);
            foundation.transform.position = new Vector3(0f, -0.09f, 0f);
            foundation.transform.localScale = new Vector3(8f, 1f, 8f);
            foundation.GetComponent<Renderer>().sharedMaterial = CreateCampGrassMaterial();

            CreateDirtPatch(parent, "Central Dirt Meeting Ring", Vector3.zero, new Vector2(8.5f, 7.2f), 0f);
            CreateDirtPatch(parent, "Path to Stash", new Vector3(0f, 0f, 7.5f), new Vector2(3.5f, 8.5f), 0f);
            CreateDirtPatch(parent, "Path to Akara", new Vector3(6f, 0f, -3.8f), new Vector2(3.3f, 8.2f), -58f);
            CreateDirtPatch(parent, "Path to Charsi", new Vector3(6.2f, 0f, 4.1f), new Vector2(3.2f, 8.1f), 56f);
            CreateDirtPatch(parent, "Path to Gheed", new Vector3(-6.2f, 0f, 4.1f), new Vector2(3.3f, 8.1f), -56f);
            CreateDirtPatch(parent, "Path to Kashya", new Vector3(-5.8f, 0f, -4.6f), new Vector2(3.4f, 8.2f), 52f);
            CreateDirtPatch(parent, "Southwest Exit Track", new Vector3(-9.2f, 0f, -10.7f), new Vector2(3.2f, 8.5f), 42f);
            CreateDirtPatch(parent, "Rift Obelisk Track", new Vector3(9f, 0f, 7.1f), new Vector2(2.9f, 7.4f), 42f);

            (Vector3 Position, float Rotation, float Scale, string Name)[] syntyPatches =
            {
                (new Vector3(0f, 0f, 0f), 0f, 0.72f, "Synty Dirt Center"),
                (new Vector3(0f, 0f, 9f), 180f, 0.66f, "Synty Dirt Stash"),
                (new Vector3(9f, 0f, -6f), 60f, 0.68f, "Synty Dirt Akara"),
                (new Vector3(10f, 0f, 6f), -45f, 0.68f, "Synty Dirt Charsi"),
                (new Vector3(-10f, 0f, 6f), 45f, 0.68f, "Synty Dirt Gheed"),
                (new Vector3(-7f, 0f, -6f), -35f, 0.68f, "Synty Dirt Kashya"),
                (new Vector3(12f, 0f, 10f), 25f, 0.58f, "Synty Dirt Obelisk"),
                (new Vector3(-12f, 0f, -12f), 40f, 0.62f, "Synty Dirt Exit"),
            };
            for (int i = 0; i < syntyPatches.Length; i++)
            {
                PlaceScaledPrefab(scene, parent,
                    FantasyKingdom + $"Environments/SM_Env_Ground_Flat_Dirt_{(i % 2) + 1:00}.prefab",
                    syntyPatches[i].Position, Quaternion.Euler(0f, syntyPatches[i].Rotation, 0f),
                    syntyPatches[i].Scale, syntyPatches[i].Name);
            }
        }

        private static void CreateDirtPatch(
            Transform parent,
            string name,
            Vector3 position,
            Vector2 radius,
            float rotation)
        {
            GameObject patch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            patch.name = name;
            patch.transform.SetParent(parent, false);
            patch.transform.position = position + new Vector3(0f, -0.065f, 0f);
            patch.transform.rotation = Quaternion.Euler(0f, rotation, 0f);
            patch.transform.localScale = new Vector3(radius.x, 0.018f, radius.y);
            patch.GetComponent<Renderer>().sharedMaterial = CreateCampDirtMaterial();
            Collider collider = patch.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
        }

        private static Material CreateCampGrassMaterial()
        {
            G2OrkProjectSetup.EnsureFolder("Assets/D2droidNew/G2/Materials");
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Unlit shader is required for the camp grass foundation.");
            }

            Texture2D grass = G2OrkProjectSetup.RequireAsset<Texture2D>(
                "Assets/Synty/PolygonFantasyKingdom/Textures/Ground/Grass_02.png");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(CampGrassMaterialPath);
            bool isNew = material == null;
            if (isNew)
            {
                material = new Material(shader) { name = "G2_Camp_Grass" };
            }
            material.shader = shader;
            material.SetTexture("_BaseMap", grass);
            material.SetTextureScale("_BaseMap", new Vector2(7.5f, 7.5f));
            material.SetColor("_BaseColor", new Color(0.72f, 1.05f, 0.66f, 1f));
            if (isNew)
            {
                AssetDatabase.CreateAsset(material, CampGrassMaterialPath);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static Material CreateCampDirtMaterial()
        {
            G2OrkProjectSetup.EnsureFolder("Assets/D2droidNew/G2/Materials");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                throw new InvalidOperationException("URP Lit shader is required for the camp dirt paths.");
            }

            Texture2D texture = G2OrkProjectSetup.RequireAsset<Texture2D>(
                "Assets/Synty/PolygonFantasyKingdom/Textures/Ground/Grass_01.png");
            Material material = AssetDatabase.LoadAssetAtPath<Material>(CampDirtMaterialPath);
            bool isNew = material == null;
            if (isNew)
            {
                material = new Material(shader) { name = "G2_Camp_Dirt" };
            }
            material.SetTexture("_BaseMap", texture);
            material.SetTextureScale("_BaseMap", new Vector2(2.5f, 2.5f));
            material.SetColor("_BaseColor", new Color(0.78f, 0.63f, 0.43f, 1f));
            material.SetFloat("_Smoothness", 0.03f);
            if (isNew)
            {
                AssetDatabase.CreateAsset(material, CampDirtMaterialPath);
            }
            else
            {
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static void BuildCampPathsAndDressing(Scene scene, Transform parent)
        {
            GameObject dressing = Child(parent.gameObject, "[ZONE] Camp Paths and Dressing");
            PlacePrefab(scene, dressing.transform,
                FantasyKingdom + "Props/SM_Prop_Torch_01.prefab",
                new Vector3(11f, 0f, 11f), Quaternion.identity, "Obelisk Torch East");
            PlacePrefab(scene, dressing.transform,
                FantasyKingdom + "Props/SM_Prop_Torch_01.prefab",
                new Vector3(14f, 0f, 9f), Quaternion.identity, "Obelisk Torch North");

            Vector3[] lanternPositions =
            {
                new Vector3(-5f, 0f, 5f), new Vector3(5f, 0f, 5f),
                new Vector3(-5f, 0f, -5f), new Vector3(5f, 0f, -5f),
                new Vector3(0f, 0f, 15f), new Vector3(-15f, 0f, 2f),
            };
            for (int i = 0; i < lanternPositions.Length; i++)
            {
                PlacePrefab(scene, dressing.transform,
                    FantasyKingdom + "Props/BattleGround/SM_Prop_Camp_Lanturn_03.prefab",
                    lanternPositions[i], Quaternion.Euler(0f, i * 53f, 0f), $"Camp Lantern {i + 1}");
            }

            Vector3[] grassPositions =
            {
                new Vector3(-15f, 0f, 14f), new Vector3(-12f, 0f, 2f), new Vector3(-15f, 0f, -2f),
                new Vector3(-14f, 0f, -14f), new Vector3(-6f, 0f, 14f), new Vector3(6f, 0f, 15f),
                new Vector3(15f, 0f, 14f), new Vector3(15f, 0f, 2f), new Vector3(15f, 0f, -5f),
                new Vector3(12f, 0f, -14f), new Vector3(4f, 0f, -15f), new Vector3(-3f, 0f, -15f),
                new Vector3(-7f, 0f, 11f), new Vector3(7f, 0f, 11f), new Vector3(11f, 0f, -1f),
                new Vector3(-11f, 0f, -1f), new Vector3(2f, 0f, -11f), new Vector3(-2f, 0f, 12f),
            };
            for (int i = 0; i < grassPositions.Length; i++)
            {
                PlaceScaledPrefab(scene, dressing.transform,
                    FantasyKingdom + $"Environments/SM_Env_Grass_Tuft_{(i % 3) + 1:00}.prefab",
                    grassPositions[i], Quaternion.Euler(0f, i * 29f, 0f), 1.25f + (i % 4) * 0.12f, $"Grass Tuft {i + 1}");
            }

            Vector3[] bushPositions =
            {
                new Vector3(-16f, 0f, 11f), new Vector3(-16f, 0f, -8f),
                new Vector3(-9f, 0f, 15f), new Vector3(8f, 0f, 15f),
                new Vector3(16f, 0f, 6f), new Vector3(16f, 0f, -10f),
                new Vector3(8f, 0f, -16f), new Vector3(-3f, 0f, -16f),
                new Vector3(-13f, 0f, 8f), new Vector3(-12f, 0f, -5f),
                new Vector3(-6f, 0f, 12f), new Vector3(5f, 0f, 13f),
                new Vector3(13f, 0f, 9f), new Vector3(13f, 0f, -2f),
                new Vector3(8f, 0f, -12f), new Vector3(-8f, 0f, -12f),
            };
            for (int i = 0; i < bushPositions.Length; i++)
            {
                PlaceScaledPrefab(scene, dressing.transform,
                    FantasyKingdom + $"Environments/SM_Env_Bush_{(i % 5) + 1:00}.prefab",
                    bushPositions[i], Quaternion.Euler(0f, i * 43f, 0f), 0.5f + (i % 3) * 0.08f, $"Boundary Bush {i + 1}");
            }
        }

        private static SceneCamera CreateCameraAndLighting(string prefix, Color ambient)
        {
            GameObject cameraObject = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener), typeof(CinemachineBrain));
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = prefix == "Rift" ? CameraClearFlags.SolidColor : CameraClearFlags.Skybox;
            camera.backgroundColor = prefix == "Rift"
                ? new Color(0.025f, 0.02f, 0.045f, 1f)
                : new Color(0.46f, 0.65f, 0.82f, 1f);
            camera.fieldOfView = 42f;
            cameraObject.transform.SetPositionAndRotation(new Vector3(0f, 22f, -20f), Quaternion.Euler(48f, 0f, 0f));
            UniversalAdditionalCameraData cameraData = camera.GetUniversalAdditionalCameraData();
            cameraData.renderPostProcessing = prefix == "Camp";
            cameraData.antialiasing = AntialiasingMode.None;

            GameObject virtualObject = new GameObject($"[Cinemachine] {prefix} ARPG Camera");
            CinemachineCamera virtualCamera = virtualObject.AddComponent<CinemachineCamera>();
            virtualCamera.Lens.FieldOfView = 42f;
            virtualObject.transform.rotation = Quaternion.Euler(52f, 0f, 0f);
            CinemachinePositionComposer position = virtualObject.AddComponent<CinemachinePositionComposer>();
            position.CameraDistance = 23f;
            position.TargetOffset = new Vector3(0f, 1.2f, 0f);
            virtualObject.AddComponent<CinemachineRotationComposer>().TargetOffset = new Vector3(0f, 1.2f, 0f);

            GameObject lightObject = new GameObject("Sun", typeof(Light));
            Light sun = lightObject.GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambient;
            RenderSettings.ambientEquatorColor = ambient * 0.72f;
            RenderSettings.ambientGroundColor = ambient * 0.34f;
            if (prefix == "Camp")
            {
                CreateCampDaylightVolume();
            }
            return new SceneCamera(virtualCamera);
        }

        private static void CreateCampDaylightVolume()
        {
            G2OrkProjectSetup.EnsureFolder("Assets/D2droidNew/G2/Profiles");
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(CampVolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                profile.name = "G2_Camp_Daylight";
                AssetDatabase.CreateAsset(profile, CampVolumeProfilePath);
            }

            if (!profile.TryGet(out ColorAdjustments color))
            {
                color = profile.Add<ColorAdjustments>(true);
            }
            color.postExposure.Override(0.42f);
            color.contrast.Override(9f);
            color.saturation.Override(14f);

            if (!profile.TryGet(out WhiteBalance whiteBalance))
            {
                whiteBalance = profile.Add<WhiteBalance>(true);
            }
            whiteBalance.temperature.Override(5f);
            whiteBalance.tint.Override(1f);

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.intensity.Override(0.06f);
            bloom.threshold.Override(1.1f);
            bloom.scatter.Override(0.55f);

            EditorUtility.SetDirty(profile);
            GameObject volumeObject = new GameObject("[URP] Bright Camp Grade", typeof(UnityEngine.Rendering.Volume));
            UnityEngine.Rendering.Volume volume = volumeObject.GetComponent<UnityEngine.Rendering.Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
        }

        internal static void CreateCameraBinder(Transform parent, CinemachineCamera virtualCamera, G2OrkCombatBridge combat)
        {
            GameObject host = Child(parent.gameObject, "[Cinemachine] ORK Follow Binder");
            G2CinemachineBinder binder = host.AddComponent<G2CinemachineBinder>();
            SetReference(binder, "virtualCamera", virtualCamera);
            SetReference(binder, "combat", combat);
        }

        internal static Canvas CreateCanvas(string name)
        {
            GameObject canvasObject = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            GameObject eventObject = new GameObject(name + " Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventObject.transform.SetParent(canvasObject.transform, false);
            return canvas;
        }

        internal static Text CreateText(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Text text = obj.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.96f, 0.84f, 0.58f);
            text.text = value;
            return text;
        }

        internal static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = obj.GetComponent<Image>();
            image.color = new Color(0.20f, 0.11f, 0.07f, 0.94f);
            Text text = CreateText(obj.transform, "Label", label, Vector2.zero, size, 26);
            text.color = new Color(1f, 0.82f, 0.42f);
            return obj.GetComponent<Button>();
        }

        private static Slider CreateSlider(Transform parent, string name, Vector2 position, Vector2 size)
        {
            GameObject root = new GameObject(name, typeof(RectTransform), typeof(Slider));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            GameObject background = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            background.transform.SetParent(root.transform, false);
            Stretch(background.GetComponent<RectTransform>());
            background.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.06f, 0.95f);

            GameObject fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(root.transform, false);
            Stretch(fillArea.GetComponent<RectTransform>());
            GameObject fill = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            fill.transform.SetParent(fillArea.transform, false);
            Stretch(fill.GetComponent<RectTransform>());
            fill.GetComponent<Image>().color = new Color(0.80f, 0.18f, 0.08f, 1f);

            Slider slider = root.GetComponent<Slider>();
            slider.fillRect = fill.GetComponent<RectTransform>();
            slider.targetGraphic = fill.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        internal static void AddPresentationComponents(GameObject host)
        {
            Type feelPlayer = FindLoadedType("MoreMountains.Feedbacks.MMF_Player");
            Type feelScale = FindLoadedType("MoreMountains.Feedbacks.MMF_Scale");
            if (feelPlayer == null || feelScale == null)
            {
                throw new InvalidOperationException("FEEL types are not loaded while configuring G2 presentation.");
            }
            Component player = host.GetComponent(feelPlayer) ?? host.AddComponent(feelPlayer);
            object feedback = Activator.CreateInstance(feelScale);
            feelScale.GetField("AnimateScaleTarget")?.SetValue(feedback, host.transform);
            feelScale.GetField("AnimateScaleDuration")?.SetValue(feedback, 0.18f);
            feelScale.GetField("RemapCurveOne")?.SetValue(feedback, 1.08f);
            Type feedbackBase = feelScale.BaseType;
            Type listType = typeof(List<>).MakeGenericType(feedbackBase);
            IList list = (IList)Activator.CreateInstance(listType);
            list.Add(feedback);
            feelPlayer.GetField("FeedbacksList")?.SetValue(player, list);

            Type dotweenType = FindLoadedType("DG.Tweening.DOTweenAnimation");
            if (dotweenType == null)
            {
                throw new InvalidOperationException("DOTween Pro type is not loaded while configuring G2 presentation.");
            }
            Component tween = host.GetComponent(dotweenType) ?? host.AddComponent(dotweenType);
            dotweenType.GetField("animationType")?.SetValue(tween, Enum.Parse(
                dotweenType.GetNestedType("AnimationType"), "Rotate"));
            dotweenType.GetField("endValueV3")?.SetValue(tween, new Vector3(0f, 360f, 0f));
            dotweenType.GetField("duration")?.SetValue(tween, 8f);
            dotweenType.GetField("loops")?.SetValue(tween, -1);
            dotweenType.GetField("isRelative")?.SetValue(tween, true);
            dotweenType.GetField("autoPlay")?.SetValue(tween, true);
        }

        private static Type FindLoadedType(string fullName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(fullName, false))
                .FirstOrDefault(type => type != null);
        }

        private static Light CreatePointLight(
            Transform parent,
            string name,
            Vector3 position,
            Color color,
            float intensity,
            float range)
        {
            GameObject lightObject = new GameObject(name, typeof(Light));
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.position = position;
            Light light = lightObject.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.Soft;
            return light;
        }

        private static GameObject PlaceScaledPrefab(
            Scene scene,
            Transform parent,
            string assetPath,
            Vector3 position,
            Quaternion rotation,
            float uniformScale,
            string instanceName)
        {
            GameObject instance = PlacePrefab(scene, parent, assetPath, position, rotation, instanceName);
            instance.transform.localScale = Vector3.one * uniformScale;
            return instance;
        }

        private static GameObject PlacePrefab(
            Scene scene,
            Transform parent,
            string assetPath,
            Vector3 position,
            Quaternion rotation,
            string instanceName)
        {
            GameObject prefab = G2OrkProjectSetup.RequireAsset<GameObject>(assetPath);
            GameObject instance = PrefabUtility.InstantiatePrefab(prefab, scene) as GameObject;
            if (instance == null) throw new InvalidOperationException($"Could not instantiate {assetPath}.");
            instance.name = instanceName;
            instance.transform.SetParent(parent, true);
            instance.transform.SetPositionAndRotation(position, rotation);
            EnsureNavigationCollider(instance);
            return instance;
        }

        private static void EnsureNavigationCollider(GameObject instance)
        {
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.GetComponent<Collider>() != null)
                {
                    continue;
                }
                BoxCollider collider = renderer.gameObject.AddComponent<BoxCollider>();
                collider.center = renderer.localBounds.center;
                collider.size = renderer.localBounds.size;
            }
        }

        private static GameObject Child(GameObject parent, string name)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }

        internal static void SetReference(UnityEngine.Object target, string fieldName, UnityEngine.Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null) throw new MissingFieldException(target.GetType().FullName, fieldName);
            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray<T>(UnityEngine.Object target, string fieldName, T[] values)
            where T : UnityEngine.Object
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null) throw new MissingFieldException(target.GetType().FullName, fieldName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private sealed class SceneCamera
        {
            public SceneCamera(CinemachineCamera virtualCamera)
            {
                VirtualCamera = virtualCamera;
            }

            public CinemachineCamera VirtualCamera { get; }
        }
    }
}
