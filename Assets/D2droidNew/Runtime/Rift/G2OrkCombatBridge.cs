using System;
using System.Collections;
using System.Collections.Generic;
using D2droidNew.Native;
using GamingIsLove.Makinom;
using GamingIsLove.ORKFramework;
using UnityEngine;
using UnityEngine.AI;

namespace D2droidNew.Rift
{
    public sealed class G2OrkCombatBridge : MonoBehaviour
    {
        [SerializeField] private FactionAsset enemyFaction;
        [SerializeField] private CombatantAsset normalEnemy;
        [SerializeField] private CombatantAsset guardianEnemy;
        [SerializeField] private StatusValueAsset healthStatus;
        [SerializeField] private Transform heroSpawn;
        [SerializeField] private bool waitForDungeonSpawn;

        private readonly List<TrackedCombatant> tracked = new List<TrackedCombatant>();
        private Combatant hero;
        private bool dungeonSpawnReady;

        public event Action<string, int, bool> CombatantDefeated;

        public Combatant Hero => hero;

        public GameObject HeroObject => hero != null ? hero.GameObject : null;

        public bool Ready => ORK.Initialized && Maki.Game != null && Maki.Game.Running && hero != null;

        private IEnumerator Start()
        {
            float timeoutAt = Time.realtimeSinceStartup + 20f;
            while ((waitForDungeonSpawn && !dungeonSpawnReady ||
                    !ORK.Initialized || Maki.Game == null || !Maki.Game.Running ||
                    ORK.Game == null || ORK.Game.ActiveGroup == null || ORK.Game.ActiveGroup.Leader == null) &&
                   Time.realtimeSinceStartup < timeoutAt)
            {
                yield return null;
            }

            if (!ORK.Initialized || Maki.Game == null || !Maki.Game.Running)
            {
                Debug.LogError("[D2DROID_G2_ORK] ORK project did not initialize within 20 seconds.");
                yield break;
            }

            if (ORK.Game == null || ORK.Game.ActiveGroup == null || ORK.Game.ActiveGroup.Leader == null)
            {
                Debug.LogError("[D2DROID_G2_ORK] The ORK start group has no leader.");
                yield break;
            }

            hero = ORK.Game.ActiveGroup.Leader;
            Vector3 spawnPosition = heroSpawn != null ? heroSpawn.position : transform.position;
            if (hero.GameObject == null)
            {
                ORK.Game.PlayerHandler.SpawnPlayer(
                    spawnPosition, true, Vector3.zero, false, Vector3.one);
            }
            else
            {
                hero.GameObject.transform.position = spawnPosition;
            }

            Debug.Log($"[D2DROID_G2_ORK] READY Hero={hero.Setting.EditorName}");
        }

        private void Update()
        {
            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                TrackedCombatant entry = tracked[i];
                if (entry.Combatant == null || !entry.Combatant.Status.IsDead)
                {
                    continue;
                }

                tracked.RemoveAt(i);
                CombatantDefeated?.Invoke(entry.EventId, entry.ProgressWeight, entry.IsGuardian);
            }
        }

        public void SetHeroPosition(Vector3 position)
        {
            if (HeroObject == null)
            {
                return;
            }

            if (!TryResolveNavigationPosition(position, out Vector3 resolved))
            {
                Debug.LogError($"[D2DROID_G2_NAV] No NavMesh position near requested hero position {position}.");
                return;
            }

            NavMeshAgent agent = HeroObject.GetComponent<NavMeshAgent>();
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                if (!agent.Warp(resolved))
                {
                    Debug.LogError($"[D2DROID_G2_NAV] NavMeshAgent could not warp to {resolved}.");
                }
                return;
            }

