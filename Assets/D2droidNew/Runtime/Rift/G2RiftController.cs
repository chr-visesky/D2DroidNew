using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using D2droidNew.Native;
using DungeonArchitect;
using DungeonArchitect.Builders.SnapGridFlow;
using DungeonArchitect.Flow.Impl.SnapGridFlow;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace D2droidNew.Rift
{
    public sealed class G2RiftController : MonoBehaviour
    {
        [SerializeField] private Dungeon[] floorDungeons = new Dungeon[0];
        [SerializeField] private SnapGridFlowModel[] floorModels = new SnapGridFlowModel[0];
        [SerializeField] private G2OrkCombatBridge combat;
        [SerializeField] private Slider progressBar;
        [SerializeField] private Text statusText;
        [SerializeField] private Button attackButton;
        [SerializeField] private Button nextFloorButton;
        [SerializeField] private Button rewardButton;
        [SerializeField] private Button returnButton;
        [SerializeField] private GameObject rewardCache;
        [SerializeField] private GameObject feedbackHost;

        private readonly List<Vector3>[] roomAnchors = { new List<Vector3>(), new List<Vector3>() };
        private readonly List<Vector3>[] enemyAnchors = { new List<Vector3>(), new List<Vector3>() };
        private readonly Vector3[] entranceAnchors = new Vector3[RiftRunState.RequiredFloorCount];
        private readonly Vector3[] goalAnchors = new Vector3[RiftRunState.RequiredFloorCount];
        private readonly Vector3[] rewardAnchors = new Vector3[RiftRunState.RequiredFloorCount];
        private RiftRunState state;
        private bool encounterSpawned;

        private void Awake()
        {
            state = G2Session.Instance.StartOrResumeStandardRun();
            if (attackButton != null) attackButton.onClick.AddListener(Attack);
            if (nextFloorButton != null) nextFloorButton.onClick.AddListener(EnterNextFloor);
            if (rewardButton != null) rewardButton.onClick.AddListener(OpenRewardCache);
            if (returnButton != null) returnButton.onClick.AddListener(ReturnToCamp);
            if (combat != null) combat.CombatantDefeated += OnCombatantDefeated;
        }

        private IEnumerator Start()
        {
            // Follow Dungeon Architect's official sample lifecycle: build the
            // dungeon synchronously, then let gameplay consume its generated
            // markers and runtime navigation.
            BuildBothFloors();
            if (combat != null)
            {
                combat.SetInitialHeroSpawn(
                    entranceAnchors[state.currentFloor - 1] + Vector3.up * 0.2f);
            }
            UpdateUi();

            float timeoutAt = Time.realtimeSinceStartup + 20f;
            while ((combat == null || !combat.Ready) && Time.realtimeSinceStartup < timeoutAt)
            {
                yield return null;
            }

            if (combat == null || !combat.Ready)
            {
                Debug.LogError("[D2DROID_G2_RIFT] ORK combat bridge was not ready.");
                yield break;
            }

            combat.SetHeroPosition(entranceAnchors[state.currentFloor - 1] + Vector3.up * 0.2f);
            if (state.rewardCacheSettled && !TryEnsureRewardInventory(out string rewardRecoveryError))
            {
                Debug.LogError($"[D2DROID_G2_REWARD_RECOVERY] {rewardRecoveryError}");
            }
            RestoreOrSpawnCurrentEncounter();
        }

        private void OnDestroy()
        {
            if (combat != null) combat.CombatantDefeated -= OnCombatantDefeated;
        }

        public void Attack()
        {
            if (combat != null && combat.AttackNearest(state, out _))
            {
                if (feedbackHost != null)
                {
                    feedbackHost.SendMessage("PlayFeedbacks", SendMessageOptions.DontRequireReceiver);
                }
                G2Session.Instance.Save();
            }
        }

        public void EnterNextFloor()
        {
            if (!state.TryEnterFloor(2))
            {
                return;
            }

            encounterSpawned = false;
            if (combat != null && roomAnchors[1].Count > 0)
            {
                combat.SetHeroPosition(entranceAnchors[1] + Vector3.up * 0.2f);
            }
            G2Session.Instance.Save();
            RestoreOrSpawnCurrentEncounter();
            UpdateUi();
        }

        public void OpenRewardCache()
        {
            if (!state.rewardCacheSettled)
            {
                if (!D2ItemNative.TryRoll(
                        state.DeriveRewardSeed(),
                        RiftRunState.RewardTreasureClass,
                        RiftRunState.RewardMonsterLevel,
                        RiftRunState.RewardMagicFind,
                        out D2ItemDropV2[] drops,
                        out string rollError))
                {
                    Debug.LogError($"[D2DROID_G2_LIBD2_DROP] {rollError}");
                    return;
                }

                D2ItemDropV2 rolledItem = drops.FirstOrDefault(drop => drop.Kind == 2);
                D2ItemRewardPayload payload = D2ItemRewardPayload.FromNative(
                    rolledItem,
                    RiftRunState.RewardTreasureClass,
                    RiftRunState.RewardMonsterLevel,
                    RiftRunState.RewardMagicFind);
                if (!payload.IsValid ||
                    !state.TrySettleRewardCache($"reward-{state.runUid}", payload))
                {
                    Debug.LogError(
                        $"[D2DROID_G2_LIBD2_DROP] Treasure Class {RiftRunState.RewardTreasureClass} " +
                        $"did not produce a valid item. Count={drops.Length}.");
                    return;
                }

                // Persist the immutable native identity before projecting it into
                // ORK. A restart can safely re-run the projection by stable GUID.
                G2Session.Instance.Save();
            }

            if (!TryEnsureRewardInventory(out string inventoryError))
            {
                Debug.LogError($"[D2DROID_G2_ORK_REWARD] {inventoryError}");
                return;
            }

            if (rewardCache != null) rewardCache.SetActive(true);
            if (rewardCache != null) rewardCache.transform.position = rewardAnchors[state.currentFloor - 1];
            if (feedbackHost != null)
            {
                feedbackHost.SendMessage("PlayFeedbacks", SendMessageOptions.DontRequireReceiver);
            }
            G2Session.Instance.Save();
            Debug.Log(
                $"[D2DROID_G2_REWARD] PASS TC={state.rewardItem.treasureClass} " +
                $"Code={state.rewardItem.itemCode} Quality={state.rewardItem.quality} " +
                $"ItemSeed={state.rewardItem.ItemSeed} ORKGuid={G2OrkRewardInventoryAdapter.RewardGuid(state.runUid)}");
            UpdateUi();
        }

        public void ReturnToCamp()
        {
            if (!TryEnsureRewardInventory(out string inventoryError))
            {
                Debug.LogError($"[D2DROID_G2_ORK_REWARD] Return blocked: {inventoryError}");
                return;
            }
            if (!state.TryComplete())
            {
                return;
            }

            G2Session.Instance.Save();
            SceneManager.LoadScene(G2Session.CampSceneName);
        }

        private bool TryEnsureRewardInventory(out string error)
        {
            if (combat == null)
            {
                error = "The ORK combat bridge is not bound.";
                return false;
            }
            return G2OrkRewardInventoryAdapter.TryEnsure(combat.Hero, state, out _, out error);
        }

        private void BuildBothFloors()
        {
            if (floorDungeons.Length != RiftRunState.RequiredFloorCount ||
                floorModels.Length != RiftRunState.RequiredFloorCount)
            {
                throw new InvalidOperationException("G2 requires exactly two Dungeon Architect SnapGridFlow floors.");
            }

            for (int i = 0; i < RiftRunState.RequiredFloorCount; i++)
            {
                floorDungeons[i].SetSeed(state.DeriveFloorSeed(i + 1));
                floorDungeons[i].Build();
                if (floorModels[i].snapModules == null || floorModels[i].snapModules.Length < 2)
                {
                    throw new InvalidOperationException($"Dungeon Architect SnapGridFlow floor {i + 1} produced fewer than two modules.");
                }
                roomAnchors[i].Clear();
                roomAnchors[i].AddRange(floorModels[i].snapModules
                    .Where(module => module != null && module.ModuleDBItem != null)
                    .Select(module => module.WorldTransform.MultiplyPoint(module.ModuleDBItem.ModuleBounds.center)));

                PropSocket[] markers = floorDungeons[i].Markers.GetMarkerList();
                enemyAnchors[i].Clear();
                enemyAnchors[i].AddRange(MarkerPositions(markers, "Grunt"));
                Vector3[] entrance = MarkerPositions(markers, "SpawnPoint").ToArray();
                Vector3[] goal = MarkerPositions(markers, "LevelGoal").ToArray();
                Vector3[] rewards = MarkerPositions(markers, "Chest").ToArray();
                if (entrance.Length != 1 || goal.Length != 1 || rewards.Length < 1 || enemyAnchors[i].Count < 5)
                {
                    throw new InvalidOperationException(
                        $"Dungeon Architect floor {i + 1} marker contract failed: " +
                        $"Entrance={entrance.Length} Goal={goal.Length} Reward={rewards.Length} Enemies={enemyAnchors[i].Count}.");
                }
                entranceAnchors[i] = entrance[0];
                goalAnchors[i] = goal[0];
                rewardAnchors[i] = rewards[0];
                LogNavigationDiagnostics(i + 1, floorDungeons[i], entranceAnchors[i]);
            }

            Debug.Log(
                $"[D2DROID_G2_DA_SGF] PASS Seed={state.runSeed} " +
                $"F1={state.DeriveFloorSeed(1)} Modules={roomAnchors[0].Count} EnemyMarkers={enemyAnchors[0].Count} " +
                $"F2={state.DeriveFloorSeed(2)} Modules={roomAnchors[1].Count} EnemyMarkers={enemyAnchors[1].Count} " +
                "NavigationOwner=DungeonRuntimeNavigation");
        }

        private static IEnumerable<Vector3> MarkerPositions(IEnumerable<PropSocket> markers, string socketType)
        {
            return markers
                .Where(marker => marker != null && marker.SocketType == socketType)
                .OrderBy(marker => marker.Id)
                .Select(marker => marker.Transform.MultiplyPoint3x4(Vector3.zero));
        }

        private static void LogNavigationDiagnostics(int floor, Dungeon dungeon, Vector3 entrance)
        {
            SnapGridFlowQuery query = dungeon.GetComponent<SnapGridFlowQuery>();
            SgfModuleNode entranceRoom = query != null ? query.GetRoomNodeAtLocation(entrance) : null;
            string roomCategory = entranceRoom != null && entranceRoom.ModuleDBItem != null
                ? entranceRoom.ModuleDBItem.Category
                : "NONE";

            var sources = new List<NavMeshBuildSource>();
            DungeonNavMeshSourceCollector.CollectSources(
                dungeon, DungeonNavMeshSourceType.Collision, ref sources);

            Bounds dungeonBounds = DungeonUtils.GetDungeonBounds(dungeon);
            Bounds colliderBounds = default;
            bool hasColliderBounds = false;
            int colliderCount = 0;
            foreach (GameObject dungeonObject in DungeonUtils.GetDungeonObjects(dungeon))
            {
                foreach (Collider collider in dungeonObject.GetComponentsInChildren<Collider>())
                {
                    if (collider == null || !collider.enabled)
                    {
                        continue;
                    }

                    colliderCount++;
                    if (!hasColliderBounds)
                    {
                        colliderBounds = collider.bounds;
                        hasColliderBounds = true;
                    }
                    else
                    {
                        colliderBounds.Encapsulate(collider.bounds);
                    }
                }
            }

            NavMeshTriangulation triangulation = NavMesh.CalculateTriangulation();
            Bounds navBounds = default;
            bool hasNavBounds = triangulation.vertices != null && triangulation.vertices.Length > 0;
            if (hasNavBounds)
            {
                navBounds = new Bounds(triangulation.vertices[0], Vector3.zero);
                for (int index = 1; index < triangulation.vertices.Length; index++)
                {
                    navBounds.Encapsulate(triangulation.vertices[index]);
                }
            }

            bool nearEntrance = NavMesh.SamplePosition(entrance, out NavMeshHit nearHit, 2.5f, NavMesh.AllAreas);
            bool foundDiagnosticNearest = NavMesh.SamplePosition(
                entrance, out NavMeshHit diagnosticHit, 120.0f, NavMesh.AllAreas);
            float diagnosticDistance = foundDiagnosticNearest
                ? Vector3.Distance(entrance, diagnosticHit.position)
                : -1.0f;

            Debug.Log(
                $"[D2DROID_G2_NAV_DIAG] Floor={floor} Entrance={FormatVector(entrance)} " +
                $"EntranceRoom={roomCategory} QueryValid={query != null && query.IsValid()} " +
                $"Sources={sources.Count} Colliders={colliderCount} " +
                $"DungeonBounds={FormatBounds(dungeonBounds)} " +
                $"ColliderBounds={(hasColliderBounds ? FormatBounds(colliderBounds) : "NONE")} " +
                $"NavVertices={(triangulation.vertices == null ? 0 : triangulation.vertices.Length)} " +
                $"NavBounds={(hasNavBounds ? FormatBounds(navBounds) : "NONE")} " +
                $"Near2_5m={nearEntrance} " +
                $"DiagnosticNearest={(foundDiagnosticNearest ? FormatVector(diagnosticHit.position) : "NONE")} " +
                $"DiagnosticDistance={diagnosticDistance:F2}");
        }

        private static string FormatBounds(Bounds bounds)
        {
            return $"Center{FormatVector(bounds.center)}/Size{FormatVector(bounds.size)}";
        }

        private static string FormatVector(Vector3 value)
        {
            return $"({value.x:F2},{value.y:F2},{value.z:F2})";
        }

        private void RestoreOrSpawnCurrentEncounter()
        {
            if (encounterSpawned || combat == null || !combat.Ready)
            {
                return;
            }

            if (state.phase == RiftRunPhase.GuardianSpawned)
            {
                string guardianEventId = $"guardian-f{state.currentFloor}";
                if (!state.IsEventSettled(guardianEventId))
                {
                    Vector3 guardianPosition = goalAnchors[state.currentFloor - 1] + Vector3.up * 0.2f;
                    combat.SpawnGuardian(guardianPosition, state.currentFloor);
                }
                encounterSpawned = true;
                return;
            }
            if (state.phase != RiftRunPhase.Active)
            {
                encounterSpawned = true;
                return;
            }

            int floorIndex = state.currentFloor - 1;
            IReadOnlyList<Vector3> anchors = enemyAnchors[floorIndex];
            var positions = new List<Vector3>();
            var eventIds = new List<string>();
            for (int i = 1; i <= 5; i++)
            {
                string eventId = $"monster-f{state.currentFloor}-{i - 1}";
                if (state.IsEventSettled(eventId))
                {
                    continue;
                }
                Vector3 anchor = anchors[i - 1];
                positions.Add(anchor + Vector3.up * 0.2f);
                eventIds.Add(eventId);
            }
            if (positions.Count > 0)
            {
                combat.SpawnNormalEnemies(positions, eventIds, state.currentFloor, 10);
            }
            encounterSpawned = true;
        }

        private void OnCombatantDefeated(string eventId, int progressWeight, bool guardian)
        {
            if (guardian)
            {
                if (state.TryDefeatGuardian(eventId))
                {
                    if (rewardCache != null) rewardCache.SetActive(true);
                    G2Session.Instance.Save();
                }
            }
            else if (state.TrySettleMonsterDeath(eventId, progressWeight))
            {
                if (state.currentFloor == 2 && state.progress >= RiftRunState.ProgressTarget && state.TrySpawnGuardian())
                {
                    Vector3 guardianPosition = goalAnchors[1] + Vector3.up * 0.2f;
                    combat.SpawnGuardian(guardianPosition, 2);
                }
                G2Session.Instance.Save();
            }
            UpdateUi();
        }

        private void UpdateUi()
        {
            if (rewardCache != null)
            {
                rewardCache.SetActive(
                    state.phase == RiftRunPhase.GuardianDefeated ||
                    state.phase == RiftRunPhase.RewardSettled);
            }
            if (progressBar != null)
            {
                progressBar.minValue = 0;
                progressBar.maxValue = RiftRunState.ProgressTarget;
                progressBar.value = state.progress;
            }
            if (statusText != null)
            {
                statusText.text = $"标准秘境 · 第 {state.currentFloor}/2 层 · 进度 {state.progress}%\n{PhaseText(state.phase)}";
            }
            if (nextFloorButton != null)
            {
                nextFloorButton.gameObject.SetActive(
                    state.phase == RiftRunPhase.Active && state.currentFloor == 1 &&
                    state.progress >= RiftRunState.FloorOneExitProgress);
            }
            if (rewardButton != null)
            {
                rewardButton.gameObject.SetActive(state.phase == RiftRunPhase.GuardianDefeated);
            }
            if (returnButton != null)
            {
                returnButton.gameObject.SetActive(state.phase == RiftRunPhase.RewardSettled);
            }
        }

        private static string PhaseText(RiftRunPhase phase)
        {
            switch (phase)
            {
                case RiftRunPhase.Active: return "消灭怪物填充进度";
                case RiftRunPhase.GuardianSpawned: return "守卫已出现";
                case RiftRunPhase.GuardianDefeated: return "开启奖励宝箱";
                case RiftRunPhase.RewardSettled: return "返回营地";
                case RiftRunPhase.Completed: return "秘境完成";
                default: return string.Empty;
            }
        }
    }
}
