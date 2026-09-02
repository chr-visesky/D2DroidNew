using System.Runtime.InteropServices;

namespace D2droidNew.Native
{
    public static class D2RulesContracts
    {
        public const uint SchemaVersion = 1;
    }

    public enum D2StatSourceKind : ushort
    {
        Unknown = 0,
        Base = 1,
        Equipment = 2,
        Socket = 3,
        Runeword = 4,
        Charm = 5,
        Skill = 6,
        Aura = 7,
        TemporaryEffect = 8
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2StatAtom
    {
        public int StatId;
        public int Layer;
        public int Value;
        public D2StatSourceKind SourceKind;
        public ushort SourceIndex;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2BuildSnapshotHeader
    {
        public uint StructSize;
        public uint SchemaVersion;
        public ulong RulesetRevision;
        public ulong CatalogRevision;
        public ulong SourceDigest;
        public uint StatCount;
        public uint SkillCount;
        public uint Flags;
        public uint Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2CombatStateHeader
    {
        public uint StructSize;
        public uint SchemaVersion;
        public ulong ActorId;
        public int Life;
        public int Mana;
        public int Stamina;
        public uint StateRevision;
        public ulong EffectDigest;
        public uint Flags;
        public uint Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct D2AttackContextHeader
    {
        public uint StructSize;
        public uint SchemaVersion;
        public ulong TransactionId;
        public ulong RngState;
        public ulong RngStream;
        public ulong RngCursor;
        public int SkillId;
        public int SkillLevel;
        public uint Flags;
        public uint Reserved;
    }
}