            HeroObject.transform.position = resolved;
        }

        public void SetInitialHeroSpawn(Vector3 position)
        {
            if (heroSpawn == null)
            {
                return;
            }

            if (!TryResolveNavigationPosition(position, out Vector3 resolved))
            {
                Debug.LogError($"[D2DROID_G2_NAV] No NavMesh position near Dungeon Architect SpawnPoint {position}.");
                return;
            }

            heroSpawn.position = resolved;
            dungeonSpawnReady = true;
        }

        private static bool TryResolveNavigationPosition(Vector3 position, out Vector3 resolved)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                resolved = hit.position;
                return true;
            }

            resolved = position;
            return false;
        }

        public void SpawnNormalEnemies(IReadOnlyList<Vector3> positions, int floor, int progressWeight)
        {
            SpawnNormalEnemies(positions, null, floor, progressWeight);
        }

        public void SpawnNormalEnemies(
            IReadOnlyList<Vector3> positions,
            IReadOnlyList<string> eventIds,
            int floor,
            int progressWeight)
        {
            SpawnEnemies(normalEnemy, positions, eventIds, floor, progressWeight, false);
        }

        public void SpawnGuardian(Vector3 position, int floor)
        {
            SpawnEnemies(guardianEnemy, new[] { position }, new[] { $"guardian-f{floor}" }, floor, 0, true);
        }

        public bool AttackNearest(
            RiftRunState runState,
            out D2BasicAttackResultV1 result,
            float range = 4.5f)
        {
            result = default;
            if (!Ready || healthStatus == null || HeroObject == null || runState == null)
            {
                return false;
            }

            TrackedCombatant nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (TrackedCombatant candidate in tracked)
            {
                if (candidate.Combatant == null || candidate.Combatant.Status.IsDead || candidate.Combatant.GameObject == null)
                {
                    continue;
                }

                float distance = Vector3.Distance(
                    HeroObject.transform.position, candidate.Combatant.GameObject.transform.position);
                if (distance <= range && distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            if (nearest == null)
            {
                return false;
            }

            var request = new D2BasicAttackRequestV1
            {
                AttackRating = 1200,
                DefenderDefense = nearest.IsGuardian ? 1100 : 800,
                AttackerLevel = 25,
                DefenderLevel = nearest.IsGuardian ? 30 : 25,
                WeaponMinDamage = 20,
                WeaponMaxDamage = 40,
                EnhancedDamagePercent = 50,
                DefenderFlatReduction = nearest.IsGuardian ? 5 : 2,
                DefenderPhysicalResist = nearest.IsGuardian ? 35 : 25,
                RngLow = unchecked((uint)runState.combatRngLow),
                RngHigh = unchecked((uint)runState.combatRngHigh),
            };
            if (!D2RulesNative.TryResolveBasicAttack(request, out result, out string error))
            {
                Debug.LogError($"[D2DROID_G2_NATIVE_ATTACK] {error}");
                return false;
            }

            runState.CommitCombatRng(result.RngLow, result.RngHigh);
            if (result.Hit == 0 || result.Blocked != 0 || result.AppliedDamage <= 0)
            {
                return true;
            }

            StatusValue health = nearest.Combatant.Status.Get(healthStatus.Settings);
            if (health == null)
            {
                Debug.LogError("[D2DROID_G2_ORK] Configured Health status is unavailable on spawned combatant.");
                return false;
            }

            health.AddValueAccess(
                -Mathf.Abs(result.AppliedDamage), false, true, false, true, false, true, false,
                new StatusValueChangeSource(this, hero));
            return true;
        }

        public bool TryGetNearestEnemyPosition(out Vector3 position)
        {
            position = default;
            if (!Ready || HeroObject == null)
            {
                return false;
            }

            TrackedCombatant nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (TrackedCombatant candidate in tracked)
            {
                if (candidate.Combatant == null || candidate.Combatant.Status.IsDead || candidate.Combatant.GameObject == null)
                {
                    continue;
                }
                float distance = Vector3.Distance(
                    HeroObject.transform.position, candidate.Combatant.GameObject.transform.position);
                if (distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            if (nearest == null)
            {
                return false;
            }
            position = nearest.Combatant.GameObject.transform.position;
            return true;
        }

        private void SpawnEnemies(
            CombatantAsset asset,
            IReadOnlyList<Vector3> positions,
            IReadOnlyList<string> eventIds,
            int floor,
            int progressWeight,
            bool guardian)
        {
            if (!Ready || asset == null || enemyFaction == null)
            {
                Debug.LogError("[D2DROID_G2_ORK] Spawn requested before ORK or G2 combat data was ready.");
                return;
            }

            var group = new Group(enemyFaction.Settings);
            for (int i = 0; i < positions.Count; i++)
            {
                var init = new CombatantInit();
                init.combatant.SetAsset(asset);
                init.useLevelZone = false;
                init.classUseLevelZone = false;
                Combatant combatant = init.Create(group, false, positions[i]);
                if (combatant == null)
                {
                    throw new InvalidOperationException($"ORK could not create combatant {asset.Settings.EditorName}.");
                }

                combatant.Object.Spawn(positions[i], true, Vector3.zero, false, Vector3.one);
                tracked.Add(new TrackedCombatant(
                    combatant,
                    eventIds != null && i < eventIds.Count
                        ? eventIds[i]
                        : guardian ? $"guardian-f{floor}" : $"monster-f{floor}-{i}",
                    progressWeight,
                    guardian));
            }
        }

        [Serializable]
        private sealed class TrackedCombatant
        {
            public TrackedCombatant(Combatant combatant, string eventId, int progressWeight, bool isGuardian)
            {
                Combatant = combatant;
                EventId = eventId;
                ProgressWeight = progressWeight;
                IsGuardian = isGuardian;
            }

            public Combatant Combatant { get; }
            public string EventId { get; }
            public int ProgressWeight { get; }
            public bool IsGuardian { get; }
        }
    }
}
