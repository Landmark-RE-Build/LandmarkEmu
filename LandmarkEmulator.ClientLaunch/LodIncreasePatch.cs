using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using LandmarkEmulator.PatchPacks;

namespace LandmarkEmulator.ClientLaunch
{
    /// <summary>
    /// In-memory clipmap preset-1 radii rewrite (LOD increase) for 0.695 / 0.699. Site L1 from
    /// Game/AgentShare LodTuning: VA 0x14499d2e4, first three int32 radii of the nine-slot row.
    /// </summary>
    public static class LodIncreasePatch
    {
        public const ulong RadiiVa = 0x14499D2E4UL;
        public const string StockHex = "06 00 00 00 06 00 00 00 06 00 00 00";

        public static bool ShouldApply(LodIncrease mode) => mode != LodIncrease.Off;

        /// <summary>Player-facing dropdown label for <paramref name="mode"/>.</summary>
        public static string DisplayName(LodIncrease mode) => mode switch
        {
            LodIncrease.Off => "Off",
            LodIncrease.Mild => "Mild",
            LodIncrease.Extended => "Extended",
            LodIncrease.HorizonHog => "Horizon hog",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
        };

        /// <summary>Patch bytes for a non-Off mode, or null when Off.</summary>
        public static string? PatchHex(LodIncrease mode) => mode switch
        {
            LodIncrease.Off => null,
            LodIncrease.Mild => "08 00 00 00 08 00 00 00 08 00 00 00",
            LodIncrease.Extended => "0c 00 00 00 08 00 00 00 06 00 00 00",
            LodIncrease.HorizonHog => "0c 00 00 00 0c 00 00 00 0c 00 00 00",
            _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, null),
        };

        /// <summary>Validate stock bytes at L1. Returns null when they match, else a short reason.</summary>
        public static string? ValidateStock(Func<ulong, int, byte[]?> read)
        {
            byte[] want = AllocatorSlotPatch.ParseHex(StockHex);
            byte[]? got = read(RadiiVa, want.Length);
            if (got == null || got.Length != want.Length)
                return $"could not read clipmap radii at 0x{RadiiVa:x}";
            if (!got.AsSpan().SequenceEqual(want))
                return $"clipmap radii at 0x{RadiiVa:x} bytes mismatch";
            return null;
        }

        [SupportedOSPlatform("windows")]
        public static AllocatorPatchResult TryApply(IntPtr process, LodIncrease mode)
        {
            if (mode == LodIncrease.Off)
                return AllocatorPatchResult.Skipped;
            if (process == IntPtr.Zero)
                return Failed("no process handle");

            string? hex = PatchHex(mode);
            if (hex == null)
                return AllocatorPatchResult.Skipped;

            byte[]? Read(ulong va, int len)
            {
                var buf = new byte[len];
                nuint read = 0;
                if (!Native.ReadProcessMemory(process, unchecked((IntPtr)(long)va), buf, (nuint)len, ref read)
                    || (int)read != len)
                    return null;
                return buf;
            }

            if (AllocatorSlotPatch.ValidateTimeDateStamp(Read) is string stampFail)
                return Failed(stampFail);
            if (ValidateStock(Read) is string siteFail)
                return Failed(siteFail);

            byte[] patched = AllocatorSlotPatch.ParseHex(hex);
            if (!ProtectWriteVerify(process, unchecked((IntPtr)(long)RadiiVa), patched))
                return Failed($"could not rewrite clipmap radii at 0x{RadiiVa:x}");

            return AllocatorPatchResult.Applied($"lod={mode}");
        }

        static AllocatorPatchResult Failed(string reason) => new()
        {
            Status = AllocatorPatchStatus.Failed,
            Reason = reason,
            UserMessage =
                "LOD increase (experimental) could not be applied: this Landmark64.exe does not match the expected " +
                "0.695 / 0.699 code at the clipmap radii site. The game will start without raising terrain LOD." +
                (string.IsNullOrEmpty(reason) ? "" : " (" + reason + ")"),
        };

        [SupportedOSPlatform("windows")]
        static bool ProtectWriteVerify(IntPtr process, IntPtr address, byte[] bytes)
        {
            if (!Native.VirtualProtectEx(process, address, (nuint)bytes.Length, Native.PAGE_EXECUTE_READWRITE, out uint oldProtect))
                return false;
            try
            {
                nuint written = 0;
                if (!Native.WriteProcessMemory(process, address, bytes, (nuint)bytes.Length, ref written)
                    || (int)written != bytes.Length)
                    return false;
                Native.FlushInstructionCache(process, address, (nuint)bytes.Length);
                var back = new byte[bytes.Length];
                nuint read = 0;
                if (!Native.ReadProcessMemory(process, address, back, (nuint)bytes.Length, ref read)
                    || (int)read != bytes.Length)
                    return false;
                return back.AsSpan().SequenceEqual(bytes);
            }
            finally
            {
                Native.VirtualProtectEx(process, address, (nuint)bytes.Length, oldProtect, out _);
            }
        }

        static class Native
        {
            public const uint PAGE_EXECUTE_READWRITE = 0x40;

            [DllImport("kernel32.dll", SetLastError = true)]
            public static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, nuint nSize, ref nuint lpNumberOfBytesRead);

            [DllImport("kernel32.dll", SetLastError = true)]
            public static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, nuint nSize, ref nuint lpNumberOfBytesWritten);

            [DllImport("kernel32.dll", SetLastError = true)]
            public static extern bool VirtualProtectEx(IntPtr hProcess, IntPtr lpAddress, nuint dwSize, uint flNewProtect, out uint lpflOldProtect);

            [DllImport("kernel32.dll", SetLastError = true)]
            public static extern bool FlushInstructionCache(IntPtr hProcess, IntPtr lpBaseAddress, nuint dwSize);
        }
    }
}
