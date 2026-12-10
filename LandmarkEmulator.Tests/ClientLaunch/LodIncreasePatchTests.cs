#nullable enable
using System;
using System.Collections.Generic;
using LandmarkEmulator.ClientLaunch;
using LandmarkEmulator.PatchPacks;
using Xunit;

namespace LandmarkEmulator.Tests.ClientLaunch
{
    public class LodIncreasePatchTests
    {
        [Theory]
        [InlineData(LodIncrease.Off, false)]
        [InlineData(LodIncrease.Mild, true)]
        [InlineData(LodIncrease.Extended, true)]
        [InlineData(LodIncrease.HorizonHog, true)]
        public void ShouldApply_OnlyWhenNotOff(LodIncrease mode, bool expected)
            => Assert.Equal(expected, LodIncreasePatch.ShouldApply(mode));

        [Theory]
        [InlineData(LodIncrease.Off, "Off")]
        [InlineData(LodIncrease.Mild, "Mild")]
        [InlineData(LodIncrease.Extended, "Extended")]
        [InlineData(LodIncrease.HorizonHog, "Horizon hog")]
        public void DisplayName_MatchesUiLabels(LodIncrease mode, string label)
            => Assert.Equal(label, LodIncreasePatch.DisplayName(mode));

        [Fact]
        public void PatchHex_MapsLiveTestedRadii()
        {
            Assert.Null(LodIncreasePatch.PatchHex(LodIncrease.Off));
            Assert.Equal(
                AllocatorSlotPatch.ParseHex("08 00 00 00 08 00 00 00 08 00 00 00"),
                AllocatorSlotPatch.ParseHex(LodIncreasePatch.PatchHex(LodIncrease.Mild)!));
            Assert.Equal(
                AllocatorSlotPatch.ParseHex("0c 00 00 00 08 00 00 00 06 00 00 00"),
                AllocatorSlotPatch.ParseHex(LodIncreasePatch.PatchHex(LodIncrease.Extended)!));
            Assert.Equal(
                AllocatorSlotPatch.ParseHex("0c 00 00 00 0c 00 00 00 0c 00 00 00"),
                AllocatorSlotPatch.ParseHex(LodIncreasePatch.PatchHex(LodIncrease.HorizonHog)!));
        }

        [Fact]
        public void ValidateStock_AcceptsExpectedBytes()
        {
            var map = new Dictionary<ulong, byte[]>
            {
                [LodIncreasePatch.RadiiVa] = AllocatorSlotPatch.ParseHex(LodIncreasePatch.StockHex),
            };
            Assert.Null(LodIncreasePatch.ValidateStock((va, len) => Read(map, va, len)));
        }

        [Fact]
        public void ValidateStock_RejectsTamperedSite()
        {
            var map = new Dictionary<ulong, byte[]>
            {
                [LodIncreasePatch.RadiiVa] = AllocatorSlotPatch.ParseHex(LodIncreasePatch.StockHex),
            };
            map[LodIncreasePatch.RadiiVa][0] = 0x0C;
            string? reason = LodIncreasePatch.ValidateStock((va, len) => Read(map, va, len));
            Assert.NotNull(reason);
            Assert.Contains("mismatch", reason);
        }

        static byte[]? Read(Dictionary<ulong, byte[]> map, ulong va, int len)
        {
            if (!map.TryGetValue(va, out byte[]? bytes) || bytes.Length < len)
                return null;
            return bytes.AsSpan(0, len).ToArray();
        }
    }
}
