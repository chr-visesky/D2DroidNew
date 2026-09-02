using System.Runtime.InteropServices;
using D2droidNew.Native;
using D2droidNew.Rift;
using NUnit.Framework;

namespace D2droidNew.Tests.EditMode
{
    public sealed class G15NativeBoundaryTests
    {
        [Test]
        public void UpstreamItemAbiLayoutMatchesPinnedHeader()
        {
            Assert.That(Marshal.SizeOf<D2ItemDropV2>(), Is.EqualTo(52));
            Assert.That(Marshal.OffsetOf<D2ItemDropV2>(nameof(D2ItemDropV2.RarePrefixId0)).ToInt32(), Is.EqualTo(10));
            Assert.That(Marshal.OffsetOf<D2ItemDropV2>(nameof(D2ItemDropV2.RareSuffixId0)).ToInt32(), Is.EqualTo(16));
            Assert.That(Marshal.OffsetOf<D2ItemDropV2>(nameof(D2ItemDropV2.UniqueId)).ToInt32(), Is.EqualTo(26));
            Assert.That(Marshal.OffsetOf<D2ItemDropV2>(nameof(D2ItemDropV2.Sockets)).ToInt32(), Is.EqualTo(36));
            Assert.That(Marshal.OffsetOf<D2ItemDropV2>(nameof(D2ItemDropV2.Quantity)).ToInt32(), Is.EqualTo(40));
            Assert.That(Marshal.OffsetOf<D2ItemDropV2>(nameof(D2ItemDropV2.ItemSeed)).ToInt32(), Is.EqualTo(48));
        }

        [Test]
        public void ProjectRulesContractsKeepBuildAndMutableCombatStateSeparate()
        {
            Assert.That(Marshal.SizeOf<D2StatAtom>(), Is.EqualTo(16));
            Assert.That(Marshal.SizeOf<D2BuildSnapshotHeader>(), Is.EqualTo(48));
            Assert.That(Marshal.SizeOf<D2CombatStateHeader>(), Is.EqualTo(48));
            Assert.That(Marshal.SizeOf<D2AttackContextHeader>(), Is.EqualTo(56));
        }

        [Test]
        public void UnityLoadsPinnedWindowsItemPlugin()
        {
            bool available = D2ItemNative.TryGetAbiVersion(out uint version, out string error);

            Assert.That(available, Is.True, error);
            Assert.That(version, Is.EqualTo(D2ItemNative.RequiredAbiVersion));
        }

        [Test]
        public void Libd2TreasureClassRollIsDeterministicAndReturnsAnItemIdentity()
        {
            const uint seed = 0x21A1D2u;
            Assert.That(
                D2ItemNative.TryRoll(
                    seed,
                    RiftRunState.RewardTreasureClass,
                    RiftRunState.RewardMonsterLevel,
                    RiftRunState.RewardMagicFind,
                    out D2ItemDropV2[] first,
                    out string firstError),
                Is.True, firstError);
            Assert.That(
                D2ItemNative.TryRoll(
                    seed,
                    RiftRunState.RewardTreasureClass,
                    RiftRunState.RewardMonsterLevel,
                    RiftRunState.RewardMagicFind,
                    out D2ItemDropV2[] replay,
                    out string replayError),
                Is.True, replayError);

            Assert.That(first, Has.Length.EqualTo(1));
            Assert.That(replay, Has.Length.EqualTo(first.Length));
            Assert.That(first[0].Kind, Is.EqualTo(2));
            Assert.That(first[0].GetItemCode(), Is.Not.Empty);
            Assert.That(replay[0].GetItemCode(), Is.EqualTo(first[0].GetItemCode()));
            Assert.That(replay[0].Quality, Is.EqualTo(first[0].Quality));
            Assert.That(replay[0].ItemSeed, Is.EqualTo(first[0].ItemSeed));
        }

        [Test]
        public void ProjectRulesAbiLayoutsMatchPinnedHeader()
        {
            Assert.That(Marshal.SizeOf<D2SkillLevelV1>(), Is.EqualTo(4));
            Assert.That(Marshal.SizeOf<D2ElementalCastRequestV1>(), Is.EqualTo(24));
            Assert.That(Marshal.SizeOf<D2ElementalCastResultV1>(), Is.EqualTo(40));
            Assert.That(Marshal.SizeOf<D2BasicAttackRequestV1>(), Is.EqualTo(52));
            Assert.That(Marshal.SizeOf<D2BasicAttackResultV1>(), Is.EqualTo(48));
        }

        [Test]
        public void UnityLoadsProjectRulesPluginAndMatchesP4Golden()
        {
            Assert.That(D2RulesNative.TryGetAbiVersion(out uint version, out string abiError), Is.True, abiError);
            Assert.That(version, Is.EqualTo(D2RulesNative.RequiredAbiVersion));
            Assert.That(D2RulesNative.TryRunP4Golden(out D2RulesP4Golden golden, out string error), Is.True, error);

            Assert.That(golden.ItemStats, Has.Length.EqualTo(5));
            AssertAtom(golden.ItemStats[0], 0, 0, 8);
            AssertAtom(golden.ItemStats[1], 135, 0, 50);
            AssertAtom(golden.ItemStats[2], 136, 0, 20);
            AssertAtom(golden.ItemStats[3], 18, 0, 68);
            AssertAtom(golden.ItemStats[4], 17, 0, 68);

            Assert.That(golden.Fireball.Element, Is.EqualTo(1));
            Assert.That(golden.Fireball.DamageMin, Is.EqualTo(3656));
            Assert.That(golden.Fireball.DamageMax, Is.EqualTo(4078));
            Assert.That(golden.Fireball.RolledDamage, Is.EqualTo(3838));
            Assert.That(golden.Fireball.AppliedDamage, Is.EqualTo(1919));
            Assert.That(golden.Fireball.RngLow, Is.EqualTo(0x03ba0cf2));
            Assert.That(golden.Fireball.RngHigh, Is.EqualTo(0x0797ca94));

            Assert.That(golden.Attack.Hit, Is.EqualTo(1));
            Assert.That(golden.Attack.ChanceToHit, Is.EqualTo(60));
            Assert.That(golden.Attack.RawDamage, Is.EqualTo(40));
            Assert.That(golden.Attack.AppliedDamage, Is.EqualTo(29));
            Assert.That(golden.Attack.RngLow, Is.EqualTo(0xc437e0ce));
            Assert.That(golden.Attack.RngHigh, Is.EqualTo(0x018ded5d));
        }

        private static void AssertAtom(D2StatAtom atom, int stat, int layer, int value)
        {
            Assert.That(atom.StatId, Is.EqualTo(stat));
            Assert.That(atom.Layer, Is.EqualTo(layer));
            Assert.That(atom.Value, Is.EqualTo(value));
            Assert.That(atom.SourceKind, Is.EqualTo(D2StatSourceKind.Equipment));
            Assert.That(atom.SourceIndex, Is.Zero);
        }
    }
}
