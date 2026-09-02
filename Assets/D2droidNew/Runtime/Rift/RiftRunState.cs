using System;
using System.Collections.Generic;
using D2droidNew.Native;

namespace D2droidNew.Rift
{
    [Serializable]
    public sealed class D2ItemRewardPayload
    {
        public string treasureClass = string.Empty;
        public int monsterLevel;
        public int magicFind;
        public int kind;
        public string itemCode = string.Empty;
        public int quality;
        public int prefixId;
        public int suffixId;
        public int rarePrefixId0;
        public int rarePrefixId1;
        public int rarePrefixId2;
        public int rareSuffixId0;
        public int rareSuffixId1;
        public int rareSuffixId2;
        public int rarePrefixName;
        public int rareSuffixName;
        public int uniqueId;
        public int setId;
        public int qualityId;
        public int lowQualityId;
        public int autoPrefixId;
        public int sockets;
        public bool ethereal;
        public int quantity;
        public int itemLevel;
        public int itemSeedBits;

        public bool IsValid =>
            kind == 2 &&
            !string.IsNullOrWhiteSpace(itemCode) &&
            quality > 0 &&
            itemLevel > 0;

        public uint ItemSeed => unchecked((uint)itemSeedBits);

        public static D2ItemRewardPayload FromNative(
            D2ItemDropV2 drop,
            string treasureClass,
            int monsterLevel,
            int magicFind)
        {
            return new D2ItemRewardPayload
            {
                treasureClass = treasureClass ?? string.Empty,
                monsterLevel = monsterLevel,
                magicFind = magicFind,
                kind = drop.Kind,
                itemCode = drop.GetItemCode(),
                quality = drop.Quality,
                prefixId = drop.PrefixId,
                suffixId = drop.SuffixId,
                rarePrefixId0 = drop.RarePrefixId0,
                rarePrefixId1 = drop.RarePrefixId1,
                rarePrefixId2 = drop.RarePrefixId2,
                rareSuffixId0 = drop.RareSuffixId0,
                rareSuffixId1 = drop.RareSuffixId1,
                rareSuffixId2 = drop.RareSuffixId2,
                rarePrefixName = drop.RarePrefixName,
                rareSuffixName = drop.RareSuffixName,
                uniqueId = drop.UniqueId,
                setId = drop.SetId,
                qualityId = drop.QualityId,
                lowQualityId = drop.LowQualityId,
                autoPrefixId = drop.AutoPrefixId,
                sockets = drop.Sockets,
                ethereal = drop.Ethereal != 0,
                quantity = drop.Quantity,
                itemLevel = drop.ItemLevel,
                itemSeedBits = unchecked((int)drop.ItemSeed),
            };
        }

        public D2ItemRewardPayload Clone()
        {
            return (D2ItemRewardPayload)MemberwiseClone();
        }

        public bool HasSameIdentity(D2ItemRewardPayload other)
        {
            return other != null &&
                   string.Equals(treasureClass, other.treasureClass, StringComparison.Ordinal) &&
                   monsterLevel == other.monsterLevel &&
                   magicFind == other.magicFind &&
                   kind == other.kind &&
                   string.Equals(itemCode, other.itemCode, StringComparison.Ordinal) &&
                   quality == other.quality &&
                   prefixId == other.prefixId &&
                   suffixId == other.suffixId &&
                   rarePrefixId0 == other.rarePrefixId0 &&
                   rarePrefixId1 == other.rarePrefixId1 &&
                   rarePrefixId2 == other.rarePrefixId2 &&
                   rareSuffixId0 == other.rareSuffixId0 &&
                   rareSuffixId1 == other.rareSuffixId1 &&
                   rareSuffixId2 == other.rareSuffixId2 &&
                   rarePrefixName == other.rarePrefixName &&
                   rareSuffixName == other.rareSuffixName &&
                   uniqueId == other.uniqueId &&
                   setId == other.setId &&
                   qualityId == other.qualityId &&
                   lowQualityId == other.lowQualityId &&
                   autoPrefixId == other.autoPrefixId &&
                   sockets == other.sockets &&
                   ethereal == other.ethereal &&
                   quantity == other.quantity &&
                   itemLevel == other.itemLevel &&
                   itemSeedBits == other.itemSeedBits;
        }
    }

