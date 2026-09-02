using System;
using System.Reflection;
using System.Runtime.InteropServices;
using D2droidNew.Native;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (args.Length < 1 || args.Length > 2 || !System.IO.File.Exists(args[0]) ||
            (args.Length == 2 && !System.IO.File.Exists(args[1])))
        {
            Console.Error.WriteLine("Usage: D2NativeSmoke <absolute-path-to-d2item.dll> [absolute-path-to-d2rules.dll]");
            return 2;
        }

        string pluginPath = System.IO.Path.GetFullPath(args[0]);
        string rulesPluginPath = args.Length == 2 ? System.IO.Path.GetFullPath(args[1]) : null;
        NativeLibrary.SetDllImportResolver(typeof(D2ItemNative).Assembly, (name, assembly, searchPath) =>
        {
            if (name == "d2item")
            {
                return NativeLibrary.Load(pluginPath);
            }

            if (name == "d2rules" && rulesPluginPath != null)
            {
                return NativeLibrary.Load(rulesPluginPath);
            }

            return IntPtr.Zero;
        });

        Require(Marshal.SizeOf<D2ItemDropV2>() == 52, "D2ItemDropV2 size");
        Require(Marshal.OffsetOf<D2ItemDropV2>(nameof(D2ItemDropV2.ItemSeed)).ToInt32() == 48, "D2ItemDropV2 item_seed offset");
        Require(Marshal.SizeOf<D2StatAtom>() == 16, "D2StatAtom size");
        Require(Marshal.SizeOf<D2BuildSnapshotHeader>() == 48, "D2BuildSnapshotHeader size");
        Require(Marshal.SizeOf<D2CombatStateHeader>() == 48, "D2CombatStateHeader size");
        Require(Marshal.SizeOf<D2AttackContextHeader>() == 56, "D2AttackContextHeader size");

        bool available = D2ItemNative.TryGetAbiVersion(out uint version, out string error);
        Require(available, error);
        Require(version == D2ItemNative.RequiredAbiVersion, "d2item ABI version");
        const uint rewardSeed = 0x21A1D2u;
        Require(
            D2ItemNative.TryRoll(
                rewardSeed, "Act 1 Equip A", 25, 100,
                out D2ItemDropV2[] rewardDrops, out string rewardError),
            rewardError);
        Require(rewardDrops.Length == 1, "Act 1 Equip A reward count");
        Require(rewardDrops[0].Kind == 2, "Act 1 Equip A item kind");
        Require(!string.IsNullOrWhiteSpace(rewardDrops[0].GetItemCode()), "Act 1 Equip A item code");
        Require(
            D2ItemNative.TryRoll(
                rewardSeed, "Act 1 Equip A", 25, 100,
                out D2ItemDropV2[] rewardReplay, out string replayError),
            replayError);
        Require(rewardReplay.Length == rewardDrops.Length, "deterministic reward count");
        Require(rewardReplay[0].GetItemCode() == rewardDrops[0].GetItemCode(), "deterministic item code");
        Require(rewardReplay[0].Quality == rewardDrops[0].Quality, "deterministic item quality");
        Require(rewardReplay[0].ItemSeed == rewardDrops[0].ItemSeed, "deterministic item seed");
        if (rulesPluginPath == null)
        {
            Console.WriteLine($"{{\"status\":\"PASS\",\"abi\":{version},\"drop_size\":{Marshal.SizeOf<D2ItemDropV2>()},\"reward\":{{\"tc\":\"Act 1 Equip A\",\"code\":\"{Escape(rewardDrops[0].GetItemCode())}\",\"quality\":{rewardDrops[0].Quality},\"item_seed\":{rewardDrops[0].ItemSeed}}},\"plugin\":\"{Escape(pluginPath)}\"}}");
            return 0;
        }

        Require(D2RulesNative.TryGetAbiVersion(out uint rulesVersion, out string rulesError), rulesError);
        Require(rulesVersion == D2RulesNative.RequiredAbiVersion, "d2rules ABI version");
        Require(D2RulesNative.TryRunP4Golden(out D2RulesP4Golden golden, out string goldenError), goldenError);
        Require(golden.ItemStats.Length == 5, "P4 item materialized stat count");
        Require(golden.Fireball.DamageMin == 3656 && golden.Fireball.DamageMax == 4078, "P4 Fire Ball bounds");
        Require(golden.Fireball.RolledDamage == 3838 && golden.Fireball.AppliedDamage == 1919, "P4 Fire Ball roll");
        Require(golden.Attack.Hit == 1 && golden.Attack.ChanceToHit == 60, "P4 basic attack hit");
        Require(golden.Attack.RawDamage == 40 && golden.Attack.AppliedDamage == 29, "P4 basic attack damage");

        Console.WriteLine($"{{\"status\":\"PASS\",\"d2item_abi\":{version},\"d2rules_abi\":{rulesVersion},\"reward\":{{\"tc\":\"Act 1 Equip A\",\"code\":\"{Escape(rewardDrops[0].GetItemCode())}\",\"quality\":{rewardDrops[0].Quality},\"item_seed\":{rewardDrops[0].ItemSeed}}},\"item_stats\":{golden.ItemStats.Length},\"fireball\":{{\"min\":{golden.Fireball.DamageMin},\"max\":{golden.Fireball.DamageMax},\"rolled\":{golden.Fireball.RolledDamage},\"applied\":{golden.Fireball.AppliedDamage}}},\"attack\":{{\"hit\":{golden.Attack.Hit},\"chance\":{golden.Attack.ChanceToHit},\"raw\":{golden.Attack.RawDamage},\"applied\":{golden.Attack.AppliedDamage}}},\"plugins\":[\"{Escape(pluginPath)}\",\"{Escape(rulesPluginPath)}\"]}}");
        return 0;
    }

    private static void Require(bool condition, string check)
    {
        if (!condition)
        {
            throw new InvalidOperationException($"Native smoke check failed: {check}");
        }
    }

    private static string Escape(string value)
    {
        return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
}
