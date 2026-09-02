using System;
using System.IO;
using D2droidNew.Native;
using D2droidNew.Rift;
using NUnit.Framework;
using UnityEngine;

namespace D2droidNew.Tests.EditMode
{
    public sealed class G2RiftRunStateTests
    {
        [Test]
        public void FloorSeedsAreDeterministicDistinctAndRunScoped()
        {
            RiftRunState first = RiftRunState.Create(123456, "run-a");
            RiftRunState same = RiftRunState.Create(123456, "run-b");
            RiftRunState other = RiftRunState.Create(654321, "run-c");

            Assert.That(first.DeriveFloorSeed(1), Is.EqualTo(same.DeriveFloorSeed(1)));
            Assert.That(first.DeriveFloorSeed(2), Is.EqualTo(same.DeriveFloorSeed(2)));
            Assert.That(first.DeriveFloorSeed(1), Is.Not.EqualTo(first.DeriveFloorSeed(2)));
            Assert.That(first.DeriveFloorSeed(1), Is.Not.EqualTo(other.DeriveFloorSeed(1)));
        }

        [Test]
        public void StandardRunRequiresTwoFloorsAndSettlesEveryEventOnce()
        {
            RiftRunState state = RiftRunState.Create(20260901, "g2-loop");

            Assert.That(state.TryEnterFloor(2), Is.False);
            for (int i = 0; i < 5; i++)
            {
                Assert.That(state.TrySettleMonsterDeath($"monster-f1-{i}", 10), Is.True);
            }
            Assert.That(state.progress, Is.EqualTo(RiftRunState.FloorOneExitProgress));
            Assert.That(state.TrySettleMonsterDeath("monster-f1-4", 10), Is.False);
            Assert.That(state.TryEnterFloor(2), Is.True);

            for (int i = 0; i < 5; i++)
            {
                Assert.That(state.TrySettleMonsterDeath($"monster-f2-{i}", 10), Is.True);
            }
            Assert.That(state.progress, Is.EqualTo(RiftRunState.ProgressTarget));
            Assert.That(state.TrySpawnGuardian(), Is.True);
            Assert.That(state.TrySpawnGuardian(), Is.False);
            Assert.That(state.TryDefeatGuardian("guardian-f2"), Is.True);
            Assert.That(state.TryDefeatGuardian("guardian-f2"), Is.False);
            D2ItemRewardPayload reward = CreateRewardPayload(state.DeriveRewardSeed());
            Assert.That(state.TrySettleRewardCache("reward-g2-loop", reward), Is.True);
            Assert.That(state.TrySettleRewardCache("reward-g2-loop", reward), Is.False);
            Assert.That(state.rewardCacheCount, Is.EqualTo(1));
            Assert.That(state.keystoneCount, Is.EqualTo(1));
            Assert.That(state.rewardItem.HasSameIdentity(reward), Is.True);
            Assert.That(state.TryComplete(), Is.True);
            Assert.That(state.phase, Is.EqualTo(RiftRunPhase.Completed));
        }

        [Test]
        public void NativeAttackAdvancesPersistedRngAndSaveRoundTrips()
        {
            RiftRunState state = RiftRunState.Create(77, "g2-save");
            var request = D2BasicAttackRequestV1.Golden();
            request.RngLow = unchecked((uint)state.combatRngLow);
            request.RngHigh = unchecked((uint)state.combatRngHigh);

            Assert.That(
                D2RulesNative.TryResolveBasicAttack(request, out D2BasicAttackResultV1 result, out string error),
                Is.True, error);
            state.CommitCombatRng(result.RngLow, result.RngHigh);
            Assert.That(state.combatSequence, Is.EqualTo(1));

            string savePath = Path.Combine(
                Path.GetTempPath(), "D2droidNew", $"g2-{Guid.NewGuid():N}.json");
            var store = new RiftRunStore(savePath);
            try
            {
                store.Save(state);
                RiftRunState restored = store.Load();
                Assert.That(restored.runUid, Is.EqualTo(state.runUid));
                Assert.That(restored.runSeed, Is.EqualTo(state.runSeed));
                Assert.That(restored.combatSequence, Is.EqualTo(state.combatSequence));
                Assert.That(restored.combatRngLow, Is.EqualTo(state.combatRngLow));
                Assert.That(restored.combatRngHigh, Is.EqualTo(state.combatRngHigh));
                Assert.That(restored.checkpointSequence, Is.EqualTo(1));
            }
            finally
            {
                store.Delete();
            }
        }