    public enum RiftRunPhase
    {
        Active = 0,
        GuardianSpawned = 1,
        GuardianDefeated = 2,
        RewardSettled = 3,
        Completed = 4,
    }

    [Serializable]
    public sealed class RiftRunState
    {
        public const int SchemaVersion = 1;
        public const int RequiredFloorCount = 2;
        public const int ProgressTarget = 100;
        public const int FloorOneExitProgress = 50;
        public const string RewardTreasureClass = "Act 1 Equip A";
        public const int RewardMonsterLevel = 25;
        public const int RewardMagicFind = 100;

        public int schemaVersion = SchemaVersion;
        public string runUid = string.Empty;
        public string mode = "Standard";
        public int runSeed;
        public int rank = 1;
        public int heroLevelAtStart = 1;
        public string[] themeSequence = { "dungeon-realms-dwarf", "dungeon-realms-crypt" };
        public string rulesetRevision = "g2-rules-v1";
        public string contentRevision = "g2-synty-v1";
        public int currentFloor = 1;
        public int progress;
        public RiftRunPhase phase = RiftRunPhase.Active;
        public bool guardianSpawned;
        public bool guardianDefeated;
        public bool rewardCacheSettled;
        public bool returnPortalUnlocked;
        public int rewardCacheCount;
        public int keystoneCount;
        public D2ItemRewardPayload rewardItem = new D2ItemRewardPayload();
        public int checkpointSequence;
        public int combatSequence;
        public int combatRngLow;
        public int combatRngHigh;
        public long updatedUtcTicks;
        public List<string> settledEventIds = new List<string>();

        public static RiftRunState Create(int seed, string uid = null)
        {
            var state = new RiftRunState
            {
                runUid = string.IsNullOrWhiteSpace(uid) ? Guid.NewGuid().ToString("N") : uid,
                runSeed = seed == 0 ? 1 : seed,
                updatedUtcTicks = DateTime.UtcNow.Ticks,
            };
            state.combatRngLow = unchecked((int)((uint)state.runSeed ^ 0x12345678u));
            state.combatRngHigh = unchecked((int)(((uint)state.runSeed * 0x9E3779B9u) ^ 0x0000029Au));
            if (state.combatRngLow == 0 && state.combatRngHigh == 0)
            {
                state.combatRngLow = 1;
            }
            state.Validate();
            return state;
        }

        public int DeriveFloorSeed(int floor)
        {
            if (floor < 1 || floor > RequiredFloorCount)
            {
                throw new ArgumentOutOfRangeException(nameof(floor));
            }

            unchecked
            {
                uint value = (uint)runSeed;
                value ^= (uint)floor * 0x9E3779B9u;
                value ^= 0xD2D20123u;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                value ^= value >> 16;
                return (int)(value & 0x7FFFFFFF);
            }
        }

        public uint DeriveRewardSeed()
        {
            unchecked
            {
                uint value = (uint)runSeed ^ 0xA17C4E2Du;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                value ^= value >> 16;
                return value == 0 ? 1u : value;
            }
        }

        public bool TryEnterFloor(int floor)
        {
            if (phase != RiftRunPhase.Active || floor < 1 || floor > RequiredFloorCount)
            {
                return false;
            }
            if (floor == 2 && (currentFloor != 1 || progress < FloorOneExitProgress))
            {
                return false;
            }
            if (floor < currentFloor)
            {
                return false;
            }

            currentFloor = floor;
            Touch();
            return true;
        }

        public bool TrySettleMonsterDeath(string eventId, int progressWeight)
        {
            if (phase != RiftRunPhase.Active || guardianSpawned || progressWeight <= 0 || !TryClaimEvent(eventId))
            {
                return false;
            }

            int floorLimit = currentFloor == 1 ? FloorOneExitProgress : ProgressTarget;
            progress = Math.Min(floorLimit, progress + progressWeight);
            Touch();
            return true;
        }

