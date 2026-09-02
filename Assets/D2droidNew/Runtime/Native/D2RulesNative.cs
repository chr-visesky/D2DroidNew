using System;
using System.Runtime.InteropServices;

namespace D2droidNew.Native
{
    public static class D2RulesNative
    {
        public const uint RequiredAbiVersion = 1;
        public const int Ok = 0;
        public const int BufferTooSmall = -3;
        private const string LibraryName = "d2rules";

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern uint d2rules_abi_version();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern IntPtr d2rules_create(out int errorCode);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern void d2rules_destroy(IntPtr context);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int d2rules_materialize_item_stats_v1(
            IntPtr context,
            ref D2ItemDropV2 drop,
            IntPtr stats,
            uint statCapacity,
            out uint requiredStatCount);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int d2rules_elemental_cast_v1(
            IntPtr context,
            ref D2ElementalCastRequestV1 request,
            [In] D2SkillLevelV1[] hardLevels,
            uint hardLevelCount,
            out D2ElementalCastResultV1 result);

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl)]
        private static extern int d2rules_basic_attack_v1(
            IntPtr context,
            ref D2BasicAttackRequestV1 request,
            out D2BasicAttackResultV1 result);

        public static bool TryGetAbiVersion(out uint version, out string error)
        {
            version = 0;
            error = string.Empty;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || (UNITY_ANDROID && !UNITY_EDITOR)
            try
            {
                version = d2rules_abi_version();
                if (version != RequiredAbiVersion)
                {
                    error = $"d2rules ABI mismatch: expected {RequiredAbiVersion}, got {version}.";
                    return false;
                }

                return true;
            }
            catch (Exception exception) when (
                exception is DllNotFoundException ||
                exception is EntryPointNotFoundException ||
                exception is BadImageFormatException)
            {
                error = exception.Message;
                return false;
            }
#else
            error = "The d2rules native probe is not enabled for the current platform.";
            return false;
#endif
        }

        public static bool TryRunP4Golden(out D2RulesP4Golden golden, out string error)
        {
            golden = default;
            error = string.Empty;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || (UNITY_ANDROID && !UNITY_EDITOR)
            IntPtr context = IntPtr.Zero;
            try
            {
                context = d2rules_create(out int createError);
                if (context == IntPtr.Zero)
                {
                    error = $"d2rules_create failed: {createError}.";
                    return false;
                }

                D2ItemDropV2 drop = CreateGnasherFixture();
                int code = d2rules_materialize_item_stats_v1(context, ref drop, IntPtr.Zero, 0, out uint required);
                if (code != BufferTooSmall || required == 0)
                {
                    error = $"Item stat discovery failed: code={code}, required={required}.";
                    return false;
                }

                D2StatAtom[] atoms = new D2StatAtom[required];
                GCHandle pinned = GCHandle.Alloc(atoms, GCHandleType.Pinned);
                try
                {
                    code = d2rules_materialize_item_stats_v1(context, ref drop, pinned.AddrOfPinnedObject(), required, out uint written);
                    if (code != Ok || written != required)
                    {
                        error = $"Item stat materialization failed: code={code}, written={written}, required={required}.";
                        return false;
                    }
                }
                finally
                {
                    pinned.Free();
                }

                D2SkillLevelV1[] levels =
                {
                    new D2SkillLevelV1(47, 20), // Fire Ball
                    new D2SkillLevelV1(36, 20), // Fire Bolt
                    new D2SkillLevelV1(56, 20), // Meteor
                    new D2SkillLevelV1(61, 10)  // Fire Mastery
                };
                D2ElementalCastRequestV1 castRequest = D2ElementalCastRequestV1.FireballGolden();
                code = d2rules_elemental_cast_v1(context, ref castRequest, levels, (uint)levels.Length, out D2ElementalCastResultV1 cast);
                if (code != Ok)
                {
                    error = $"Fire Ball calculation failed: {code}.";
                    return false;
                }

                D2BasicAttackRequestV1 attackRequest = D2BasicAttackRequestV1.Golden();
                code = d2rules_basic_attack_v1(context, ref attackRequest, out D2BasicAttackResultV1 attack);
                if (code != Ok)
                {
                    error = $"Basic attack calculation failed: {code}.";
                    return false;
                }

                golden = new D2RulesP4Golden(atoms, cast, attack);
                return true;
            }
            catch (Exception exception) when (
                exception is DllNotFoundException ||
                exception is EntryPointNotFoundException ||
                exception is BadImageFormatException)
            {
                error = exception.Message;
                return false;
            }
            finally
            {
                if (context != IntPtr.Zero)
                {
                    d2rules_destroy(context);
                }
            }
#else
            error = "The d2rules P4 probe is not enabled for the current platform.";
            return false;
#endif
        }

        public static bool TryResolveBasicAttack(
            D2BasicAttackRequestV1 request,
            out D2BasicAttackResultV1 result,
            out string error)
        {
            result = default;
            error = string.Empty;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || (UNITY_ANDROID && !UNITY_EDITOR)
            IntPtr context = IntPtr.Zero;
            try
            {
                request.StructSize = (uint)Marshal.SizeOf<D2BasicAttackRequestV1>();
                request.SchemaVersion = D2RulesContracts.SchemaVersion;
                context = d2rules_create(out int createError);
                if (context == IntPtr.Zero)
                {
                    error = $"d2rules_create failed: {createError}.";
                    return false;
                }

                int code = d2rules_basic_attack_v1(context, ref request, out result);
                if (code != Ok)
                {
                    error = $"d2rules_basic_attack_v1 failed: {code}.";
                    return false;
                }
                return true;
            }
            catch (Exception exception) when (
                exception is DllNotFoundException ||
                exception is EntryPointNotFoundException ||
                exception is BadImageFormatException)
            {
                error = exception.Message;
                return false;
            }
            finally
            {
                if (context != IntPtr.Zero)
                {
                    d2rules_destroy(context);
                }
            }
#else
            error = "The d2rules basic attack bridge is not enabled for the current platform.";
            return false;
#endif
        }

        private static D2ItemDropV2 CreateGnasherFixture()
        {
            return new D2ItemDropV2
            {
                Kind = 2,
                ItemCode0 = (byte)'h',
                ItemCode1 = (byte)'a',
                ItemCode2 = (byte)'x',
                Quality = 7,
                UniqueId = 1,
                ItemLevel = 60,
                ItemSeed = 0x42
            };
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2SkillLevelV1
    {
        public ushort SkillId;
        public short HardLevel;

        public D2SkillLevelV1(ushort skillId, short hardLevel)
        {
            SkillId = skillId;
            HardLevel = hardLevel;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2ElementalCastRequestV1
    {
        public uint StructSize;
        public uint SchemaVersion;
        public ushort SkillId;
        public short EffectiveLevel;
        public int TargetResist;
        public uint RngLow;
        public uint RngHigh;

        public static D2ElementalCastRequestV1 FireballGolden()
        {
            return new D2ElementalCastRequestV1
            {
                StructSize = (uint)Marshal.SizeOf<D2ElementalCastRequestV1>(),
                SchemaVersion = D2RulesContracts.SchemaVersion,
                SkillId = 47,
                EffectiveLevel = 25,
                TargetResist = 50,
                RngLow = 0x12345678,
                RngHigh = 0x29a
            };
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2ElementalCastResultV1
    {
        public uint StructSize;
        public uint SchemaVersion;
        public uint Element;
        public int DamageMin;
        public int DamageMax;
        public int RolledDamage;
        public int AppliedDamage;
        public int EffectiveResist;
        public uint RngLow;
        public uint RngHigh;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2BasicAttackRequestV1
    {
        public uint StructSize;
        public uint SchemaVersion;
        public int AttackRating;
        public int DefenderDefense;
        public int AttackerLevel;
        public int DefenderLevel;
        public int WeaponMinDamage;
        public int WeaponMaxDamage;
        public int EnhancedDamagePercent;
        public int DefenderFlatReduction;
        public int DefenderPhysicalResist;
        public uint RngLow;
        public uint RngHigh;

        public static D2BasicAttackRequestV1 Golden()
        {
            return new D2BasicAttackRequestV1
            {
                StructSize = (uint)Marshal.SizeOf<D2BasicAttackRequestV1>(),
                SchemaVersion = D2RulesContracts.SchemaVersion,
                AttackRating = 1200,
                DefenderDefense = 800,
                AttackerLevel = 25,
                DefenderLevel = 25,
                WeaponMinDamage = 20,
                WeaponMaxDamage = 40,
                EnhancedDamagePercent = 50,
                DefenderFlatReduction = 2,
                DefenderPhysicalResist = 25,
                RngLow = 0x12345678,
                RngHigh = 0x29a
            };
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2BasicAttackResultV1
    {
        public uint StructSize;
        public uint SchemaVersion;
        public uint Hit;
        public uint Blocked;
        public int ChanceToHit;
        public int AttackRating;
        public int DefenderDefense;
        public int RawDamage;
        public int AppliedDamage;
        public int ElementalDamage;
        public uint RngLow;
        public uint RngHigh;
    }

    public readonly struct D2RulesP4Golden
    {
        public readonly D2StatAtom[] ItemStats;
        public readonly D2ElementalCastResultV1 Fireball;
        public readonly D2BasicAttackResultV1 Attack;

        public D2RulesP4Golden(D2StatAtom[] itemStats, D2ElementalCastResultV1 fireball, D2BasicAttackResultV1 attack)
        {
            ItemStats = itemStats;
            Fireball = fireball;
            Attack = attack;
        }
    }
}
