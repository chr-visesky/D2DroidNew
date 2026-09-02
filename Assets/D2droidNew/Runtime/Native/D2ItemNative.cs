using System;
using System.Runtime.InteropServices;
using System.Text;

namespace D2droidNew.Native
{
    public static class D2ItemNative
    {
        public const uint RequiredAbiVersion = 2;
        private const string LibraryName = "d2item";

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "d2item_abi_version")]
        private static extern uint GetAbiVersion();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "d2item_create")]
        private static extern IntPtr CreateContext();

        [DllImport(LibraryName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "d2item_destroy")]
        private static extern void DestroyContext(IntPtr context);

        [DllImport(
            LibraryName,
            CallingConvention = CallingConvention.Cdecl,
            CharSet = CharSet.Ansi,
            BestFitMapping = false,
            ThrowOnUnmappableChar = true,
            EntryPoint = "d2item_roll")]
        private static extern int Roll(
            IntPtr context,
            uint seed,
            [MarshalAs(UnmanagedType.LPStr)] string treasureClass,
            int monsterLevel,
            int magicFind,
            [Out] D2ItemDropV2[] output,
            int capacity);

        public static bool TryGetAbiVersion(out uint version, out string error)
        {
            version = 0;
            error = string.Empty;

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || (UNITY_ANDROID && !UNITY_EDITOR)
            try
            {
                version = GetAbiVersion();
                if (version != RequiredAbiVersion)
                {
                    error = $"d2item ABI mismatch: expected {RequiredAbiVersion}, got {version}.";
                    return false;
                }

                return true;
            }
            catch (DllNotFoundException exception)
            {
                error = exception.Message;
                return false;
            }
            catch (EntryPointNotFoundException exception)
            {
                error = exception.Message;
                return false;
            }
            catch (BadImageFormatException exception)
            {
                error = exception.Message;
                return false;
            }
#else
            error = "The d2item native probe is not enabled for the current platform.";
            return false;
#endif
        }

        public static bool TryRoll(
            uint seed,
            string treasureClass,
            int monsterLevel,
            int magicFind,
            out D2ItemDropV2[] drops,
            out string error)
        {
            drops = Array.Empty<D2ItemDropV2>();
            error = string.Empty;
            if (seed == 0)
            {
                error = "d2item requires a non-zero seed.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(treasureClass))
            {
                error = "d2item requires a Treasure Class name.";
                return false;
            }
            if (monsterLevel <= 0 || magicFind < 0)
            {
                error = $"Invalid d2item roll parameters: mlvl={monsterLevel}, mf={magicFind}.";
                return false;
            }

#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN || (UNITY_ANDROID && !UNITY_EDITOR)
            IntPtr context = IntPtr.Zero;
            try
            {
                if (!TryGetAbiVersion(out _, out error))
                {
                    return false;
                }

                context = CreateContext();
                if (context == IntPtr.Zero)
                {
                    error = "d2item_create returned a null context.";
                    return false;
                }

                // The G2 reward TC currently produces one item. Keep enough room
                // for compound TCs while rejecting truncation instead of silently
                // losing any upstream result.
                var output = new D2ItemDropV2[64];
                int count = Roll(context, seed, treasureClass, monsterLevel, magicFind, output, output.Length);
                if (count < 0)
                {
                    error = $"d2item_roll failed with error code {count}.";
                    return false;
                }
                if (count > output.Length)
                {
                    error = $"d2item_roll produced {count} drops, exceeding the managed capacity {output.Length}.";
                    return false;
                }

                drops = new D2ItemDropV2[count];
                Array.Copy(output, drops, count);
                return true;
            }
            catch (DllNotFoundException exception)
            {
                error = exception.Message;
                return false;
            }
            catch (EntryPointNotFoundException exception)
            {
                error = exception.Message;
                return false;
            }
            catch (BadImageFormatException exception)
            {
                error = exception.Message;
                return false;
            }
            catch (MarshalDirectiveException exception)
            {
                error = exception.Message;
                return false;
            }
            finally
            {
                if (context != IntPtr.Zero)
                {
                    DestroyContext(context);
                }
            }
#else
            error = "The d2item native roll is not enabled for the current platform.";
            return false;
#endif
        }
    }

    [StructLayout(LayoutKind.Explicit, Size = 52)]
    public struct D2ItemDropV2
    {
        [FieldOffset(0)] public byte Kind;
        [FieldOffset(1)] public byte ItemCode0;
        [FieldOffset(2)] public byte ItemCode1;
        [FieldOffset(3)] public byte ItemCode2;
        [FieldOffset(4)] public byte ItemCode3;
        [FieldOffset(5)] public byte Quality;
        [FieldOffset(6)] public ushort PrefixId;
        [FieldOffset(8)] public ushort SuffixId;
        [FieldOffset(10)] public ushort RarePrefixId0;
        [FieldOffset(12)] public ushort RarePrefixId1;
        [FieldOffset(14)] public ushort RarePrefixId2;
        [FieldOffset(16)] public ushort RareSuffixId0;
        [FieldOffset(18)] public ushort RareSuffixId1;
        [FieldOffset(20)] public ushort RareSuffixId2;
        [FieldOffset(22)] public ushort RarePrefixName;
        [FieldOffset(24)] public ushort RareSuffixName;
        [FieldOffset(26)] public ushort UniqueId;
        [FieldOffset(28)] public ushort SetId;
        [FieldOffset(30)] public ushort QualityId;
        [FieldOffset(32)] public ushort LowQualityId;
        [FieldOffset(34)] public ushort AutoPrefixId;
        [FieldOffset(36)] public byte Sockets;
        [FieldOffset(37)] public byte Ethereal;
        [FieldOffset(40)] public int Quantity;
        [FieldOffset(44)] public int ItemLevel;
        [FieldOffset(48)] public uint ItemSeed;

        public string GetItemCode()
        {
            byte[] bytes = { ItemCode0, ItemCode1, ItemCode2, ItemCode3 };
            int length = Array.FindIndex(bytes, value => value == 0);
            if (length < 0)
            {
                length = bytes.Length;
            }
            return Encoding.ASCII.GetString(bytes, 0, length).TrimEnd();
        }
    }
}
