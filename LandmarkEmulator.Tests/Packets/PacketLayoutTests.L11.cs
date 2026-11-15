// PacketLayoutTests.L11.cs: part of the partial class PacketLayoutTests (main file: PacketLayoutTests.cs).
// The layouts of the packets the L11 lane (World) owns (tools/refactor/packet-owners.tsv), moved here
// unchanged in the pre-Phase-4 fixups so the lane edits only its own test file.

namespace LandmarkEmulator.Tests.Packets
{
    public partial class PacketLayoutTests
    {
        [Fact]
        public void RemovePlayer_Version0ThenGuid()
            => Assert.Equal(new Layout().I16(0).U64(0x1122334455667788).ToArray(),
                Wire.Write(new PlayerUpdateRemovePlayer { Guid = 0x1122334455667788 }));

        /// <summary>The launch's end: the body of the UpdateCharacterStateDelta packet for the player (after the family
        /// header), set 0, clear bit 26, time 0 (applies at once).</summary>
        [Fact]
        public void SafeEjectClear_DeltaClearsBit26()
            => Assert.Equal(new Layout().U64(0x99).U64(0).U64(0).U64(1ul << 26).U32(0).ToArray(), ZonePacket.Of(SafeEject.ClearMessage(0x99)).Data);

        /// <summary>The launch's end as a model (what SafeEject.End sends): the player's guid, set 0, clear bit 26, time 0.</summary>
        [Fact]
        public void SafeEjectClear_MessageClearsBit26()
        {
            PlayerUpdateUpdateCharacterStateDelta clear = SafeEject.ClearMessage(0x99);
            Assert.Equal(0x99ul, clear.Guid);
            Assert.Equal(0ul, clear.SourceGuid);
            Assert.Equal(0ul, clear.Set);
            Assert.Equal(1ul << 26, clear.Clear);
            Assert.Equal(0u, clear.Time);
            Assert.Equal(new Layout().U64(0x99).U64(0).U64(0).U64(1ul << 26).U32(0).ToArray(), Wire.Write(clear));
        }

        /// <summary>A launch ends only on the ground: after being seen in the air, or after the grace on the pad.</summary>
        [Fact]
        public void SafeEject_EndsOnlyOnTheGround()
        {
            Assert.False(SafeEject.ShouldEnd(airborne: true, sawAirborne: true, TimeSpan.FromSeconds(10)));
            Assert.False(SafeEject.ShouldEnd(airborne: false, sawAirborne: false, TimeSpan.FromSeconds(0.2)));
            Assert.True(SafeEject.ShouldEnd(airborne: false, sawAirborne: true, TimeSpan.FromSeconds(0.2)));
            Assert.True(SafeEject.ShouldEnd(airborne: false, sawAirborne: false, SafeEject.GroundedGrace));
        }
    }
}