        public bool TrySpawnGuardian()
        {
            if (phase != RiftRunPhase.Active || currentFloor != RequiredFloorCount || progress < ProgressTarget)
            {
                return false;
            }

            guardianSpawned = true;
            phase = RiftRunPhase.GuardianSpawned;
            Touch();
            return true;
        }

        public bool TryDefeatGuardian(string eventId)
        {
            if (phase != RiftRunPhase.GuardianSpawned || !guardianSpawned || guardianDefeated || !TryClaimEvent(eventId))
            {
                return false;
            }

            guardianDefeated = true;
            phase = RiftRunPhase.GuardianDefeated;
            Touch();
            return true;
        }

        public bool TrySettleRewardCache(string settlementId, D2ItemRewardPayload rolledItem)
        {
            if (phase != RiftRunPhase.GuardianDefeated ||
                !guardianDefeated ||
                rewardCacheSettled ||
                rolledItem == null ||
                !rolledItem.IsValid ||
                !TryClaimEvent(settlementId))
            {
                return false;
            }

            rewardItem = rolledItem.Clone();
            rewardCacheSettled = true;
            rewardCacheCount = 1;
            keystoneCount = 1;
            returnPortalUnlocked = true;
            phase = RiftRunPhase.RewardSettled;
            Touch();
            return true;
        }

        public bool TryComplete()
        {
            if (phase != RiftRunPhase.RewardSettled || !rewardCacheSettled || !returnPortalUnlocked)
            {
                return false;
            }

            phase = RiftRunPhase.Completed;
            Touch();
            return true;
        }

        public void Checkpoint()
        {
            checkpointSequence++;
            Touch();
        }

        public void CommitCombatRng(uint low, uint high)
        {
            combatRngLow = unchecked((int)low);
            combatRngHigh = unchecked((int)high);
            combatSequence++;
            Touch();
        }

        public bool IsEventSettled(string eventId)
        {
            return !string.IsNullOrWhiteSpace(eventId) && settledEventIds.Contains(eventId);
        }

        public void Validate()
        {
            if (schemaVersion != SchemaVersion)
            {
                throw new InvalidOperationException($"Unsupported RiftRunState schema: {schemaVersion}.");
            }
            if (string.IsNullOrWhiteSpace(runUid))
            {
                throw new InvalidOperationException("RiftRunState requires a runUid.");
            }
            if (runSeed == 0)
            {
                throw new InvalidOperationException("RiftRunState requires a non-zero seed.");
            }
            if (currentFloor < 1 || currentFloor > RequiredFloorCount)
            {
                throw new InvalidOperationException($"Invalid floor: {currentFloor}.");
            }
            if (progress < 0 || progress > ProgressTarget)
            {
                throw new InvalidOperationException($"Invalid progress: {progress}.");
            }
            if (combatRngLow == 0 && combatRngHigh == 0)
            {
                combatRngLow = unchecked((int)((uint)runSeed ^ 0x12345678u));
                combatRngHigh = unchecked((int)(((uint)runSeed * 0x9E3779B9u) ^ 0x0000029Au));
                if (combatRngLow == 0 && combatRngHigh == 0)
                {
                    combatRngLow = 1;
                }
            }
            if (rewardCacheSettled && (!guardianDefeated || rewardCacheCount != 1 || keystoneCount != 1))
            {
                throw new InvalidOperationException("Reward settlement invariant failed.");
            }
            if (rewardCacheSettled && (rewardItem == null || !rewardItem.IsValid))
            {
                throw new InvalidOperationException("Reward settlement requires a valid libd2 item payload.");
            }
        }

        private bool TryClaimEvent(string eventId)
        {
            if (string.IsNullOrWhiteSpace(eventId) || settledEventIds.Contains(eventId))
            {
                return false;
            }
            settledEventIds.Add(eventId);
            return true;
        }

        private void Touch()
        {
            updatedUtcTicks = DateTime.UtcNow.Ticks;
            Validate();
        }
    }
}