        [Test]
        public void SettledLibd2RewardIdentityRoundTripsWithoutLosingSeedBits()
        {
            RiftRunState state = RiftRunState.Create(1701, "g2-reward-save");
            for (int i = 0; i < 5; i++) state.TrySettleMonsterDeath($"f1-{i}", 10);
            state.TryEnterFloor(2);
            for (int i = 0; i < 5; i++) state.TrySettleMonsterDeath($"f2-{i}", 10);
            state.TrySpawnGuardian();
            state.TryDefeatGuardian("guardian");
            D2ItemRewardPayload reward = CreateRewardPayload(0xF1234567u);
            Assert.That(state.TrySettleRewardCache("reward", reward), Is.True);

            string savePath = Path.Combine(
                Path.GetTempPath(), "D2droidNew", $"g2-reward-{Guid.NewGuid():N}.json");
            var store = new RiftRunStore(savePath);
            try
            {
                store.Save(state);
                RiftRunState restored = store.Load();
                Assert.That(restored.rewardItem.IsValid, Is.True);
                Assert.That(restored.rewardItem.HasSameIdentity(reward), Is.True);
                Assert.That(restored.rewardItem.ItemSeed, Is.EqualTo(0xF1234567u));

                D2ItemRewardPayload differentRareIdentity = restored.rewardItem.Clone();
                differentRareIdentity.rareSuffixId2++;
                Assert.That(
                    restored.rewardItem.HasSameIdentity(differentRareIdentity),
                    Is.False,
                    "Rare-affix identity loss must not be accepted as the same libd2 item.");
            }
            finally
            {
                store.Delete();
            }
        }

        [Test]
        public void InterruptedSaveRecoversNewestValidCheckpointFromTemporarySlot()
        {
            string savePath = Path.Combine(
                Path.GetTempPath(), "D2droidNew", $"g2-interrupted-{Guid.NewGuid():N}.json");
            var store = new RiftRunStore(savePath);
            try
            {
                RiftRunState state = RiftRunState.Create(314159, "g2-interrupted");
                store.Save(state);
                Assert.That(state.TrySettleMonsterDeath("newer-event", 10), Is.True);
                state.Checkpoint();
                File.WriteAllText(savePath + ".tmp", JsonUtility.ToJson(state, true));

                RiftRunState restored = store.Load();
                Assert.That(restored.progress, Is.EqualTo(10));
                Assert.That(restored.IsEventSettled("newer-event"), Is.True);
                Assert.That(restored.checkpointSequence, Is.EqualTo(2));
                Assert.That(File.Exists(savePath), Is.True);
                Assert.That(File.Exists(savePath + ".tmp"), Is.False);
            }
            finally
            {
                store.Delete();
            }
        }

        [Test]
        public void CorruptPrimaryRecoversValidBackupWithoutAdvancingCheckpoint()
        {
            string savePath = Path.Combine(
                Path.GetTempPath(), "D2droidNew", $"g2-backup-{Guid.NewGuid():N}.json");
            var store = new RiftRunStore(savePath);
            try
            {
                RiftRunState state = RiftRunState.Create(271828, "g2-backup");
                store.Save(state);
                File.Copy(savePath, savePath + ".bak", true);
                File.WriteAllText(savePath, "{ not-valid-json");

                RiftRunState restored = store.Load();
                Assert.That(restored.runUid, Is.EqualTo("g2-backup"));
                Assert.That(restored.checkpointSequence, Is.EqualTo(1));
                Assert.That(File.Exists(savePath + ".bak"), Is.False);
                Assert.DoesNotThrow(() => JsonUtility.FromJson<RiftRunState>(File.ReadAllText(savePath)));
            }
            finally
            {
                store.Delete();
            }
        }

        private static D2ItemRewardPayload CreateRewardPayload(uint itemSeed)
        {
            return new D2ItemRewardPayload
            {
                treasureClass = RiftRunState.RewardTreasureClass,
                monsterLevel = RiftRunState.RewardMonsterLevel,
                magicFind = RiftRunState.RewardMagicFind,
                kind = 2,
                itemCode = "cap",
                quality = 4,
                prefixId = 12,
                suffixId = 34,
                rarePrefixId0 = 101,
                rarePrefixId1 = 102,
                rarePrefixId2 = 103,
                rareSuffixId0 = 201,
                rareSuffixId1 = 202,
                rareSuffixId2 = 203,
                rarePrefixName = 301,
                rareSuffixName = 302,
                qualityId = 4,
                lowQualityId = 2,
                autoPrefixId = 44,
                sockets = 2,
                ethereal = true,
                quantity = 1,
                itemLevel = RiftRunState.RewardMonsterLevel,
                itemSeedBits = unchecked((int)itemSeed),
            };
        }
    }
}
