using System;
using System.Linq;
using GamingIsLove.ORKFramework;

namespace D2droidNew.Rift
{
    /// <summary>
    /// Narrow projection from libd2's immutable reward identity into ORK's
    /// existing item inventory. This is deliberately not a loot or inventory
    /// runtime: libd2 owns the roll, RiftRunState owns recovery, and ORK owns
    /// storage and item instances.
    /// </summary>
    public static class G2OrkRewardInventoryAdapter
    {
        public const string ItemAssetName = "G2 D2 Rolled Reward";

        private const int PayloadSchemaVersion = 2;
        private const string PayloadSchemaKey = "d2_payload_schema";
        private const string RunUidKey = "d2_run_uid";
        private const string TreasureClassKey = "d2_treasure_class";
        private const string MonsterLevelKey = "d2_monster_level";
        private const string MagicFindKey = "d2_magic_find";
        private const string ItemCodeKey = "d2_item_code";
        private const string KindKey = "d2_kind";
        private const string QualityKey = "d2_quality";
        private const string PrefixKey = "d2_prefix_id";
        private const string SuffixKey = "d2_suffix_id";
        private const string RarePrefix0Key = "d2_rare_prefix_id_0";
        private const string RarePrefix1Key = "d2_rare_prefix_id_1";
        private const string RarePrefix2Key = "d2_rare_prefix_id_2";
        private const string RareSuffix0Key = "d2_rare_suffix_id_0";
        private const string RareSuffix1Key = "d2_rare_suffix_id_1";
        private const string RareSuffix2Key = "d2_rare_suffix_id_2";
        private const string RarePrefixNameKey = "d2_rare_prefix_name";
        private const string RareSuffixNameKey = "d2_rare_suffix_name";
        private const string UniqueKey = "d2_unique_id";
        private const string SetKey = "d2_set_id";
        private const string QualityIdKey = "d2_quality_id";
        private const string LowQualityIdKey = "d2_low_quality_id";
        private const string AutoPrefixIdKey = "d2_auto_prefix_id";
        private const string SocketsKey = "d2_sockets";
        private const string EtherealKey = "d2_ethereal";
        private const string QuantityKey = "d2_quantity";
        private const string ItemLevelKey = "d2_item_level";
        private const string ItemSeedKey = "d2_item_seed_bits";

        public static string RewardGuid(string runUid)
        {
            if (string.IsNullOrWhiteSpace(runUid))
            {
                throw new ArgumentException("A run UID is required.", nameof(runUid));
            }
            return "g2-libd2-reward-" + runUid;
        }

        public static bool TryEnsure(
            Combatant owner,
            RiftRunState state,
            out ItemShortcut shortcut,
            out string error)
        {
            shortcut = null;
            error = string.Empty;
            if (owner == null || owner.Inventory == null)
            {
                error = "ORK reward projection requires an initialized combatant inventory.";
                return false;
            }
            if (state == null || !state.rewardCacheSettled || state.rewardItem == null || !state.rewardItem.IsValid)
            {
                error = "ORK reward projection requires a settled, valid libd2 reward payload.";
                return false;
            }

            string guid = RewardGuid(state.runUid);
            ItemShortcut existing = owner.Inventory.Items.Get(guid);
            if (existing != null)
            {
                if (!Matches(existing, state))
                {
                    error = $"ORK reward GUID {guid} exists with a different libd2 identity.";
                    return false;
                }
                shortcut = existing;
                return true;
            }

            ItemAsset asset = ORK.Items.Find(ItemAssetName);
            if (asset == null)
            {
                error = $"ORK item asset '{ItemAssetName}' is not configured.";
                return false;
            }

            var created = new ItemShortcut(asset.Settings, 1)
            {
                GUID = guid,
            };
            WriteVariables(created, state);
            if (!owner.Inventory.Add(created, false, false, true))
            {
                error = "ORK rejected the libd2 reward item (inventory capacity or item configuration).";
                return false;
            }

            shortcut = owner.Inventory.Items.Get(guid) ?? created;
            if (!Matches(shortcut, state))
            {
                error = "ORK accepted the reward but did not preserve its libd2 identity variables.";
                shortcut = null;
                return false;
            }
            return true;
        }

        public static int CountForRun(Combatant owner, string runUid)
        {
            if (owner?.Inventory?.Items == null || string.IsNullOrWhiteSpace(runUid))
            {
                return 0;
            }
            string guid = RewardGuid(runUid);
            return owner.Inventory.Items.GetAll().Count(item => item != null && item.GUID == guid);
        }

