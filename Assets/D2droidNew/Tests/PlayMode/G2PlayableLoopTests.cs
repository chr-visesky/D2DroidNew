using System;
using System.Collections;
using System.IO;
using D2droidNew.Rift;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace D2droidNew.Tests.PlayMode
{
    public sealed class G2PlayableLoopTests
    {
        private string savePath;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            savePath = Path.Combine(
                Application.temporaryCachePath,
                $"d2droidnew-g2-playmode-{Guid.NewGuid():N}.json");
            new RiftRunStore(savePath).Delete();
            G2Session.StorePathOverride = savePath;
            yield return SceneManager.LoadSceneAsync(G2Session.CampSceneName, LoadSceneMode.Single);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            G2Session session = UnityEngine.Object.FindFirstObjectByType<G2Session>();
            if (session != null)
            {
                UnityEngine.Object.Destroy(session.gameObject);
                yield return null;
            }
            G2Session.StorePathOverride = null;
            new RiftRunStore(savePath).Delete();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator CampToTwoFloorsGuardianNativeRewardOrkInventoryAndCampUsesRealRuntimeOwners()
        {
            yield return WaitFor(
                () => UnityEngine.Object.FindFirstObjectByType<G2CampController>() != null,
                15f, "G2 camp controller did not load.");
            AssertNoMissingRuntimeScripts("initial camp");

            G2CampController camp = UnityEngine.Object.FindFirstObjectByType<G2CampController>();
            Transform gateAnchor = GameObject.Find("G2 Anchor - main-gate - HubEntrance")?.transform;
            Transform riftAnchor = GameObject.Find("G2 Anchor - rift-obelisk - RiftObelisk")?.transform;
            Assert.That(gateAnchor, Is.Not.Null, "The fixed GeNa Hub entrance anchor is missing.");
            Assert.That(riftAnchor, Is.Not.Null, "The fixed GeNa Rift obelisk anchor is missing.");

            float blueprintDistance = Vector3.Distance(gateAnchor.position, riftAnchor.position);
            Assert.That(blueprintDistance, Is.InRange(35f, 55f),
                "The fixed Hub no longer preserves the authored south-gate-to-north-obelisk traversal.");
            Assert.That(camp.DistanceToObelisk(), Is.EqualTo(blueprintDistance).Within(0.25f),
                "The camp controller is not bound to the generated Hub entrance and Rift anchors.");
            camp.EnterStandardRift();

            yield return WaitFor(
                () => SceneManager.GetActiveScene().name == G2Session.RiftSceneName,
                20f, "The camp obelisk did not enter G2Rift.");
            yield return WaitFor(
                () =>
                {
                    G2OrkCombatBridge candidate = UnityEngine.Object.FindFirstObjectByType<G2OrkCombatBridge>();
                    return candidate != null && candidate.Ready && candidate.TryGetNearestEnemyPosition(out _);
                },
                40f, "Dungeon Architect/ORK did not produce the first-floor encounter.");
            AssertNoMissingRuntimeScripts("first Rift floor");

            G2RiftController rift = UnityEngine.Object.FindFirstObjectByType<G2RiftController>();
            G2OrkCombatBridge combat = UnityEngine.Object.FindFirstObjectByType<G2OrkCombatBridge>();
            RiftRunState state = G2Session.Instance.State;
            Assert.That(rift, Is.Not.Null);
            Assert.That(combat, Is.Not.Null);
            Assert.That(state.currentFloor, Is.EqualTo(1));
            AssertHeroIsOnDungeonArchitectNavMesh(combat, "first floor");

            yield return DefeatUntilProgress(rift, combat, RiftRunState.FloorOneExitProgress, 900);
            Assert.That(state.progress, Is.EqualTo(RiftRunState.FloorOneExitProgress));
            rift.EnterNextFloor();
            Assert.That(state.currentFloor, Is.EqualTo(2));
            AssertHeroIsOnDungeonArchitectNavMesh(combat, "second floor");

            yield return WaitFor(
                () => combat.TryGetNearestEnemyPosition(out _),
                20f, "ORK did not spawn the second-floor encounter.");
            yield return DefeatUntilProgress(rift, combat, RiftRunState.ProgressTarget, 900);
            yield return WaitFor(
                () => state.phase == RiftRunPhase.GuardianSpawned && combat.TryGetNearestEnemyPosition(out _),
                20f, "ORK did not spawn the Rift Guardian.");
            yield return DefeatGuardian(rift, combat, state, 900);

            Assert.That(state.phase, Is.EqualTo(RiftRunPhase.GuardianDefeated));
            rift.OpenRewardCache();
            Assert.That(state.phase, Is.EqualTo(RiftRunPhase.RewardSettled));
            Assert.That(state.rewardCacheCount, Is.EqualTo(1));
            Assert.That(state.keystoneCount, Is.EqualTo(1));
            Assert.That(state.returnPortalUnlocked, Is.True);
            Assert.That(state.rewardItem.IsValid, Is.True);
            Assert.That(
                G2OrkRewardInventoryAdapter.CountForRun(combat.Hero, state.runUid),
                Is.EqualTo(1),
                "The libd2 reward was not projected into ORK's player inventory.");
            Assert.That(
                G2OrkRewardInventoryAdapter.TryEnsure(
                    combat.Hero, state, out var projectedReward, out string projectionError),
                Is.True,
                projectionError);
            Assert.That(
                G2OrkRewardInventoryAdapter.Matches(projectedReward, state),
                Is.True,
                "ORK did not preserve the complete libd2 reward identity.");
            rift.OpenRewardCache();
            Assert.That(
                G2OrkRewardInventoryAdapter.CountForRun(combat.Hero, state.runUid),
                Is.EqualTo(1),
                "Opening the settled reward cache duplicated the ORK item instance.");

            rift.ReturnToCamp();
            yield return WaitFor(
                () => SceneManager.GetActiveScene().name == G2Session.CampSceneName,
                20f, "The reward return portal did not return to camp.");
            AssertNoMissingRuntimeScripts("returned camp");

            yield return WaitFor(
                () =>
                {
                    G2OrkCombatBridge campCombat = UnityEngine.Object.FindFirstObjectByType<G2OrkCombatBridge>();
                    return campCombat != null && campCombat.Ready &&
                           G2OrkRewardInventoryAdapter.CountForRun(campCombat.Hero, state.runUid) == 1;
                },
                20f, "The camp did not recover the settled ORK reward exactly once.");

            G2OrkCombatBridge recoveredCampCombat = UnityEngine.Object.FindFirstObjectByType<G2OrkCombatBridge>();
            Assert.That(
                G2OrkRewardInventoryAdapter.TryEnsure(
                    recoveredCampCombat.Hero, state, out var recoveredReward, out string recoveryError),
                Is.True,
                recoveryError);
            Assert.That(
                G2OrkRewardInventoryAdapter.Matches(recoveredReward, state),
                Is.True,
                "The camp recovery changed the persisted libd2 reward identity.");

            Assert.That(state.phase, Is.EqualTo(RiftRunPhase.Completed));
            RiftRunState restored = new RiftRunStore(savePath).Load();
            Assert.That(restored.phase, Is.EqualTo(RiftRunPhase.Completed));
            Assert.That(restored.rewardCacheCount, Is.EqualTo(1));
            Assert.That(restored.keystoneCount, Is.EqualTo(1));
            Assert.That(restored.rewardItem.IsValid, Is.True);
            Assert.That(restored.rewardItem.HasSameIdentity(state.rewardItem), Is.True);
            Assert.That(restored.settledEventIds, Has.Count.EqualTo(12));
        }

        private static void AssertHeroIsOnDungeonArchitectNavMesh(
            G2OrkCombatBridge combat,
            string phase)
        {
            Assert.That(combat.HeroObject, Is.Not.Null, $"ORK hero is missing on the {phase}.");
            NavMeshAgent agent = combat.HeroObject.GetComponent<NavMeshAgent>();
            Assert.That(agent, Is.Not.Null, $"ORK hero has no NavMeshAgent on the {phase}.");
            Assert.That(agent.isOnNavMesh, Is.True,
                $"ORK hero did not spawn on Dungeon Architect navigation on the {phase}.");
        }

        private static void AssertNoMissingRuntimeScripts(string phase)
        {
            var missing = new System.Collections.Generic.List<string>();
            for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
            {
                Scene scene = SceneManager.GetSceneAt(sceneIndex);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform transform in root.GetComponentsInChildren<Transform>(true))
                    {
                        int count = 0;
                        foreach (Component component in transform.GetComponents<Component>())
                        {
                            if (component == null)
                            {
                                count++;
                            }
                        }
                        if (count > 0)
                        {
                            missing.Add($"{HierarchyPath(transform)} ({count})");
                        }
                    }
                }
            }

            Assert.That(missing, Is.Empty,
                $"Missing runtime scripts during {phase}: {string.Join(", ", missing)}");
        }

        private static string HierarchyPath(Transform transform)
        {
            var parts = new System.Collections.Generic.Stack<string>();
            for (Transform current = transform; current != null; current = current.parent)
            {
                parts.Push(current.name);
            }
            return string.Join("/", parts);
        }

        private static IEnumerator DefeatUntilProgress(
            G2RiftController rift,
            G2OrkCombatBridge combat,
            int target,
            int frameBudget)
        {
            while (G2Session.Instance.State.progress < target && frameBudget-- > 0)
            {
                if (combat.TryGetNearestEnemyPosition(out Vector3 enemyPosition))
                {
                    combat.SetHeroPosition(enemyPosition + new Vector3(0f, 0f, 1.2f));
                    rift.Attack();
                }
                yield return null;
            }
            Assert.That(frameBudget, Is.GreaterThan(0), $"Progress did not reach {target} within the frame budget.");
        }

        private static IEnumerator DefeatGuardian(
            G2RiftController rift,
            G2OrkCombatBridge combat,
            RiftRunState state,
            int frameBudget)
        {
            while (state.phase == RiftRunPhase.GuardianSpawned && frameBudget-- > 0)
            {
                if (combat.TryGetNearestEnemyPosition(out Vector3 enemyPosition))
                {
                    combat.SetHeroPosition(enemyPosition + new Vector3(0f, 0f, 1.2f));
                    rift.Attack();
                }
                yield return null;
            }
            Assert.That(frameBudget, Is.GreaterThan(0), "Guardian was not defeated within the frame budget.");
        }

        private static IEnumerator WaitFor(Func<bool> predicate, float timeoutSeconds, string failureMessage)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.That(predicate(), Is.True, failureMessage);
        }
    }
}