        public static bool Matches(ItemShortcut shortcut, RiftRunState state)
        {
            if (shortcut == null || state?.rewardItem == null || shortcut.GUID != RewardGuid(state.runUid))
            {
                return false;
            }

            D2ItemRewardPayload reward = state.rewardItem;
            return shortcut.Quantity == 1 &&
                   shortcut.Variables.GetInt(PayloadSchemaKey) == PayloadSchemaVersion &&
                   shortcut.Variables.GetString(RunUidKey) == state.runUid &&
                   shortcut.Variables.GetString(TreasureClassKey) == reward.treasureClass &&
                   shortcut.Variables.GetInt(MonsterLevelKey) == reward.monsterLevel &&
                   shortcut.Variables.GetInt(MagicFindKey) == reward.magicFind &&
                   shortcut.Variables.GetString(ItemCodeKey) == reward.itemCode &&
                   shortcut.Variables.GetInt(KindKey) == reward.kind &&
                   shortcut.Variables.GetInt(QualityKey) == reward.quality &&
                   shortcut.Variables.GetInt(PrefixKey) == reward.prefixId &&
                   shortcut.Variables.GetInt(SuffixKey) == reward.suffixId &&
                   shortcut.Variables.GetInt(RarePrefix0Key) == reward.rarePrefixId0 &&
                   shortcut.Variables.GetInt(RarePrefix1Key) == reward.rarePrefixId1 &&
                   shortcut.Variables.GetInt(RarePrefix2Key) == reward.rarePrefixId2 &&
                   shortcut.Variables.GetInt(RareSuffix0Key) == reward.rareSuffixId0 &&
                   shortcut.Variables.GetInt(RareSuffix1Key) == reward.rareSuffixId1 &&
                   shortcut.Variables.GetInt(RareSuffix2Key) == reward.rareSuffixId2 &&
                   shortcut.Variables.GetInt(RarePrefixNameKey) == reward.rarePrefixName &&
                   shortcut.Variables.GetInt(RareSuffixNameKey) == reward.rareSuffixName &&
                   shortcut.Variables.GetInt(UniqueKey) == reward.uniqueId &&
                   shortcut.Variables.GetInt(SetKey) == reward.setId &&
                   shortcut.Variables.GetInt(QualityIdKey) == reward.qualityId &&
                   shortcut.Variables.GetInt(LowQualityIdKey) == reward.lowQualityId &&
                   shortcut.Variables.GetInt(AutoPrefixIdKey) == reward.autoPrefixId &&
                   shortcut.Variables.GetInt(SocketsKey) == reward.sockets &&
                   shortcut.Variables.GetBool(EtherealKey) == reward.ethereal &&
                   shortcut.Variables.GetInt(QuantityKey) == reward.quantity &&
                   shortcut.Variables.GetInt(ItemLevelKey) == reward.itemLevel &&
                   shortcut.Variables.GetInt(ItemSeedKey) == reward.itemSeedBits;
        }

        private static void WriteVariables(ItemShortcut shortcut, RiftRunState state)
        {
            D2ItemRewardPayload reward = state.rewardItem;
            shortcut.Variables.Set(PayloadSchemaKey, PayloadSchemaVersion);
            shortcut.Variables.Set(RunUidKey, state.runUid);
            shortcut.Variables.Set(TreasureClassKey, reward.treasureClass);
            shortcut.Variables.Set(MonsterLevelKey, reward.monsterLevel);
            shortcut.Variables.Set(MagicFindKey, reward.magicFind);
            shortcut.Variables.Set(ItemCodeKey, reward.itemCode);
            shortcut.Variables.Set(KindKey, reward.kind);
            shortcut.Variables.Set(QualityKey, reward.quality);
            shortcut.Variables.Set(PrefixKey, reward.prefixId);
            shortcut.Variables.Set(SuffixKey, reward.suffixId);
            shortcut.Variables.Set(RarePrefix0Key, reward.rarePrefixId0);
            shortcut.Variables.Set(RarePrefix1Key, reward.rarePrefixId1);
            shortcut.Variables.Set(RarePrefix2Key, reward.rarePrefixId2);
            shortcut.Variables.Set(RareSuffix0Key, reward.rareSuffixId0);
            shortcut.Variables.Set(RareSuffix1Key, reward.rareSuffixId1);
            shortcut.Variables.Set(RareSuffix2Key, reward.rareSuffixId2);
            shortcut.Variables.Set(RarePrefixNameKey, reward.rarePrefixName);
            shortcut.Variables.Set(RareSuffixNameKey, reward.rareSuffixName);
            shortcut.Variables.Set(UniqueKey, reward.uniqueId);
            shortcut.Variables.Set(SetKey, reward.setId);
            shortcut.Variables.Set(QualityIdKey, reward.qualityId);
            shortcut.Variables.Set(LowQualityIdKey, reward.lowQualityId);
            shortcut.Variables.Set(AutoPrefixIdKey, reward.autoPrefixId);
            shortcut.Variables.Set(SocketsKey, reward.sockets);
            shortcut.Variables.Set(EtherealKey, reward.ethereal);
            shortcut.Variables.Set(QuantityKey, reward.quantity);
            shortcut.Variables.Set(ItemLevelKey, reward.itemLevel);
            shortcut.Variables.Set(ItemSeedKey, reward.itemSeedBits);
        }
    }
}
